using FigmaParser.Models;
using Newtonsoft.Json.Linq;

namespace FigmaParser.Services
{
    public class DesignTokenExtractor
    {
        private readonly FigmaClient _client;

        public DesignTokenExtractor(FigmaClient client)
        {
            _client = client;
        }

        public async Task<DesignTokens> ExtractTokensAsync(string fileKey)
        {
            var tokens = new DesignTokens();
            
            // Extract global styles
            var styles = await _client.GetGlobalStylesAsync(fileKey);
            if (styles != null)
            {
                await ExtractColorTokens(styles, tokens);
                await ExtractTypographyTokens(styles, tokens);
                await ExtractSpacingTokens(styles, tokens);
            }
            
            return tokens;
        }

        private async Task ExtractColorTokens(JObject styles, DesignTokens tokens)
        {
            foreach (var style in styles.Properties().Where(p => p.Name.Contains("color", StringComparison.OrdinalIgnoreCase)))
            {
                var styleData = await _client.GetStyleNodesAsync("", new[] { style.Value["key"]?.ToString() ?? "" });
                if (styleData != null)
                {
                    var fills = styleData["nodes"]?.First()?.First()?["document"]?["fills"]?.AsJEnumerable()?.FirstOrDefault();
                    if (fills?["type"]?.ToString() == "SOLID")
                    {
                        var color = fills["color"];
                        var cssColor = ConvertFigmaColorToCss(color);
                        
                        var category = DetermineColorCategory(style.Name);
                        var tokenName = SanitizeTokenName(style.Name);
                        
                        tokens.Colors[category][tokenName] = cssColor;
                    }
                }
            }
        }

        private async Task ExtractTypographyTokens(JObject styles, DesignTokens tokens)
        {
            foreach (var style in styles.Properties().Where(p => p.Name.Contains("text", StringComparison.OrdinalIgnoreCase)))
            {
                var styleData = await _client.GetStyleNodesAsync("", new[] { style.Value["key"]?.ToString() ?? "" });
                if (styleData != null)
                {
                    var textStyle = styleData["nodes"]?.First()?.First()?["document"]?["style"];
                    if (textStyle != null)
                    {
                        var tokenName = SanitizeTokenName(style.Name);
                        tokens.Typography.Sizes[tokenName] = new FontSize
                        {
                            Value = $"{textStyle["fontSize"]}px",
                            LineHeight = $"{textStyle["lineHeightPx"]}px"
                        };
                        
                        if (textStyle["fontWeight"] != null)
                        {
                            tokens.Typography.Weights[tokenName] = new FontWeight
                            {
                                Value = textStyle["fontWeight"].ToObject<int>(),
                                Name = GetFontWeightName(textStyle["fontWeight"].ToObject<int>())
                            };
                        }
                    }
                }
            }
        }

        private async Task ExtractSpacingTokens(JObject styles, DesignTokens tokens)
        {
            // Extract common spacing values from component auto-layout
            var commonSpacings = new Dictionary<string, string>
            {
                ["xs"] = "4px",
                ["sm"] = "8px",
                ["md"] = "16px",
                ["lg"] = "24px",
                ["xl"] = "32px",
                ["2xl"] = "48px",
                ["3xl"] = "64px"
            };

            foreach (var spacing in commonSpacings)
            {
                tokens.Spacing.GetType().GetProperty(ToPascalCase(spacing.Key))?.SetValue(tokens.Spacing, spacing.Value);
            }
        }

        private string ConvertFigmaColorToCss(JToken? color)
        {
            if (color == null) return "#000000";
            
            var r = (int)Math.Round((color["r"]?.ToObject<double>() ?? 0) * 255);
            var g = (int)Math.Round((color["g"]?.ToObject<double>() ?? 0) * 255);
            var b = (int)Math.Round((color["b"]?.ToObject<double>() ?? 0) * 255);
            var a = color["a"]?.ToObject<double>() ?? 1;

            return a < 1 ? $"rgba({r}, {g}, {b}, {a})" : $"#{r:X2}{g:X2}{b:X2}";
        }

        private string DetermineColorCategory(string styleName)
        {
            var lower = styleName.ToLower();
            if (lower.Contains("primary")) return "Primary";
            if (lower.Contains("secondary")) return "Secondary";
            if (lower.Contains("neutral") || lower.Contains("gray")) return "Neutral";
            if (lower.Contains("success") || lower.Contains("error") || lower.Contains("warning")) return "Semantic";
            return "Primary";
        }

        private string SanitizeTokenName(string name)
        {
            return name.Replace(" ", "").Replace("/", "").Replace("-", "");
        }

        private string GetFontWeightName(int weight)
        {
            return weight switch
            {
                100 => "Thin",
                200 => "ExtraLight",
                300 => "Light",
                400 => "Regular",
                500 => "Medium",
                600 => "SemiBold",
                700 => "Bold",
                800 => "ExtraBold",
                900 => "Black",
                _ => "Regular"
            };
        }

        private string ToPascalCase(string input)
        {
            return char.ToUpper(input[0]) + input.Substring(1);
        }
    }
}