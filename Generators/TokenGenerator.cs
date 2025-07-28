using FigmaParser.Models;
using Newtonsoft.Json;
using System.Text;

namespace FigmaParser.Generators
{
    public class TokenGenerator
    {
        public async Task GenerateTokenFilesAsync(DesignTokens tokens, string outputPath)
        {
            Directory.CreateDirectory(outputPath);
            
            // Generate JSON tokens
            await GenerateJsonTokensAsync(tokens, outputPath);
            
            // Generate CSS custom properties
            await GenerateCssTokensAsync(tokens, outputPath);
            
            // Generate C# token service
            await GenerateTokenServiceAsync(tokens, outputPath);
            
            // Generate theme configuration
            await GenerateThemeConfigAsync(tokens, outputPath);
        }

        private async Task GenerateJsonTokensAsync(DesignTokens tokens, string outputPath)
        {
            var json = JsonConvert.SerializeObject(tokens, Formatting.Indented);
            await File.WriteAllTextAsync(Path.Combine(outputPath, "design-tokens.json"), json);
        }

        private async Task GenerateCssTokensAsync(DesignTokens tokens, string outputPath)
        {
            var css = new StringBuilder();
            css.AppendLine(":root {");
            
            // Color tokens
            foreach (var category in tokens.Colors)
            {
                foreach (var color in category.Value)
                {
                    css.AppendLine($"  --color-{category.Key.ToLower()}-{color.Key.ToLower()}: {color.Value};");
                }
            }
            
            // Typography tokens
            foreach (var size in tokens.Typography.Sizes)
            {
                css.AppendLine($"  --font-size-{size.Key.ToLower()}: {size.Value.Value};");
                css.AppendLine($"  --line-height-{size.Key.ToLower()}: {size.Value.LineHeight};");
            }
            
            // Spacing tokens
            var spacingProps = typeof(SpacingTokens).GetProperties();
            foreach (var prop in spacingProps)
            {
                var value = prop.GetValue(tokens.Spacing)?.ToString();
                css.AppendLine($"  --spacing-{prop.Name.ToLower()}: {value};");
            }
            
            css.AppendLine("}");
            
            await File.WriteAllTextAsync(Path.Combine(outputPath, "tokens.css"), css.ToString());
        }

        private async Task GenerateTokenServiceAsync(DesignTokens tokens, string outputPath)
        {
            var serviceCode = @"
using Microsoft.Extensions.DependencyInjection;
using FigmaParser.Models;

namespace ComponentLibrary.DesignTokens
{
    public class DesignTokenService
    {
        private readonly FigmaParser.Models.DesignTokens _tokens;

        public DesignTokenService()
        {
            _tokens = LoadTokens();
        }

        public string GetColor(string category, string name)
        {
            return _tokens.Colors.TryGetValue(category, out var colors) && 
                   colors.TryGetValue(name, out var color) ? color : ""#000000"";
        }

        public string GetSpacing(string size)
        {
            return size.ToLower() switch
            {
                ""xs"" => _tokens.Spacing.ExtraSmall,
                ""sm"" => _tokens.Spacing.Small,
                ""md"" => _tokens.Spacing.Medium,
                ""lg"" => _tokens.Spacing.Large,
                ""xl"" => _tokens.Spacing.ExtraLarge,
                _ => _tokens.Spacing.Medium
            };
        }

        private FigmaParser.Models.DesignTokens LoadTokens()
        {
            // Load from embedded resource or configuration
            return new FigmaParser.Models.DesignTokens(); // Implement token loading
        }
    }

    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddDesignTokens(this IServiceCollection services)
        {
            return services.AddSingleton<DesignTokenService>();
        }
    }
}";

            await File.WriteAllTextAsync(Path.Combine(outputPath, "DesignTokenService.cs"), serviceCode);
        }

        private async Task GenerateThemeConfigAsync(DesignTokens tokens, string outputPath)
        {
            var themeConfig = @"
{
  ""themes"": {
    ""light"": {
      ""extends"": ""base"",
      ""colors"": {
        ""background"": ""var(--color-neutral-white)"",
        ""surface"": ""var(--color-neutral-gray-50)"",
        ""text"": ""var(--color-neutral-gray-900)""
      }
    },
    ""dark"": {
      ""extends"": ""base"",
      ""colors"": {
        ""background"": ""var(--color-neutral-gray-900)"",
        ""surface"": ""var(--color-neutral-gray-800)"",
        ""text"": ""var(--color-neutral-white)""
      }
    }
  }
}";

            await File.WriteAllTextAsync(Path.Combine(outputPath, "theme-config.json"), themeConfig);
        }
    }
}