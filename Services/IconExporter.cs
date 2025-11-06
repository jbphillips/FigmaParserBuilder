using FigmaParser.Models;
using Newtonsoft.Json.Linq;
using System.Text;

namespace FigmaParser.Services
{
    public class IconExporter
    {
        private readonly FigmaClient _figmaClient;

        public IconExporter(FigmaClient figmaClient)
        {
            _figmaClient = figmaClient;
        }

        public async Task<List<ExportedIcon>> ExportIconsAsync(string fileKey, string outputPath, IconExportOptions? options = null)
        {
            options ??= new IconExportOptions();
            
            Console.WriteLine($"?? Scanning for icons in Figma file: {fileKey}");
            Console.WriteLine($"?? Using filter mode: {options.FilterMode}");
            
            // Get all icons from the file, specific frame, or specific node
            var icons = await _figmaClient.GetIconsAsync(fileKey, options.IconFrameName, options.NodeId, options.FilterMode);
            
            if (!icons.Any())
            {
                Console.WriteLine("? No icons found in the specified location");
                Console.WriteLine("?? Try using a different filter mode:");
                Console.WriteLine("   --options \"filter:all\"           (include all possible icons)");
                Console.WriteLine("   --options \"filter:named-only\"     (only icons with meaningful names)");
                Console.WriteLine("   --options \"filter:components-only\" (only Figma components)");
                return new List<ExportedIcon>();
            }

            Console.WriteLine($"? Found {icons.Count} potential icons");

            // Check for duplicate names and warn user
            var duplicateNames = icons.GroupBy(i => i.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicateNames.Any())
            {
                Console.WriteLine($"??  Found {duplicateNames.Count} icons with duplicate names:");
                foreach (var dupName in duplicateNames.Take(5))
                {
                    Console.WriteLine($"   - {dupName}");
                }
                if (duplicateNames.Count > 5)
                {
                    Console.WriteLine($"   ... and {duplicateNames.Count - 5} more");
                }
                Console.WriteLine("   Duplicates will be automatically handled with unique filenames.");
            }

            var exportedIcons = new List<ExportedIcon>();
            
            // Create output directory
            Directory.CreateDirectory(outputPath);

            // Export each format requested
            foreach (var format in options.Formats)
            {
                Console.WriteLine($"?? Exporting icons as {format.ToUpper()}...");
                
                var formatPath = Path.Combine(outputPath, format);
                Directory.CreateDirectory(formatPath);

                var exported = await ExportIconsInFormat(fileKey, icons, formatPath, format, options);
                exportedIcons.AddRange(exported);
            }

            // Generate icon manifest/index
            if (options.GenerateManifest)
            {
                await GenerateIconManifest(exportedIcons, outputPath);
            }

            // Generate Blazor icon component
            if (options.GenerateBlazorComponent)
            {
                await GenerateBlazorIconComponent(exportedIcons, outputPath, options.ComponentNamespace);
            }

            var uniqueIconCount = exportedIcons.Select(i => i.Name).Distinct().Count();
            Console.WriteLine($"? Successfully exported {uniqueIconCount} unique icons ({exportedIcons.Count} total files) to: {outputPath}");
            return exportedIcons;
        }

