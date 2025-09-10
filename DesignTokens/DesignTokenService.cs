
using Microsoft.Extensions.DependencyInjection;

namespace DesignTokens
{
    public class DesignTokenService
    {
        private readonly DesignTokens _tokens;

        public DesignTokenService()
        {
            _tokens = LoadTokens();
        }

        public string GetColor(string category, string name)
        {
            return _tokens.Colors.TryGetValue(category, out var colors) && 
                   colors.TryGetValue(name, out var color) ? color : "#000000";
        }

        public string GetSpacing(string size)
        {
            return size.ToLower() switch
            {
                "xs" => _tokens.Spacing.ExtraSmall,
                "sm" => _tokens.Spacing.Small,
                "md" => _tokens.Spacing.Medium,
                "lg" => _tokens.Spacing.Large,
                "xl" => _tokens.Spacing.ExtraLarge,
                _ => _tokens.Spacing.Medium
            };
        }

        private DesignTokens LoadTokens()
        {
            // Load from embedded resource or configuration
            return new DesignTokens(); // Implement token loading
        }
    }

    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddDesignTokens(this IServiceCollection services)
        {
            return services.AddSingleton<DesignTokenService>();
        }
    }
}