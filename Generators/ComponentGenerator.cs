using FigmaParser.Models;
using Scriban;
using System.Text;

namespace FigmaParser.Generators
{
    public class ComponentGenerator
    {
        public async Task<RazorComponent> GenerateComponentAsync(ComponentTree tree, ComponentType type, string namespaceName)
        {
            var componentName = SanitizeComponentName(tree.Name);
            var template = GetComponentTemplate(type);
            
            var razorContent = await GenerateRazorContentAsync(tree, template, namespaceName);
            var codeBehind = await GenerateCodeBehindAsync(tree, componentName, namespaceName);
            var cssContent = await GenerateCssContentAsync(tree, componentName);
            
            return new RazorComponent
            {
                Name = componentName,
                Template = razorContent,
                CodeBehind = codeBehind,
                CssContent = cssContent,
                Type = type,
                Dependencies = ExtractDependencies(tree)
            };
        }

        public async Task WriteComponentAsync(RazorComponent component, string outputPath, ComponentType type)
        {
            // Validate before writing
            if (!ValidateRazorContent(component.Template))
            {
                Console.WriteLine($"⚠️  Validation failed for component: {component.Name}");
            }
            
            var typeFolder = type.ToString().ToLower() + "s";
            var componentPath = Path.Combine(outputPath, "Components", typeFolder, component.Name);
            Directory.CreateDirectory(componentPath);
            
            await File.WriteAllTextAsync(
                Path.Combine(componentPath, $"{component.Name}.razor"), 
                component.Template);
                
            await File.WriteAllTextAsync(
                Path.Combine(componentPath, $"{component.Name}.razor.cs"), 
                component.CodeBehind);
                
            await File.WriteAllTextAsync(
                Path.Combine(componentPath, $"{component.Name}.razor.css"), 
                component.CssContent);

            await EnsureProjectFileAsync(outputPath);
                
            Console.WriteLine($"✅ Generated component: {component.Name}");
        }

        private static async Task EnsureProjectFileAsync(string outputPath)
        {
            var csprojPath = Path.Combine(outputPath, "ComponentLibrary.csproj");
            if (File.Exists(csprojPath)) return;

            var csproj = new StringBuilder();
            csproj.AppendLine("<Project Sdk=\"Microsoft.NET.Sdk.Razor\">");
            csproj.AppendLine();
            csproj.AppendLine("  <PropertyGroup>");
            csproj.AppendLine("    <TargetFramework>net9.0</TargetFramework>");
            csproj.AppendLine("    <Nullable>enable</Nullable>");
            csproj.AppendLine("    <ImplicitUsings>enable</ImplicitUsings>");
            csproj.AppendLine("    <RootNamespace>Components</RootNamespace>");
            csproj.AppendLine("  </PropertyGroup>");
            csproj.AppendLine();
            csproj.AppendLine("  <ItemGroup>");
            csproj.AppendLine("    <PackageReference Include=\"Microsoft.AspNetCore.Components.Web\" Version=\"9.0.0\" />");
            csproj.AppendLine("  </ItemGroup>");
            csproj.AppendLine();
            csproj.AppendLine("</Project>");
            Directory.CreateDirectory(outputPath);
            await File.WriteAllTextAsync(csprojPath, csproj.ToString());
            Console.WriteLine($"📦 Created ComponentLibrary.csproj at: {outputPath}");
        }

        private bool ValidateRazorContent(string razorContent)
        {
            var issues = new List<string>();
            
            // Check for malformed HTML tags
            if (razorContent.Contains("< class=") || razorContent.Contains("</>"))
            {
                issues.Add("Malformed HTML tags detected");
            }
            
            // Check for dynamic tag issues
            if (razorContent.Contains("{{") && razorContent.Contains("}}") && 
                (razorContent.Contains("<{{") || razorContent.Contains("}}>")) )
            {
                issues.Add("Unresolved template variables in HTML tags");
            }
            
            // Check for missing @using directive
            if (!razorContent.Contains("@using Microsoft.AspNetCore.Components"))
            {
                issues.Add("Missing @using Microsoft.AspNetCore.Components directive");
            }
            
            if (issues.Any())
            {
                Console.WriteLine($"Component validation issues: {string.Join(", ", issues)}");
                return false;
            }
            
            return true;
        }