        private async Task<List<ExportedIcon>> ExportIconsInFormat(string fileKey, List<IconInfo> icons, string outputPath, string format, IconExportOptions options)
        {
            var exportedIcons = new List<ExportedIcon>();
            var batchSize = 10; // Process icons in batches to avoid API limits
            var processedIcons = new HashSet<string>(); // Track processed icons to avoid duplicates
            
            for (int i = 0; i < icons.Count; i += batchSize)
            {
                var batch = icons.Skip(i).Take(batchSize).ToList();
                var nodeIds = batch.Select(icon => icon.Id);

                try
                {
                    // Get export URLs from Figma
                    var exportData = await _figmaClient.GetImageExportsAsync(fileKey, nodeIds, format, options.Scale);
                    
                    if (exportData?["images"] != null)
                    {
                        var images = exportData["images"] as JObject;
                        
                        foreach (var iconInfo in batch)
                        {
                            var imageUrl = images?[iconInfo.Id]?.ToString();
                            if (!string.IsNullOrEmpty(imageUrl))
                            {
                                var fileName = $"{iconInfo.Name}.{format}";
                                var filePath = Path.Combine(outputPath, fileName);
                                
                                // Skip if we've already processed this icon name + format combination
                                var uniqueKey = $"{iconInfo.Name}_{format}";
                                if (processedIcons.Contains(uniqueKey))
                                {
                                    Console.WriteLine($"  ??  Skipping duplicate: {iconInfo.Name}.{format}");
                                    continue;
                                }
                                
                                // Download and save the icon
                                var imageData = await _figmaClient.DownloadImageAsync(imageUrl);
                                if (imageData != null)
                                {
                                    // Handle file name conflicts by appending a number
                                    var finalFilePath = GetUniqueFilePath(filePath);
                                    await File.WriteAllBytesAsync(finalFilePath, imageData);
                                    
                                    processedIcons.Add(uniqueKey);
                                    
                                    exportedIcons.Add(new ExportedIcon
                                    {
                                        Name = iconInfo.Name,
                                        Format = format,
                                        FilePath = finalFilePath,
                                        RelativePath = Path.GetFileName(finalFilePath),
                                        FigmaId = iconInfo.Id,
                                        Width = iconInfo.BoundingBox.Width,
                                        Height = iconInfo.BoundingBox.Height
                                    });
                                    
                                    Console.WriteLine($"  ? {Path.GetFileName(finalFilePath)}");
                                }
                                else
                                {
                                    Console.WriteLine($"  ? Failed to download: {iconInfo.Name}");
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"? Error exporting batch: {ex.Message}");
                }

                // Add delay to respect API rate limits
                if (i + batchSize < icons.Count)
                {
                    await Task.Delay(100);
                }
            }

            return exportedIcons;
        }

        private string GetUniqueFilePath(string originalPath)
        {
            if (!File.Exists(originalPath))
                return originalPath;

            var directory = Path.GetDirectoryName(originalPath);
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(originalPath);
            var extension = Path.GetExtension(originalPath);
            
            var counter = 1;
            string newPath;
            
            do
            {
                var newFileName = $"{fileNameWithoutExtension}_{counter}{extension}";
                newPath = Path.Combine(directory ?? "", newFileName);
                counter++;
            }
            while (File.Exists(newPath));
            
            return newPath;
        }

        private async Task GenerateIconManifest(List<ExportedIcon> icons, string outputPath)
        {
            var manifestPath = Path.Combine(outputPath, "icon-manifest.json");
            
            // Group by name and handle duplicates
            var groupedIcons = icons.GroupBy(i => i.Name).Select(group => 
            {
                var first = group.First();
                var formats = new Dictionary<string, string>();
                
                // Handle duplicate formats by taking the first occurrence
                foreach (var icon in group)
                {
                    if (!formats.ContainsKey(icon.Format))
                    {
                        formats[icon.Format] = icon.RelativePath;
                    }
                }
                
                return new
                {
                    name = group.Key,
                    figmaId = first.FigmaId,
                    width = first.Width,
                    height = first.Height,
                    formats = formats
                };
            }).ToArray();
            
            var manifest = new
            {
                generatedAt = DateTime.UtcNow,
                totalIcons = groupedIcons.Length,
                formats = icons.Select(i => i.Format).Distinct().ToArray(),
                icons = groupedIcons
            };

            var json = Newtonsoft.Json.JsonConvert.SerializeObject(manifest, Newtonsoft.Json.Formatting.Indented);
            await File.WriteAllTextAsync(manifestPath, json);
            
            Console.WriteLine($"? Generated icon manifest: {manifestPath}");
        }

        private async Task GenerateBlazorIconComponent(List<ExportedIcon> icons, string outputPath, string namespaceName)
        {
            var componentPath = Path.Combine(outputPath, "Icon.razor");
            var codeBehindPath = Path.Combine(outputPath, "Icon.razor.cs");
            
            // Generate the razor component
            var razorContent = GenerateIconRazorTemplate();
            await File.WriteAllTextAsync(componentPath, razorContent);

            // Generate the code-behind with all icon definitions
            var codeBehindContent = GenerateIconCodeBehind(icons, namespaceName);
            await File.WriteAllTextAsync(codeBehindPath, codeBehindContent);

            // Generate icon enum
            var enumPath = Path.Combine(outputPath, "IconType.cs");
            var enumContent = GenerateIconEnum(icons, namespaceName);
            await File.WriteAllTextAsync(enumPath, enumContent);

            Console.WriteLine($"? Generated Blazor icon component: {componentPath}");
        }

        private string GenerateIconRazorTemplate()
        {
            return @"@using Microsoft.AspNetCore.Components

@if (Type != IconType.None)
{
    @if (Format == IconFormat.Svg)
    {
        <img src=""@GetIconPath()"" alt=""@Type.ToString()"" class=""@CssClass"" style=""@StyleAttribute"" @attributes=""@AdditionalAttributes"" />
    }
    else
    {
        <img src=""@GetIconPath()"" alt=""@Type.ToString()"" class=""@CssClass"" style=""@StyleAttribute"" @attributes=""@AdditionalAttributes"" />
    }
}";
        }

        private string GenerateIconCodeBehind(List<ExportedIcon> icons, string namespaceName)
        {
            var sb = new StringBuilder();
            
            sb.AppendLine("using Microsoft.AspNetCore.Components;");
            sb.AppendLine();
            sb.AppendLine($"namespace {namespaceName}");
            sb.AppendLine("{");
            sb.AppendLine("    public partial class Icon : ComponentBase");
            sb.AppendLine("    {");
            sb.AppendLine("        [Parameter] public IconType Type { get; set; } = IconType.None;");
            sb.AppendLine("        [Parameter] public IconFormat Format { get; set; } = IconFormat.Svg;");
            sb.AppendLine("        [Parameter] public string? CssClass { get; set; }");
            sb.AppendLine("        [Parameter] public string? Style { get; set; }");
            sb.AppendLine("        [Parameter] public int? Width { get; set; }");
            sb.AppendLine("        [Parameter] public int? Height { get; set; }");
            sb.AppendLine("        [Parameter(CaptureUnmatchedValues = true)] public IDictionary<string, object>? AdditionalAttributes { get; set; }");
            sb.AppendLine();
            sb.AppendLine("        private string StyleAttribute => BuildStyleAttribute();");
            sb.AppendLine();
            sb.AppendLine("        private string BuildStyleAttribute()");
            sb.AppendLine("        {");
            sb.AppendLine("            var styles = new List<string>();");
            sb.AppendLine("            if (!string.IsNullOrEmpty(Style)) styles.Add(Style);");
            sb.AppendLine("            if (Width.HasValue) styles.Add($\"width: {Width}px\");");
            sb.AppendLine("            if (Height.HasValue) styles.Add($\"height: {Height}px\");");
            sb.AppendLine("            return string.Join(\"; \", styles);");
            sb.AppendLine("        }");
            sb.AppendLine();
            sb.AppendLine("        private string GetIconPath()");
            sb.AppendLine("        {");
            sb.AppendLine("            var formatFolder = Format.ToString().ToLower();");
            sb.AppendLine("            var extension = Format.ToString().ToLower();");
            sb.AppendLine("            return Type switch");
            sb.AppendLine("            {");

            // Add cases for each icon
            var distinctIcons = icons.GroupBy(i => i.Name).Select(g => g.Key).Distinct().ToList();
            foreach (var iconName in distinctIcons)
            {
                var enumName = ToPascalCase(iconName);
                sb.AppendLine($"                IconType.{enumName} => $\"icons/{{formatFolder}}/{iconName}.{{extension}}\",");
            }

            sb.AppendLine("                _ => \"\"");
            sb.AppendLine("            };");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine("    public enum IconFormat");
            sb.AppendLine("    {");
            sb.AppendLine("        Svg,");
            sb.AppendLine("        Png,");
            sb.AppendLine("        Jpg");
            sb.AppendLine("    }");
            sb.AppendLine("}");

            return sb.ToString();
        }

        private string GenerateIconEnum(List<ExportedIcon> icons, string namespaceName)
        {
            var sb = new StringBuilder();
            
            sb.AppendLine($"namespace {namespaceName}");
            sb.AppendLine("{");
            sb.AppendLine("    public enum IconType");
            sb.AppendLine("    {");
            sb.AppendLine("        None,");

            // Remove duplicates by using distinct icon names
            var distinctIcons = icons.Select(i => i.Name).Distinct().OrderBy(name => name);
            foreach (var iconName in distinctIcons)
            {
                var enumName = ToPascalCase(iconName);
                sb.AppendLine($"        {enumName},");
            }

            sb.AppendLine("    }");
            sb.AppendLine("}");

            return sb.ToString();
        }

        private string ToPascalCase(string input)
        {
            if (string.IsNullOrEmpty(input)) return "Icon";
            
            var words = input.Split(new[] { '-', '_', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var result = string.Join("", words.Select(word => 
                char.ToUpper(word[0]) + word.Substring(1).ToLower()));
            
            // Ensure it starts with a letter
            if (char.IsDigit(result[0]))
                result = "Icon" + result;
                
            return result;
        }
    }

    public class IconExportOptions
    {
        public string[] Formats { get; set; } = { "svg" };
        public double Scale { get; set; } = 1.0;
        public string? IconFrameName { get; set; }
        public string? NodeId { get; set; }  // Add node ID support
        public bool GenerateManifest { get; set; } = true;
        public bool GenerateBlazorComponent { get; set; } = true;
        public string ComponentNamespace { get; set; } = "Components.Icons";
        public string FilterMode { get; set; } = "smart"; // smart, named-only, components-only, all
    }

    public class ExportedIcon
    {
        public string Name { get; set; } = "";
        public string Format { get; set; } = "";
        public string FilePath { get; set; } = "";
        public string RelativePath { get; set; } = "";
        public string FigmaId { get; set; } = "";
        public double Width { get; set; }
        public double Height { get; set; }
    }
}