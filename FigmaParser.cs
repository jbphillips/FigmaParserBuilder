using FigmaParser.Models;
using Newtonsoft.Json.Linq;
using Scriban;
using System.Text;

namespace FigmaParser
{
    public class FigmaParser
    {
        private readonly FigmaClient _figmaClient;
        private readonly DesignTokens _tokens;

        public FigmaParser(FigmaClient figmaClient, DesignTokens designTokens)
        {
            _figmaClient = figmaClient;
            _tokens = designTokens;
        }

        public async Task<ComponentTree> ParseFrameToComponentTreeAsync(string fileKey, string frameName)
        {
            var frameData = await _figmaClient.GetFrameAsync(fileKey, frameName);
            if (frameData == null) 
                throw new InvalidOperationException("Failed to retrieve frame data");

            var nodeData = frameData["nodes"]?.First()?.First()?["document"];
            return ParseNode(nodeData);
        }

        public async Task<List<RazorComponent>> GenerateRazorComponentsAsync(string fileKey, string frameName)
        {
            var componentTree = await ParseFrameToComponentTreeAsync(fileKey, frameName);
            return GenerateRazorFromTree(componentTree);
        }

        private ComponentTree ParseNode(JToken? node)
        {
            if (node == null) return new ComponentTree();

            var component = new ComponentTree
            {
                Id = node["id"]?.ToString() ?? "",
                Name = SanitizeComponentName(node["name"]?.ToString() ?? ""),
                Type = node["type"]?.ToString() ?? "",
                Styles = ExtractStyles(node),
                Properties = ExtractProperties(node)
            };

            // Parse children recursively
            var children = node["children"]?.AsJEnumerable();
            if (children != null)
            {
                component.Children = children.Select(ParseNode).ToList();
            }

            return component;
        }

        private StyleProperties ExtractStyles(JToken node)
        {
            var styles = new StyleProperties();
            
            // Extract fills (background colors)
            var fills = node["fills"]?.AsJEnumerable()?.FirstOrDefault();
            if (fills?["type"]?.ToString() == "SOLID")
            {
                var color = fills["color"];
                if (color != null)
                {
                    styles.BackgroundColor = ConvertFigmaColorToCss(color);
                }
            }

            // Extract text styles
            var style = node["style"];
            if (style != null)
            {
                styles.FontFamily = style["fontFamily"]?.ToString();
                styles.FontSize = style["fontSize"]?.ToString() + "px";
                styles.FontWeight = style["fontWeight"]?.ToString();
                
                var textColor = style["fills"]?.AsJEnumerable()?.FirstOrDefault()?["color"];
                if (textColor != null)
                {
                    styles.TextColor = ConvertFigmaColorToCss(textColor);
                }
            }

            // Extract layout properties
            var bounds = node["absoluteBoundingBox"];
            if (bounds != null)
            {
                styles.Width = bounds["width"]?.ToString() + "px";
                styles.Height = bounds["height"]?.ToString() + "px";
            }

            // Extract layout constraints and spacing
            ExtractLayoutProperties(node, styles);

            return styles;
        }

        private void ExtractLayoutProperties(JToken node, StyleProperties styles)
        {
            var layoutMode = node["layoutMode"]?.ToString();
            
            if (layoutMode == "HORIZONTAL")
            {
                styles.Display = "flex";
                styles.FlexDirection = "row";
            }
            else if (layoutMode == "VERTICAL")
            {
                styles.Display = "flex";
                styles.FlexDirection = "column";
            }

            var paddingLeft = node["paddingLeft"]?.ToObject<double>() ?? 0;
            var paddingRight = node["paddingRight"]?.ToObject<double>() ?? 0;
            var paddingTop = node["paddingTop"]?.ToObject<double>() ?? 0;
            var paddingBottom = node["paddingBottom"]?.ToObject<double>() ?? 0;

            if (paddingLeft > 0 || paddingRight > 0 || paddingTop > 0 || paddingBottom > 0)
            {
                styles.Padding = $"{paddingTop}px {paddingRight}px {paddingBottom}px {paddingLeft}px";
            }

            var cornerRadius = node["cornerRadius"]?.ToObject<double>();
            if (cornerRadius > 0)
            {
                styles.BorderRadius = $"{cornerRadius}px";
            }
        }

        private Dictionary<string, object> ExtractProperties(JToken node)
        {
            var properties = new Dictionary<string, object>();
            
            // Extract component properties and variants
            var componentPropertyDefinitions = node["componentPropertyDefinitions"];
            if (componentPropertyDefinitions != null)
            {
                foreach (var prop in componentPropertyDefinitions.Children<JProperty>())
                {
                    properties[prop.Name] = prop.Value["defaultValue"]?.ToString() ?? "";
                }
            }

            return properties;
        }

        private string ConvertFigmaColorToCss(JToken color)
        {
            var r = (int)Math.Round((color["r"]?.ToObject<double>() ?? 0) * 255);
            var g = (int)Math.Round((color["g"]?.ToObject<double>() ?? 0) * 255);
            var b = (int)Math.Round((color["b"]?.ToObject<double>() ?? 0) * 255);
            var a = color["a"]?.ToObject<double>() ?? 1;

            return a < 1 ? $"rgba({r}, {g}, {b}, {a})" : $"rgb({r}, {g}, {b})";
        }

