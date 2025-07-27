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
            
            var razorContent = await GenerateRazorContentAsync(tree, template);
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
        }

        private async Task<string> GenerateRazorContentAsync(ComponentTree tree, string template)
        {
            var templateObj = Template.Parse(template);
            
            var model = new
            {
                ComponentName = tree.Name,
                HasChildren = tree.Children.Any(),
                Children = tree.Children.Select(MapToTemplateChild),
                HasText = tree.Type == "TEXT",
                TextContent = tree.Properties.GetValueOrDefault("characters", ""),
                CssClass = $"{tree.Name.ToLower()}-component",
                Styles = MapStylesToTemplate(tree.Styles)
            };
            
            return await templateObj.RenderAsync(model);
        }

        private object MapToTemplateChild(ComponentTree child)
        {
            return new
            {
                Name = child.Name,
                Type = child.Type,
                IsText = child.Type == "TEXT",
                Content = child.Properties.GetValueOrDefault("characters", ""),
                TagName = GetHtmlTag(child.Type),
                CssClass = $"{child.Name.ToLower()}",
                HasChildren = child.Children.Any(),
                Children = child.Children.Select(MapToTemplateChild)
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
@using Microsoft.AspNetCore.Components

<{{ tag_name }} class=""{{ css_class }}"" @attributes=""AdditionalAttributes"">
    {{~ if has_text ~}}
        {{ text_content }}
    {{~ else ~}}
        @ChildContent
    {{~ end ~}}
</{{ tag_name }}>
";
        }

        private string GetMoleculeTemplate()
        {
            return @"
@using Microsoft.AspNetCore.Components

<div class=""{{ css_class }}"" @attributes=""AdditionalAttributes"">
    {{~ if has_text ~}}
        <span class=""text-content"">{{ text_content }}</span>
    {{~ end ~}}
    
    {{~ for child in children ~}}
        {{~ if child.is_text ~}}
            <span class=""{{ child.css_class }}"">{{ child.content }}</span>
        {{~ else ~}}
            <{{ child.tag_name }} class=""{{ child.css_class }}"">
                {{~ if child.has_children ~}}
                    @* Render child content *@
                {{~ end ~}}
            </{{ child.tag_name }}>
        {{~ end ~}}
    {{~ end ~}}
    
    @ChildContent
</div>
";
        }

        private string GetOrganismTemplate()
        {
            return @"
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
                <{{ child.tag_name }} class=""{{ child.css_class }}"">
                    {{~ if child.has_children ~}}
                        @* Render nested content *@
                    {{~ end ~}}
                </{{ child.tag_name }}>
            {{~ end ~}}
        {{~ end ~}}
        
        @ChildContent
    </div>
</section>
";
        }

        private async Task<string> GenerateCodeBehindAsync(ComponentTree tree, string componentName, string namespaceName)
        {
            var parameters = ExtractParameters(tree);
            
            var codeTemplate = @"
using Microsoft.AspNetCore.Components;

namespace {{ namespace }}
{
    public partial class {{ component_name }} : ComponentBase
    {
        {{~ for param in parameters ~}}
        [Parameter] public {{ param.type }} {{ param.name }} { get; set; }{{ param.default_value }}
        {{~ end ~}}

        [Parameter] public RenderFragment? ChildContent { get; set; }
        [Parameter(CaptureUnmatchedValues = true)] public IDictionary<string, object>? AdditionalAttributes { get; set; }

        protected override void OnInitialized()
        {
            // Component initialization
        }
    }
}
";

            var template = Template.Parse(codeTemplate);
            return await template.RenderAsync(new
            {
                @namespace = namespaceName,
                component_name = componentName,
                parameters = parameters
            });
        }

        private async Task<string> GenerateCssContentAsync(ComponentTree tree, string componentName)
        {
            var cssBuilder = new StringBuilder();
            var className = $".{componentName.ToLower()}-component";
            
            cssBuilder.AppendLine($"{className} {{");
            
            if (!string.IsNullOrEmpty(tree.Styles.Display))
                cssBuilder.AppendLine($"    display: {tree.Styles.Display};");
            if (!string.IsNullOrEmpty(tree.Styles.FlexDirection))
                cssBuilder.AppendLine($"    flex-direction: {tree.Styles.FlexDirection};");
            if (!string.IsNullOrEmpty(tree.Styles.BackgroundColor))
                cssBuilder.AppendLine($"    background-color: var(--color-background, {tree.Styles.BackgroundColor});");
            if (!string.IsNullOrEmpty(tree.Styles.TextColor))
                cssBuilder.AppendLine($"    color: var(--color-text, {tree.Styles.TextColor});");
            if (!string.IsNullOrEmpty(tree.Styles.Padding))
                cssBuilder.AppendLine($"    padding: {tree.Styles.Padding};");
            if (!string.IsNullOrEmpty(tree.Styles.BorderRadius))
                cssBuilder.AppendLine($"    border-radius: {tree.Styles.BorderRadius};");
                
            cssBuilder.AppendLine("}");
            
            // Generate child styles recursively
            GenerateChildCss(tree, cssBuilder, componentName);
            
            return cssBuilder.ToString();
        }

        private void GenerateChildCss(ComponentTree tree, StringBuilder css, string parentName)
        {
            foreach (var child in tree.Children)
            {
                var childClass = $".{parentName.ToLower()}-component .{child.Name.ToLower()}";
                css.AppendLine($"\n{childClass} {{");
                
                if (!string.IsNullOrEmpty(child.Styles.FontSize))
                    css.AppendLine($"    font-size: var(--font-size-{child.Name.ToLower()}, {child.Styles.FontSize});");
                if (!string.IsNullOrEmpty(child.Styles.FontWeight))
                    css.AppendLine($"    font-weight: {child.Styles.FontWeight};");
                    
                css.AppendLine("}");
                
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
                "INSTANCE" when figmaType.Contains("Button") => "button",
                _ => "div"
            };
        }

        private List<string> ExtractDependencies(ComponentTree tree)
        {
            var dependencies = new List<string> { "Microsoft.AspNetCore.Components" };
            
            if (tree.Children.Any(c => c.Type == "TEXT"))
                dependencies.Add("Microsoft.AspNetCore.Components.Web");
                
            return dependencies;
        }
    }
}