        private async Task<string> GenerateRazorContentAsync(ComponentTree tree, string template, string namespaceName)
        {
            var templateObj = Template.Parse(template);
            
            var model = new
            {
                component_name = tree.Name,
                has_children = tree.Children.Any(),
                children = tree.Children.Select(MapToTemplateChild),
                has_text = tree.Type == "TEXT",
                text_content = tree.Properties.GetValueOrDefault("characters", ""),
                css_class = $"{tree.Name.ToLower()}-component",
                styles = MapStylesToTemplate(tree.Styles),
                tag_name = GetHtmlTag(tree.Type),
                namespace_name = namespaceName
            };
            
            return await templateObj.RenderAsync(model);
        }

        private object MapToTemplateChild(ComponentTree child)
        {
            return new
            {
                name = child.Name,
                type = child.Type,
                is_text = child.Type == "TEXT",
                content = child.Properties.GetValueOrDefault("characters", ""),
                tag_name = GetHtmlTag(child.Type),
                css_class = $"{child.Name.ToLower()}",
                has_children = child.Children.Any(),
                children = child.Children.Select(MapToTemplateChild)
            };
        }

        private object MapStylesToTemplate(StyleProperties styles)
        {
            return new
            {
                BackgroundColor = styles.BackgroundColor,
                TextColor = styles.TextColor,
                FontFamily = styles.FontFamily,
                FontSize = styles.FontSize,
                FontWeight = styles.FontWeight,
                Padding = styles.Padding,
                Margin = styles.Margin,
                BorderRadius = styles.BorderRadius,
                Display = styles.Display,
                FlexDirection = styles.FlexDirection
            };
        }

        private string GetComponentTemplate(ComponentType type)
        {
            return type switch
            {
                ComponentType.Atom => GetAtomTemplate(),
                ComponentType.Molecule => GetMoleculeTemplate(),
                ComponentType.Organism => GetOrganismTemplate(),
                _ => GetAtomTemplate()
            };
        }

        private string GetAtomTemplate()
        {
            return @"
@namespace {{ namespace_name }}
@using Microsoft.AspNetCore.Components

<div class=""{{ css_class }}"" @attributes=""AdditionalAttributes"">
    {{~ if has_text ~}}
        {{ text_content }}
    {{~ else ~}}
        @ChildContent
    {{~ end ~}}
</div>
";
        }

        private string GetMoleculeTemplate()
        {
            return @"
@namespace {{ namespace_name }}
@using Microsoft.AspNetCore.Components

<div class=""{{ css_class }}"" @attributes=""AdditionalAttributes"">
    {{~ if has_text ~}}
        <span class=""text-content"">{{ text_content }}</span>
    {{~ end ~}}
    
    {{~ for child in children ~}}
        {{~ if child.is_text ~}}
            <span class=""{{ child.css_class }}"">{{ child.content }}</span>
        {{~ else ~}}
            <div class=""{{ child.css_class }}"">
                {{~ if child.has_children ~}}
                    @ChildContent
                {{~ end ~}}
            </div>
        {{~ end ~}}
    {{~ end ~}}
</div>
";
        }

        private string GetOrganismTemplate()
        {
            return @"
@namespace {{ namespace_name }}
@using Microsoft.AspNetCore.Components

<section class=""{{ css_class }}"" @attributes=""AdditionalAttributes"">
    {{~ if has_text ~}}
        <header class=""organism-header"">
            <h2>{{ text_content }}</h2>
        </header>
    {{~ end ~}}
    
    <div class=""organism-content"">
        {{~ for child in children ~}}
            {{~ if child.is_text ~}}
                <div class=""text-block {{ child.css_class }}"">{{ child.content }}</div>
            {{~ else ~}}
                <div class=""{{ child.css_class }}"">
                    {{~ if child.has_children ~}}
                        @ChildContent
                    {{~ end ~}}
                </div>
            {{~ end ~}}
        {{~ end ~}}
        
        @ChildContent
    </div>
</section>
";
        }

