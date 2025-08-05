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

namespace ComponentLibrary.DesignTokens
{
    public class DesignTokenService
    {
        public string GetColor(string category, string name)
        {
            // Simple color mapping - can be expanded based on your design tokens
            return (category.ToLower(), name.ToLower()) switch
            {
                (""primary"", ""main"") => ""#1976d2"",
                (""primary"", ""light"") => ""#42a5f5"",
                (""primary"", ""dark"") => ""#1565c0"",
                (""secondary"", ""main"") => ""#dc004e"",
                (""neutral"", ""white"") => ""#ffffff"",
                (""neutral"", ""black"") => ""#000000"",
                (""neutral"", ""gray"") => ""#9e9e9e"",
                _ => ""#000000""
            };
        }

        public string GetSpacing(string size)
        {
            return size.ToLower() switch
            {
                ""xs"" => ""4px"",
                ""sm"" => ""8px"",
                ""md"" => ""16px"",
                ""lg"" => ""24px"",
                ""xl"" => ""32px"",
                _ => ""16px""
            };
        }

        public string GetFontSize(string size)
        {
            return size.ToLower() switch
            {
                ""xs"" => ""12px"",
                ""sm"" => ""14px"",
                ""md"" => ""16px"",
                ""lg"" => ""18px"",
                ""xl"" => ""24px"",
                ""xxl"" => ""32px"",
                _ => ""16px""
            };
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