        private string SanitizeComponentName(string name)
        {
            // Convert to PascalCase and remove invalid characters
            var words = name.Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join("", words.Select(w => char.ToUpper(w[0]) + w.Substring(1).ToLower()));
        }

        private List<RazorComponent> GenerateRazorFromTree(ComponentTree tree)
        {
            var components = new List<RazorComponent>();
            
            // Generate main component
            var mainComponent = GenerateRazorComponent(tree);
            components.Add(mainComponent);

            // Generate child components recursively
            foreach (var child in tree.Children)
            {
                if (ShouldGenerateAsComponent(child))
                {
                    components.AddRange(GenerateRazorFromTree(child));
                }
            }

            return components;
        }

        private RazorComponent GenerateRazorComponent(ComponentTree tree)
        {
            var razorTemplate = @"
<div class=""{{ css_class }}"">
    {{~ if has_text ~}}
        {{ text_content }}
    {{~ end ~}}
    {{~ for child in children ~}}
        {{~ if child.is_component ~}}
            <{{ child.name }} />
        {{~ else ~}}
            {{ child.html }}
        {{~ end ~}}
    {{~ end ~}}
</div>

<style>
.{{ css_class }} {
    {{~ for style in styles ~}}
    {{ style.property }}: {{ style.value }};
    {{~ end ~}}
}
</style>
";

            var codeBehindTemplate = @"
using Microsoft.AspNetCore.Components;

namespace Components
{
    public partial class {{ component_name }} : ComponentBase
    {
        {{~ for param in parameters ~}}
        [Parameter] public {{ param.type }} {{ param.name }} { get; set; }{{ param.default_value }}
        {{~ end ~}}

        protected override void OnInitialized()
        {
            // Component initialization
        }
    }
}
";

            var cssClass = $"{tree.Name.ToLower()}-component";
            var styles = GenerateCssStyles(tree.Styles);
            var children = GenerateChildElements(tree.Children);
            
            var templateData = new
            {
                css_class = cssClass,
                has_text = tree.Type == "TEXT",
                text_content = tree.Properties.GetValueOrDefault("characters", ""),
                children = children,
                styles = styles
            };

            var codeData = new
            {
                component_name = tree.Name,
                parameters = GenerateParameters(tree.Properties)
            };

            return new RazorComponent
            {
                Name = tree.Name,
                Template = Template.Parse(razorTemplate).Render(templateData),
                CodeBehind = Template.Parse(codeBehindTemplate).Render(codeData),
                Dependencies = ExtractDependencies(tree),
                Parameters = tree.Properties.ToDictionary(
                    kvp => kvp.Key, 
                    kvp => kvp.Value.ToString() ?? ""
                )
            };
        }

        private List<object> GenerateCssStyles(StyleProperties styles)
        {
            var styleList = new List<object>();
            
            var styleMap = new Dictionary<string, string?>
            {
                ["background-color"] = styles.BackgroundColor,
                ["color"] = styles.TextColor,
                ["font-family"] = styles.FontFamily,
                ["font-size"] = styles.FontSize,
                ["font-weight"] = styles.FontWeight,
                ["width"] = styles.Width,
                ["height"] = styles.Height,
                ["padding"] = styles.Padding,
                ["margin"] = styles.Margin,
                ["border-radius"] = styles.BorderRadius,
                ["border"] = styles.Border,
                ["display"] = styles.Display,
                ["flex-direction"] = styles.FlexDirection,
                ["justify-content"] = styles.JustifyContent,
                ["align-items"] = styles.AlignItems
            };

            foreach (var kvp in styleMap.Where(s => !string.IsNullOrEmpty(s.Value)))
            {
                styleList.Add(new { property = kvp.Key, value = kvp.Value });
            }

            return styleList;
        }

        private List<object> GenerateChildElements(List<ComponentTree> children)
        {
            return children.Select(child => new
            {
                name = child.Name,
                is_component = ShouldGenerateAsComponent(child),
                html = GenerateHtmlElement(child)
            }).Cast<object>().ToList();
        }

        private string GenerateHtmlElement(ComponentTree tree)
        {
            if (tree.Type == "TEXT")
            {
                return $"<span>{tree.Properties.GetValueOrDefault("characters", "")}</span>";
            }

            var tagName = tree.Type switch
            {
                "FRAME" => "div",
                "RECTANGLE" => "div",
                "ELLIPSE" => "div",
                _ => "div"
            };

            return $"<{tagName} class=\"{tree.Name.ToLower()}\"></{tagName}>";
        }

        private List<object> GenerateParameters(Dictionary<string, object> properties)
        {
            return properties.Select(prop => new
            {
                type = InferParameterType(prop.Value),
                name = prop.Key,
                default_value = $" = {FormatDefaultValue(prop.Value)};"
            }).Cast<object>().ToList();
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
                _ => value.ToString() ?? ""
            };
        }

        private bool ShouldGenerateAsComponent(ComponentTree tree)
        {
            // Generate as component if it has children or specific properties
            return tree.Children.Count > 0 || 
                   tree.Properties.Count > 0 || 
                   tree.Type == "COMPONENT" ||
                   tree.Type == "INSTANCE";
        }

        private List<string> ExtractDependencies(ComponentTree tree)
        {
            var dependencies = new List<string>();
            
            // Add dependencies based on component type and features
            if (tree.Children.Any(c => c.Type == "TEXT"))
            {
                dependencies.Add("Microsoft.AspNetCore.Components");
            }

            return dependencies;
        }
    }
}