        private async Task<string> GenerateCodeBehindAsync(ComponentTree tree, string componentName, string namespaceName)
        {
            var analysis = AnalyseComponent(tree);

            var sb = new StringBuilder();
            sb.AppendLine("using Microsoft.AspNetCore.Components;");
            if (analysis.HasInteraction)
                sb.AppendLine("using Microsoft.AspNetCore.Components.Web;");
            sb.AppendLine();
            sb.AppendLine($"namespace {namespaceName}");
            sb.AppendLine("{");
            sb.AppendLine($"    public partial class {componentName} : ComponentBase");
            sb.AppendLine("    {");

            // ── Search pattern ─────────────────────────────────────────────
            if (analysis.IsSearchComponent)
            {
                sb.AppendLine("        /// <summary>Current search value. Supports @bind-SearchText.</summary>");
                sb.AppendLine("        [Parameter] public string SearchText { get; set; } = string.Empty;");
                sb.AppendLine("        [Parameter] public EventCallback<string> SearchTextChanged { get; set; }");
                sb.AppendLine("        [Parameter] public EventCallback<string> OnSearch { get; set; }");
                sb.AppendLine($"        [Parameter] public string Placeholder {{ get; set; }} = \"{analysis.PlaceholderText}\";");
                if (analysis.HasLogo)
                    sb.AppendLine("        [Parameter] public string LogoSrc { get; set; } = \"_content/ComponentLibrary/images/logo.png\";");
                sb.AppendLine();
                sb.AppendLine("        private async Task HandleInput(ChangeEventArgs e)");
                sb.AppendLine("        {");
                sb.AppendLine("            SearchText = e.Value?.ToString() ?? string.Empty;");
                sb.AppendLine("            await SearchTextChanged.InvokeAsync(SearchText);");
                sb.AppendLine("        }");
                sb.AppendLine();
                sb.AppendLine("        private async Task HandleKeyDown(KeyboardEventArgs e)");
                sb.AppendLine("        {");
                sb.AppendLine("            if (e.Key == \"Enter\")");
                sb.AppendLine("                await OnSearch.InvokeAsync(SearchText);");
                sb.AppendLine("        }");
                sb.AppendLine();
                sb.AppendLine("        private async Task HandleLogoClick()");
                sb.AppendLine("        {");
                sb.AppendLine("            await OnSearch.InvokeAsync(SearchText);");
                sb.AppendLine("        }");
                sb.AppendLine();
                sb.AppendLine("        private async Task ClearSearch()");
                sb.AppendLine("        {");
                sb.AppendLine("            SearchText = string.Empty;");
                sb.AppendLine("            await SearchTextChanged.InvokeAsync(SearchText);");
                sb.AppendLine("        }");
            }
            else
            {
                // ── Text parameters ────────────────────────────────────────
                foreach (var label in analysis.TextLabels)
                {
                    sb.AppendLine($"        [Parameter] public string {label.ParameterName} {{ get; set; }} = \"{label.DefaultValue}\";");
                }

                // ── Image parameters ───────────────────────────────────────
                if (analysis.HasImage)
                {
                    sb.AppendLine("        [Parameter] public string ImageSrc { get; set; } = string.Empty;");
                    sb.AppendLine("        [Parameter] public string ImageAlt { get; set; } = string.Empty;");
                }

                // ── Click callback ─────────────────────────────────────────
                if (analysis.HasButton)
                {
                    sb.AppendLine("        [Parameter] public EventCallback OnClick { get; set; }");
                }

                if (!analysis.TextLabels.Any() && !analysis.HasImage && !analysis.HasButton)
                {
                    sb.AppendLine("        [Parameter] public RenderFragment? ChildContent { get; set; }");
                }
            }

            sb.AppendLine();
            sb.AppendLine("        [Parameter(CaptureUnmatchedValues = true)]");
            sb.AppendLine("        public IDictionary<string, object>? AdditionalAttributes { get; set; }");
            sb.AppendLine("    }");
            sb.AppendLine("}");

            return sb.ToString();
        }

        // ── Component analysis ────────────────────────────────────────────────

        private ComponentAnalysis AnalyseComponent(ComponentTree tree)
        {
            var analysis = new ComponentAnalysis();
            var allNodes = FlattenTree(tree);
            var allNames = allNodes.Select(n => n.Name.ToLower()).ToList();

            analysis.IsSearchComponent =
                allNames.Any(n => n.Contains("search") || n.Contains("searchbar"));

            analysis.HasLogo =
                allNames.Any(n => n.Contains("logo") || n.Contains("brand") || n.Contains("icon"));

            analysis.HasButton =
                allNames.Any(n => n.Contains("button") || n.Contains("btn")) ||
                allNodes.Any(n => n.Type == "COMPONENT" || n.Type == "INSTANCE");

            analysis.HasImage =
                allNames.Any(n => n.Contains("image") || n.Contains("photo") || n.Contains("thumbnail"));

            analysis.HasInteraction = analysis.IsSearchComponent || analysis.HasButton;

            // Placeholder text from any TEXT node whose name contains "placeholder" or from characters
            var placeholderNode = allNodes.FirstOrDefault(n =>
                n.Type == "TEXT" &&
                (n.Name.ToLower().Contains("placeholder") || n.Name.ToLower().Contains("search")));
            if (placeholderNode != null)
                analysis.PlaceholderText =
                    placeholderNode.Properties.GetValueOrDefault("characters", "")?.ToString() ?? string.Empty;

            // Collect labelled text nodes as parameters (skip search placeholders)
            if (!analysis.IsSearchComponent)
            {
                foreach (var node in allNodes.Where(n => n.Type == "TEXT"))
                {
                    var paramName = SanitizePropertyName(node.Name);
                    var defaultVal = node.Properties.GetValueOrDefault("characters", "")?.ToString() ?? string.Empty;
                    if (!analysis.TextLabels.Any(t => t.ParameterName == paramName))
                        analysis.TextLabels.Add((paramName, defaultVal));
                }
            }

            return analysis;
        }

