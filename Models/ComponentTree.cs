using Newtonsoft.Json.Linq;

namespace FigmaParser.Models
{
    public class ComponentTree
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public ComponentType ComponentType { get; set; } = ComponentType.Auto; // Add this new property
        public StyleProperties Styles { get; set; } = new();
        public List<ComponentTree> Children { get; set; } = new();
        public Dictionary<string, object> Properties { get; set; } = new();
    }

    public class StyleProperties
    {
        public string? BackgroundColor { get; set; }
        public string? TextColor { get; set; }
        public string? FontFamily { get; set; }
        public string? FontSize { get; set; }
        public string? FontWeight { get; set; }
        public string? Width { get; set; }
        public string? Height { get; set; }
        public string? Padding { get; set; }
        public string? Margin { get; set; }
        public string? BorderRadius { get; set; }
        public string? Border { get; set; }
        public string? Display { get; set; }
        public string? FlexDirection { get; set; }
        public string? JustifyContent { get; set; }
        public string? AlignItems { get; set; }
    }

    public class RazorComponent
    {
        public string Name { get; set; } = "";
        public string Template { get; set; } = "";
        public string CodeBehind { get; set; } = "";
        public string CssContent { get; set; } = ""; // Add this missing property
        public ComponentType Type { get; set; } = ComponentType.Auto; // Add this missing property
        public List<string> Dependencies { get; set; } = new();
        public Dictionary<string, string> Parameters { get; set; } = new();
    }
}