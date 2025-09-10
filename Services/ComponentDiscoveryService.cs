using FigmaParser.Models;
using Newtonsoft.Json.Linq;

namespace FigmaParser.Services
{
    public class ComponentDiscoveryService
    {
        private readonly FigmaClient _client;

        public ComponentDiscoveryService(FigmaClient client)
        {
            _client = client;
        }

        public async Task<List<ComponentTree>> DiscoverComponentsAsync(string fileKey)
        {
            var components = new List<ComponentTree>();
            
            // Get file structure
            var fileUrl = $"https://api.figma.com/v1/files/{fileKey}";
            var response = await _client.GetFrameAsync(fileKey, ""); // Get full file
            
            if (response != null)
            {
                var document = response["document"];
                await DiscoverComponentsRecursively(document, components, fileKey);
            }
            
            return components;
        }

        private async Task DiscoverComponentsRecursively(JToken? node, List<ComponentTree> components, string fileKey)
        {
            if (node == null) return;

            if (IsReusableComponent(node))
            {
                var componentTree = ParseComponentNode(node);
                if (componentTree != null)
                {
                    componentTree.ComponentType = ClassifyComponentType(componentTree); // Fix: use ComponentType property
                    components.Add(componentTree);
                }
            }

            var children = node["children"]?.AsJEnumerable();
            if (children != null)
            {
                foreach (var child in children)
                {
                    await DiscoverComponentsRecursively(child, components, fileKey);
                }
            }
        }

        private bool IsReusableComponent(JToken node)
        {
            var type = node["type"]?.ToString();
            var name = node["name"]?.ToString() ?? "";
            
            // Component masters and instances
            if (type == "COMPONENT" || type == "INSTANCE") return true;
            
            // Frames that look like components (contain common component keywords)
            if (type == "FRAME" && ContainsComponentKeywords(name)) return true;
            
            // Groups with component-like structure
            if (type == "GROUP" && HasComponentStructure(node)) return true;
            
            return false;
        }

        private bool ContainsComponentKeywords(string name)
        {
            var keywords = new[] { "button", "card", "input", "modal", "navbar", "header", "footer", "sidebar", "menu", "list", "item", "form", "field" };
            var lowerName = name.ToLower();
            return keywords.Any(keyword => lowerName.Contains(keyword));
        }

        private bool HasComponentStructure(JToken node)
        {
            var children = node["children"]?.AsJEnumerable()?.ToList();
            if (children == null || !children.Any()) return false;
            
            // Has text and interactive elements
            var hasText = children.Any(c => c["type"]?.ToString() == "TEXT");
            var hasShapes = children.Any(c => c["type"]?.ToString() == "RECTANGLE" || c["type"]?.ToString() == "ELLIPSE");
            
            return hasText && hasShapes && children.Count() >= 2 && children.Count() <= 10;
        }

        private ComponentTree? ParseComponentNode(JToken node)
        {
            try
            {
                return new ComponentTree
                {
                    Id = node["id"]?.ToString() ?? "",
                    Name = SanitizeComponentName(node["name"]?.ToString() ?? ""),
                    Type = node["type"]?.ToString() ?? "",
                    Styles = ExtractStyleProperties(node),
                    Properties = ExtractNodeProperties(node),
                    Children = ParseChildren(node)
                };
            }
            catch
            {
                return null;
            }
        }

        private ComponentType ClassifyComponentType(ComponentTree component)
        {
            var descendantCount = CountDescendants(component);
            var name = component.Name.ToLower();
            
            // Atoms: Simple, single-purpose components
            if (descendantCount <= 3 || IsAtomKeyword(name))
                return ComponentType.Atom;
            
            // Organisms: Complex components with many parts
            if (descendantCount > 10 || IsOrganismKeyword(name))
                return ComponentType.Organism;
            
            // Molecules: Moderate complexity
            return ComponentType.Molecule;
        }

        private bool IsAtomKeyword(string name)
        {
            var atomKeywords = new[] { "button", "input", "label", "icon", "avatar", "badge", "tag", "chip" };
            return atomKeywords.Any(keyword => name.Contains(keyword));
        }

        private bool IsOrganismKeyword(string name)
        {
            var organismKeywords = new[] { "header", "footer", "navbar", "sidebar", "form", "modal", "page", "layout", "section" };
            return organismKeywords.Any(keyword => name.Contains(keyword));
        }

        private int CountDescendants(ComponentTree tree)
        {
            return tree.Children.Sum(child => 1 + CountDescendants(child));
        }

        private StyleProperties ExtractStyleProperties(JToken node)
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

            return styles;
        }

        private Dictionary<string, object> ExtractNodeProperties(JToken node)
        {
            var properties = new Dictionary<string, object>();
            
            // Extract text content from TEXT nodes
            if (node["type"]?.ToString() == "TEXT")
            {
                var characters = node["characters"]?.ToString();
                if (!string.IsNullOrEmpty(characters))
                {
                    properties["characters"] = characters;
                }
            }
            
            return properties;
        }

        // Add missing color conversion method
        private string ConvertFigmaColorToCss(JToken color)
        {
            var r = (int)Math.Round((color["r"]?.ToObject<double>() ?? 0) * 255);
            var g = (int)Math.Round((color["g"]?.ToObject<double>() ?? 0) * 255);
            var b = (int)Math.Round((color["b"]?.ToObject<double>() ?? 0) * 255);
            var a = color["a"]?.ToObject<double>() ?? 1;

            return a < 1 ? $"rgba({r}, {g}, {b}, {a})" : $"rgb({r}, {g}, {b})";
        }

        private List<ComponentTree> ParseChildren(JToken node)
        {
            var children = new List<ComponentTree>();
            var childNodes = node["children"]?.AsJEnumerable();
            
            if (childNodes != null)
            {
                foreach (var child in childNodes)
                {
                    var childComponent = ParseComponentNode(child);
                    if (childComponent != null)
                    {
                        children.Add(childComponent);
                    }
                }
            }
            
            return children;
        }

        private string SanitizeComponentName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Component";
            
            var sanitized = new string(name.Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray());
            var words = sanitized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var result = string.Join("", words.Select(w => char.ToUpper(w[0]) + w.Substring(1).ToLower()));
            
            return string.IsNullOrEmpty(result) || char.IsDigit(result[0]) ? "Component" + result : result;
        }
    }
}