        private IEnumerable<ComponentTree> FlattenTree(ComponentTree node)
        {
            yield return node;
            foreach (var child in node.Children)
                foreach (var n in FlattenTree(child))
                    yield return n;
        }

        private record ComponentAnalysis
        {
            public bool IsSearchComponent { get; set; }
            public bool HasLogo { get; set; }
            public bool HasButton { get; set; }
            public bool HasImage { get; set; }
            public bool HasInteraction { get; set; }
            public string PlaceholderText { get; set; } = string.Empty;
            public List<(string ParameterName, string DefaultValue)> TextLabels { get; set; } = [];
        }

        private async Task<string> GenerateCssContentAsync(ComponentTree tree, string componentName)
        {
            var cssBuilder = new StringBuilder();
            var className = $".{componentName.ToLower()}-component";
            
            cssBuilder.AppendLine($"{className} {{");
            
            // Add base styling for better visual appearance
            cssBuilder.AppendLine($"    box-sizing: border-box;");
            cssBuilder.AppendLine($"    position: relative;");
            
            if (!string.IsNullOrEmpty(tree.Styles.Display))
                cssBuilder.AppendLine($"    display: {tree.Styles.Display};");
            else
                cssBuilder.AppendLine($"    display: flex;"); // Default to flex for better layout
                
            if (!string.IsNullOrEmpty(tree.Styles.FlexDirection))
                cssBuilder.AppendLine($"    flex-direction: {tree.Styles.FlexDirection};");
            else
                cssBuilder.AppendLine($"    flex-direction: column;"); // Default column layout
                
            if (!string.IsNullOrEmpty(tree.Styles.BackgroundColor))
                cssBuilder.AppendLine($"    background-color: {tree.Styles.BackgroundColor};");
            else if (componentName.ToLower().Contains("card"))
                cssBuilder.AppendLine($"    background-color: #ffffff;"); // Default card background
                
            if (!string.IsNullOrEmpty(tree.Styles.TextColor))
                cssBuilder.AppendLine($"    color: {tree.Styles.TextColor};");
            else
                cssBuilder.AppendLine($"    color: #333333;"); // Default text color
                
            if (!string.IsNullOrEmpty(tree.Styles.Padding))
                cssBuilder.AppendLine($"    padding: {tree.Styles.Padding};");
            else if (componentName.ToLower().Contains("card"))
                cssBuilder.AppendLine($"    padding: 16px;"); // Default card padding
                
            if (!string.IsNullOrEmpty(tree.Styles.BorderRadius))
                cssBuilder.AppendLine($"    border-radius: {tree.Styles.BorderRadius};");
            else if (componentName.ToLower().Contains("card"))
                cssBuilder.AppendLine($"    border-radius: 8px;"); // Default card radius
                
            // Add component-specific styling
            if (componentName.ToLower().Contains("card"))
            {
                cssBuilder.AppendLine($"    box-shadow: 0 2px 8px rgba(0,0,0,0.1);");
                cssBuilder.AppendLine($"    min-height: 200px;");
                cssBuilder.AppendLine($"    gap: 12px;");
            }
            else if (componentName.ToLower().Contains("button"))
            {
                cssBuilder.AppendLine($"    background-color: #007bff;");
                cssBuilder.AppendLine($"    color: white;");
                cssBuilder.AppendLine($"    border: none;");
                cssBuilder.AppendLine($"    padding: 12px 24px;");
                cssBuilder.AppendLine($"    border-radius: 6px;");
                cssBuilder.AppendLine($"    cursor: pointer;");
                cssBuilder.AppendLine($"    font-weight: 500;");
                cssBuilder.AppendLine($"    transition: all 0.2s ease;");
            }
            else if (componentName.ToLower().Contains("nav"))
            {
                cssBuilder.AppendLine($"    background-color: #2c5530;");
                cssBuilder.AppendLine($"    color: white;");
                cssBuilder.AppendLine($"    padding: 12px 16px;");
                cssBuilder.AppendLine($"    flex-direction: row;");
                cssBuilder.AppendLine($"    justify-content: space-between;");
                cssBuilder.AppendLine($"    align-items: center;");
            }
                
            cssBuilder.AppendLine("}");
            
            // Add hover states for interactive components
            if (componentName.ToLower().Contains("button"))
            {
                cssBuilder.AppendLine($"\n{className}:hover {{");
                cssBuilder.AppendLine($"    background-color: #0056b3;");
                cssBuilder.AppendLine($"    transform: translateY(-1px);");
                cssBuilder.AppendLine("}");
            }
            
            // Generate child styles recursively with better defaults
            GenerateChildCss(tree, cssBuilder, componentName);
            
            return cssBuilder.ToString();
        }

