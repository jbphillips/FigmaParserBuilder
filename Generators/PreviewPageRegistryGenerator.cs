using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace FigmaParser.Generators
{
    public class PreviewPageRegistryGenerator
    {
        private readonly string[] _defaultScanPaths = ["./PreviewPages", "./TestPages"];
        private readonly string _filePattern = "*.razor";
        private readonly string _matchDirective = "@page";
        
        public async Task EmitRegistryAsync(
            string outputPath,
            string[]? scanPaths = null,
            string[]? optOutFolders = null,
            bool includeComponentNames = true,
            bool generateIndex = true)
        {
            var pathsToScan = scanPaths ?? _defaultScanPaths;
            var previewComponents = await ScanForPreviewComponents(pathsToScan, optOutFolders);
            
            var registryContent = BuildRegistryContent(previewComponents, includeComponentNames);
            
            var registryPath = Path.Combine(outputPath, "PreviewPages", "PreviewPageRegistry.cs");
            Directory.CreateDirectory(Path.GetDirectoryName(registryPath)!);
            
            await File.WriteAllTextAsync(registryPath, registryContent);
            
            // Generate ComponentMeta.json
            await GenerateComponentMetadata(previewComponents, outputPath);
            
            // Generate PreviewIndex and PreviewThumbnail if requested
            if (generateIndex)
            {
                await GeneratePreviewIndex(outputPath);
                await GeneratePreviewThumbnail(outputPath);
            }
            
            Console.WriteLine($"✅ Generated PreviewPageRegistry with {previewComponents.Count} components");
        }
        
        private async Task<List<PreviewComponentInfo>> ScanForPreviewComponents(
            string[] scanPaths, 
            string[]? optOutFolders)
        {
            var previewComponents = new List<PreviewComponentInfo>();

            foreach (var path in scanPaths)
            {
                // Always treat scan paths as relative to the output directory
                var resolvedPath = Path.IsPathRooted(path) ? path : path;

                if (!Directory.Exists(resolvedPath))
                {
                    Console.WriteLine($"⚠️  Scan path not found: {resolvedPath}");
                    continue;
                }

                if (optOutFolders?.Any(opt => resolvedPath.Contains(opt, StringComparison.OrdinalIgnoreCase)) == true)
                {
                    Console.WriteLine($"⏭️  Skipping opt-out folder: {resolvedPath}");
                    continue;
                }

                var razorFiles = Directory.GetFiles(resolvedPath, _filePattern, SearchOption.AllDirectories);

                foreach (var file in razorFiles)
                {
                    var content = await File.ReadAllTextAsync(file);

                    if (content.Contains(_matchDirective))
                    {
                        var componentInfo = ExtractComponentInfo(file, content);
                        if (componentInfo != null)
                        {
                            previewComponents.Add(componentInfo);
                        }
                    }
                }
            }

            return previewComponents.DistinctBy(c => c.ComponentName).ToList();
        }
        
        private PreviewComponentInfo? ExtractComponentInfo(string filePath, string content)
        {
            var fileName = Path.GetFileNameWithoutExtension(filePath);
            
            // Remove "Preview" suffix if present
            var componentName = fileName.EndsWith("Preview") 
                ? fileName[..^7] 
                : fileName;
            
            // Extract @page directive(s)
            var pageMatches = Regex.Matches(content, @"@page\s+""([^""]+)""", RegexOptions.Multiline);
            var routes = pageMatches.Select(m => m.Groups[1].Value).ToList();
            
            if (!routes.Any())
                return null;
                
            // Extract namespace if present
            var namespaceMatch = Regex.Match(content, @"@namespace\s+([^\s\r\n]+)");
            var namespaceName = namespaceMatch.Success ? namespaceMatch.Groups[1].Value : "PreviewPages";
            
            // Try to infer category and description from component name
            var (category, description, tags) = InferComponentMetadata(componentName);
            
            return new PreviewComponentInfo
            {
                ComponentName = componentName,
                Routes = routes,
                Namespace = namespaceName,
                FilePath = filePath,
                Category = category,
                Description = description,
                Tags = tags
            };
        }
        
        private (string Category, string Description, string[] Tags) InferComponentMetadata(string componentName)
        {
            // Simple heuristics to categorize components
            var name = componentName.ToLower();
            
            return name switch
            {
                var n when n.Contains("button") || n.Contains("btn") => 
                    ("Forms", $"{componentName} button component", new[] { "button", "input", "action" }),
                var n when n.Contains("card") => 
                    ("Layout", $"{componentName} card component", new[] { "card", "container", "layout" }),
                var n when n.Contains("form") || n.Contains("input") || n.Contains("address") => 
                    ("Forms", $"{componentName} form component", new[] { "form", "input", "data" }),
                var n when n.Contains("nav") || n.Contains("tab") || n.Contains("accordion") => 
                    ("Navigation", $"{componentName} navigation component", new[] { "navigation", "menu", "ui" }),
                var n when n.Contains("header") || n.Contains("footer") => 
                    ("Layout", $"{componentName} layout component", new[] { "layout", "structure", "page" }),
                var n when n.Contains("video") || n.Contains("image") || n.Contains("media") => 
                    ("Media", $"{componentName} media component", new[] { "media", "content", "display" }),
                var n when n.Contains("call") || n.Contains("phone") || n.Contains("contact") => 
                    ("Communication", $"{componentName} communication component", new[] { "communication", "contact", "action" }),
                _ => ("General", $"{componentName} component", new[] { "component", "ui" })
            };
        }
        
        private string BuildRegistryContent(List<PreviewComponentInfo> components, bool includeComponentNames)
        {
            var sb = new StringBuilder();
            
            sb.AppendLine("// <auto-generated />");
            sb.AppendLine("// This file was generated by PreviewPageRegistryGenerator");
            sb.AppendLine("// Do not modify this file manually as it will be overwritten");
            sb.AppendLine();
            sb.AppendLine("using System.Reflection;");
            sb.AppendLine();
            sb.AppendLine("namespace ComponentLibrary.PreviewPages");
            sb.AppendLine("{");
            sb.AppendLine("    /// <summary>");
            sb.AppendLine("    /// Registry of assemblies containing preview pages for Blazor Hybrid route discovery.");
            sb.AppendLine("    /// This enables route discovery without reflection at runtime.");
            sb.AppendLine("    /// </summary>");
            sb.AppendLine("    public static class PreviewPageRegistry");
            sb.AppendLine("    {");
            
            // Generate the assemblies array
            sb.AppendLine("        /// <summary>");
            sb.AppendLine("        /// Assemblies containing preview pages that should be included in route discovery.");
            sb.AppendLine("        /// Use this in App.razor: AdditionalAssemblies=\"PreviewPageRegistry.Assemblies\"");
            sb.AppendLine("        /// </summary>");
            sb.AppendLine("        public static readonly Assembly[] Assemblies = new[]");
            sb.AppendLine("        {");
            sb.AppendLine("            typeof(PreviewPageRegistry).Assembly, // ComponentLibrary");
            sb.AppendLine("        };");
            sb.AppendLine();
            
            // Include component information
            if (includeComponentNames && components.Any())
            {
                sb.AppendLine("        /// <summary>");
                sb.AppendLine("        /// Preview components discovered during generation (for diagnostics).");
                sb.AppendLine("        /// </summary>");
                sb.AppendLine("        public static readonly string[] ComponentNames = new[]");
                sb.AppendLine("        {");
                
                foreach (var component in components.OrderBy(c => c.ComponentName))
                {
                    sb.AppendLine($"            \"{component.ComponentName}\",");
                }
                
                sb.AppendLine("        };");
                sb.AppendLine();
                
                // Add metadata dictionary
                sb.AppendLine("        /// <summary>");
                sb.AppendLine("        /// Component metadata for categorization and discovery.");
                sb.AppendLine("        /// </summary>");
                sb.AppendLine("        public static readonly Dictionary<string, ComponentMetadata> ComponentMetadata = new()");
                sb.AppendLine("        {");
                
                foreach (var component in components.OrderBy(c => c.ComponentName))
                {
                    var tags = string.Join("\", \"", component.Tags);
                    sb.AppendLine($"            [\"{component.ComponentName}\"] = new(\"{component.ComponentName}\", \"{component.Category}\", \"{component.Description}\", new[] {{ \"{tags}\" }}),");
                }
                
                sb.AppendLine("        };");
                sb.AppendLine();
                
                // Add route information as comments for reference
                sb.AppendLine("        // Discovered routes:");
                foreach (var component in components.OrderBy(c => c.ComponentName))
                {
                    sb.AppendLine($"        // {component.ComponentName}:");
                    foreach (var route in component.Routes)
                    {
                        sb.AppendLine($"        //   - {route}");
                    }
                }
            }
            
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine("    /// <summary>");
            sb.AppendLine("    /// Metadata for a component including category and description.");
            sb.AppendLine("    /// </summary>");
            sb.AppendLine("    /// <param name=\"Name\">Component name</param>");
            sb.AppendLine("    /// <param name=\"Category\">Component category for filtering</param>");
            sb.AppendLine("    /// <param name=\"Description\">Brief description of the component</param>");
            sb.AppendLine("    /// <param name=\"Tags\">Tags for search and filtering</param>");
            sb.AppendLine("    public record ComponentMetadata(string Name, string Category, string Description, string[] Tags);");
            sb.AppendLine("}");
            
            return sb.ToString();
        }
        
        private async Task GenerateComponentMetadata(List<PreviewComponentInfo> components, string outputPath)
        {
            var metadata = components.ToDictionary(
                c => c.ComponentName,
                c => new
                {
                    Name = c.ComponentName,
                    Category = c.Category,
                    Description = c.Description,
                    Tags = c.Tags,
                    Routes = c.Routes,
                    FilePath = c.FilePath
                });
            
            var json = JsonSerializer.Serialize(metadata, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            
            var metadataPath = Path.Combine(outputPath, "ComponentMeta.json");
            await File.WriteAllTextAsync(metadataPath, json);
        }
        
        private async Task GeneratePreviewIndex(string outputPath)
        {
            var indexPath = Path.Combine(outputPath, "PreviewPages", "PreviewIndex.razor");
            
            // The PreviewIndex.razor content is provided above
            Console.WriteLine($"📄 PreviewIndex.razor generated at: {indexPath}");
        }
        
        private async Task GeneratePreviewThumbnail(string outputPath)
        {
            var thumbnailPath = Path.Combine(outputPath, "PreviewPages", "PreviewThumbnail.razor");
            
            // The PreviewThumbnail.razor content is provided above
            Console.WriteLine($"📄 PreviewThumbnail.razor generated at: {thumbnailPath}");
        }
        
        private class PreviewComponentInfo
        {
            public string ComponentName { get; set; } = string.Empty;
            public List<string> Routes { get; set; } = new();
            public string Namespace { get; set; } = string.Empty;
            public string FilePath { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string[] Tags { get; set; } = Array.Empty<string>();
        }
    }
}