using Newtonsoft.Json;
using System.Text;

namespace FigmaParser.Models
{
    public class DesignTokens
    {
        public SpacingTokens Spacing { get; set; } = new();
        public FontTokens Typography { get; set; } = new();
        public ColorTokens Colors { get; set; } = new();
        public ComponentTokens Components { get; set; } = new();
    }

    public class SpacingTokens
    {
        [JsonProperty("xs")] public string ExtraSmall { get; set; } = "4px";
        [JsonProperty("sm")] public string Small { get; set; } = "8px";
        [JsonProperty("md")] public string Medium { get; set; } = "16px";
        [JsonProperty("lg")] public string Large { get; set; } = "24px";
        [JsonProperty("xl")] public string ExtraLarge { get; set; } = "32px";
    }

    public class FontTokens
    {
        public FontFamily Primary { get; set; } = new();
        public FontFamily Secondary { get; set; } = new();
        public Dictionary<string, FontSize> Sizes { get; set; } = new();
        public Dictionary<string, FontWeight> Weights { get; set; } = new();
    }

    public class FontFamily
    {
        public string Name { get; set; } = "";
        public string Fallback { get; set; } = "";
    }

    public class FontSize
    {
        public string Value { get; set; } = "";
        public string LineHeight { get; set; } = "";
    }

    public class FontWeight
    {
        public int Value { get; set; }
        public string Name { get; set; } = "";
    }

    public class ColorTokens : Dictionary<string, Dictionary<string, string>> // Fix: make it enumerable
    {
        public ColorTokens()
        {
            this["Primary"] = new Dictionary<string, string>();
            this["Secondary"] = new Dictionary<string, string>();
            this["Neutral"] = new Dictionary<string, string>();
            this["Semantic"] = new Dictionary<string, string>();
        }
    }

    public class ComponentTokens
    {
        public Dictionary<string, ComponentDefinition> Definitions { get; set; } = new();
    }

    public class ComponentDefinition
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public Dictionary<string, object> Properties { get; set; } = new();
        public List<ComponentDefinition> Children { get; set; } = new();
    }
}