        private void GenerateChildCss(ComponentTree tree, StringBuilder css, string parentName)
        {
            foreach (var child in tree.Children)
            {
                var childClass = $".{parentName.ToLower()}-component .{child.Name.ToLower()}";
                css.AppendLine($"\n{childClass} {{");
                
                // Apply child-specific styling
                if (!string.IsNullOrEmpty(child.Styles.FontSize))
                    css.AppendLine($"    font-size: {child.Styles.FontSize};");
                else if (child.Type == "TEXT")
                    css.AppendLine($"    font-size: 14px;"); // Default text size
                    
                if (!string.IsNullOrEmpty(child.Styles.FontWeight))
                    css.AppendLine($"    font-weight: {child.Styles.FontWeight};");
                    
                if (!string.IsNullOrEmpty(child.Styles.BackgroundColor))
                    css.AppendLine($"    background-color: {child.Styles.BackgroundColor};");
                    
                if (!string.IsNullOrEmpty(child.Styles.TextColor))
                    css.AppendLine($"    color: {child.Styles.TextColor};");
                    
                // Add default spacing and layout
                if (child.Children.Any())
                {
                    css.AppendLine($"    display: flex;");
                    css.AppendLine($"    flex-direction: column;");
                    css.AppendLine($"    gap: 8px;");
                }
                
                // Component-specific child styling
                var childNameLower = child.Name.ToLower();
                if (childNameLower.Contains("photo") || childNameLower.Contains("image"))
                {
                    css.AppendLine($"    width: 100%;");
                    css.AppendLine($"    height: 150px;");
                    css.AppendLine($"    background-color: #f0f0f0;");
                    css.AppendLine($"    border-radius: 6px;");
                    css.AppendLine($"    background-image: url('data:image/svg+xml,<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"%23ccc\"><path d=\"M21 19V5c0-1.1-.9-2-2-2H5c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h14c1.1 0 2-.9 2-2zM8.5 13.5l2.5 3.01L14.5 12l4.5 6H5l3.5-4.5z\"/></svg>');");
                    css.AppendLine($"    background-repeat: no-repeat;");
                    css.AppendLine($"    background-position: center;");
                    css.AppendLine($"    background-size: 48px;");
                }
                else if (childNameLower.Contains("pagination"))
                {
                    css.AppendLine($"    display: flex;");
                    css.AppendLine($"    flex-direction: row;");
                    css.AppendLine($"    gap: 8px;");
                    css.AppendLine($"    justify-content: center;");
                    css.AppendLine($"    margin: 12px 0;");
                }
                else if (childNameLower.Contains("rectangle") && parentName.ToLower().Contains("pagination"))
                {
                    css.AppendLine($"    width: 8px;");
                    css.AppendLine($"    height: 8px;");
                    css.AppendLine($"    border-radius: 50%;");
                    css.AppendLine($"    background-color: #ddd;");
                }
                else if (childNameLower.Contains("arrow") || childNameLower.Contains("control"))
                {
                    css.AppendLine($"    display: flex;");
                    css.AppendLine($"    align-items: center;");
                    css.AppendLine($"    justify-content: center;");
                    css.AppendLine($"    width: 40px;");
                    css.AppendLine($"    height: 40px;");
                    css.AppendLine($"    border-radius: 50%;");
                    css.AppendLine($"    background-color: rgba(255,255,255,0.9);");
                    css.AppendLine($"    cursor: pointer;");
                    css.AppendLine($"    box-shadow: 0 2px 4px rgba(0,0,0,0.1);");
                }
                else if (childNameLower.Contains("tag"))
                {
                    css.AppendLine($"    position: absolute;");
                    css.AppendLine($"    top: 12px;");
                    css.AppendLine($"    right: 12px;");
                    css.AppendLine($"    background-color: rgba(0,0,0,0.7);");
                    css.AppendLine($"    color: white;");
                    css.AppendLine($"    padding: 4px 8px;");
                    css.AppendLine($"    border-radius: 4px;");
                    css.AppendLine($"    font-size: 12px;");
                    css.AppendLine($"    font-weight: 500;");
                }
                    
                css.AppendLine("}");
                
                // Recursively generate styles for grandchildren
                GenerateChildCss(child, css, parentName);
            }
        }

