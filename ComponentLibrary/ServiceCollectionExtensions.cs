using Microsoft.Extensions.DependencyInjection;

namespace ComponentLibrary
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddComponentLibrary(this IServiceCollection services)
        {
            return services;
        }
    }
}