        private List<object> ExtractParameters(ComponentTree tree)
        {
            var parameters = new List<object>();
            
            // Add common parameters based on component type
            if (tree.Type == "TEXT")
            {
                parameters.Add(new { type = "string", name = "Text", default_value = $" = \"{tree.Properties.GetValueOrDefault("characters", "")}\";" });
            }
            
            // Add extracted component properties
            foreach (var prop in tree.Properties)
            {
                if (prop.Key != "characters") // Skip text content
                {
                    parameters.Add(new 
                    { 
                        type = InferParameterType(prop.Value), 
                        name = SanitizePropertyName(prop.Key), 
                        default_value = $" = {FormatDefaultValue(prop.Value)};" 
                    });
                }
            }
            
            return parameters;
        }

        private string InferParameterType(object value)
        {
            return value switch
            {
                string => "string",
                int => "int",
                double => "double",
                bool => "bool",
                _ => "string"
            };
        }

        private string FormatDefaultValue(object value)
        {
            return value switch
            {
                string s => $"\"{s}\"",
                bool b => b.ToString().ToLower(),
                null => "null",
                _ => value.ToString() ?? "null"
            };
        }

        private string SanitizePropertyName(string name)
        {
            return char.ToUpper(name[0]) + name.Substring(1);
        }

        private string SanitizeComponentName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "Component";

            var sanitized = new string(name.Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray());
            var words = sanitized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            
            var result = string.Join("", words.Select(w => char.ToUpper(w[0]) + w.Substring(1).ToLower()));
            
            if (string.IsNullOrEmpty(result) || char.IsDigit(result[0]))
                result = "Component" + result;
                
            return result;
        }

        private string GetHtmlTag(string figmaType)
        {
            return figmaType switch
            {
                "TEXT" => "span",
                "FRAME" => "div", 
                "RECTANGLE" => "div",
                "ELLIPSE" => "div",
                "GROUP" => "div",
                "INSTANCE" when figmaType.Contains("Button") => "button",
                "COMPONENT" => "div",
                "COMPONENT_SET" => "div",
                _ => "div" // Default to div for safety
            };
        }

        private List<string> ExtractDependencies(ComponentTree tree)
        {
            var dependencies = new List<string> { "Microsoft.AspNetCore.Components" };
            
            if (tree.Children.Any(c => c.Type == "TEXT"))
                dependencies.Add("Microsoft.AspNetCore.Components.Web");
                
            return dependencies;
        }

        public async Task GenerateComponents(List<ComponentTree> components, string outputPath)
        {
            var componentGenerator = new ComponentGenerator();
            var previewGenerator = new PreviewPageGenerator();
            var generatedNames = new HashSet<string>(); // Track generated names
            
            foreach (var component in components)
            {
                // Skip duplicates
                if (generatedNames.Contains(component.Name))
                {
                    Console.WriteLine($"⚠️  Skipping duplicate component: {component.Name}");
                    continue;
                }
                
                Console.WriteLine($"🔧 Generating: {component.Name}");
                
                // 🔧 FIX: Generate proper namespace based on component type and name
                var typeFolder = component.ComponentType.ToString().ToLower() + "s";
                var properNamespace = $"ComponentLibrary.Components.{typeFolder}.{component.Name}";
                
                var razorComponent = await componentGenerator.GenerateComponentAsync(
                    component, component.ComponentType, "Components"); // consistent namespace
                await componentGenerator.WriteComponentAsync(
                    razorComponent, outputPath, component.ComponentType);
                
                var route = $"/preview/{component.Name.ToLower()}";
                await previewGenerator.GeneratePreviewAsync(
                    component.Name, route, outputPath);
                    
                generatedNames.Add(component.Name); // Track generated component
            }
        }
    }
}