using FigmaParser.Models;
using FigmaParser.Services;
using System.Text;

namespace FigmaParser.Generators
{
    public class ComponentLibraryGenerator
    {
        private readonly FigmaClient _client;

        public ComponentLibraryGenerator(FigmaClient client)
        {
            _client = client;
        }

        public async Task GenerateLibraryAsync(string fileKey, string outputPath, bool useAtomicStructure)
        {
            Console.WriteLine("🔍 Analyzing Figma file...");
            
            await ExtractDesignTokens(fileKey, outputPath);
            var components = await DiscoverComponents(fileKey);
            Console.WriteLine($"📋 Found {components.Count} components");
            
            await GenerateComponents(components, outputPath);
            await CreateLibraryFiles(outputPath, components);
            
            Console.WriteLine($"✅ Library generated in: {outputPath}");
        }

        private async Task ExtractDesignTokens(string fileKey, string outputPath)
        {
            var tokenExtractor = new DesignTokenExtractor(_client);
            var tokens = await tokenExtractor.ExtractTokensAsync(fileKey);
            
            var tokenGenerator = new TokenGenerator();
            var tokenPath = Path.Combine(outputPath, "DesignTokens");
            await tokenGenerator.GenerateTokenFilesAsync(tokens, tokenPath);
        }

        private async Task<List<ComponentTree>> DiscoverComponents(string fileKey)
        {
            var discovery = new ComponentDiscoveryService(_client);
            return await discovery.DiscoverComponentsAsync(fileKey);
        }

        private async Task GenerateComponents(List<ComponentTree> components, string outputPath)
        {
            var componentGenerator = new ComponentGenerator();
            var previewGenerator = new PreviewPageGenerator();
            var generatedNames = new HashSet<string>(); // Track generated names
            
            foreach (var component in components)
            {
                // Skip duplicates
                if (generatedNames.Contains(component.Name))
                {
                    Console.WriteLine($"⚠️  Skipping duplicate component: {component.Name}");
                    continue;
                }
                
                Console.WriteLine($"🔧 Generating: {component.Name}");
                
                // Generate proper namespace based on component type and name
                var typeFolder = component.ComponentType.ToString().ToLower() + "s";
                var componentFolder = Path.Combine(outputPath, "Components", typeFolder, component.Name); // Use exact casing!
                Directory.CreateDirectory(componentFolder);

                var properNamespace = $"ComponentLibrary.Components.{typeFolder}.{component.Name}";

                var razorComponent = await componentGenerator.GenerateComponentAsync(
                    component, component.ComponentType, properNamespace);

                await componentGenerator.WriteComponentAsync(
                    razorComponent, outputPath, component.ComponentType);
                
                var route = $"/preview/{component.Name.ToLower()}";
                await previewGenerator.GeneratePreviewAsync(
                    component.Name, route, outputPath);
                    
                generatedNames.Add(component.Name); // Track generated component
            }
        }

        private async Task CreateLibraryFiles(string outputPath, List<ComponentTree> components)
        {
            await CreateProjectFile(outputPath);
            await CreateServiceExtensions(outputPath);
            await CreateDocumentation(outputPath, components);
            await CreateGlobalStyles(outputPath);
        }

        private async Task CreateProjectFile(string outputPath)
        {
            var content = BuildProjectFileContent();
            var filePath = Path.Combine(outputPath, "ComponentLibrary.csproj");
            await File.WriteAllTextAsync(filePath, content);
        }

        private async Task CreateServiceExtensions(string outputPath)
        {
            var content = BuildServiceExtensionsContent();
            var filePath = Path.Combine(outputPath, "ServiceCollectionExtensions.cs");
            await File.WriteAllTextAsync(filePath, content);
        }

        private async Task CreateDocumentation(string outputPath, List<ComponentTree> components)
        {
            var docPath = Path.Combine(outputPath, "Documentation");
            Directory.CreateDirectory(docPath);
            
            var readmeContent = BuildReadmeContent(components);
            var readmePath = Path.Combine(docPath, "README.md");
            await File.WriteAllTextAsync(readmePath, readmeContent);
        }

        private async Task CreateGlobalStyles(string outputPath)
        {
            var wwwPath = Path.Combine(outputPath, "wwwroot");
            Directory.CreateDirectory(wwwPath);
            
            var cssContent = BuildGlobalCssContent();
            var cssPath = Path.Combine(wwwPath, "global.css");
            await File.WriteAllTextAsync(cssPath, cssContent);
        }

        private string BuildProjectFileContent()
        {
            return """
<Project Sdk="Microsoft.NET.Sdk.Razor">
  <PropertyGroup>
    <!-- Match the consuming MAUI app targets exactly -->
    <TargetFrameworks>net9.0-android;net9.0-windows10.0.19041.0</TargetFrameworks>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseMaui>true</UseMaui>
    <SingleProject>true</SingleProject>
    <!-- Prevent static web asset conflicts when consumed by MAUI -->
    <StaticWebAssetBasePath>_content/ComponentLibrary</StaticWebAssetBasePath>
    <DisableStaticWebAssetProjectReferences>true</DisableStaticWebAssetProjectReferences>
  </PropertyGroup>
  
  <ItemGroup>
    <PackageReference Include="Microsoft.Maui.Controls" Version="$(MauiVersion)" />
    <PackageReference Include="Microsoft.AspNetCore.Components.WebView.Maui" Version="$(MauiVersion)" />
  </ItemGroup>
  
  <!-- Platform-specific supported OS versions -->
  <PropertyGroup>
    <SupportedOSPlatformVersion Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'ios'">15.0</SupportedOSPlatformVersion>
    <SupportedOSPlatformVersion Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'maccatalyst'">15.0</SupportedOSPlatformVersion>
    <SupportedOSPlatformVersion Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android'">24.0</SupportedOSPlatformVersion>
    <SupportedOSPlatformVersion Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'windows'">10.0.17763.0</SupportedOSPlatformVersion>
    <TargetPlatformMinVersion Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'windows'">10.0.17763.0</TargetPlatformMinVersion>
  </PropertyGroup>
</Project>
""";
        }

        private string BuildServiceExtensionsContent()
        {
            return """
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
""";
        }

        private string BuildReadmeContent(List<ComponentTree> components)
        {
            var atoms = components.Count(c => c.ComponentType == ComponentType.Atom);
            var molecules = components.Count(c => c.ComponentType == ComponentType.Molecule);
            var organisms = components.Count(c => c.ComponentType == ComponentType.Organism);

            return $"""
# Component Library

Auto-generated Blazor component library from Figma designs.

## Components Summary
- Atoms: {atoms}
- Molecules: {molecules}
- Organisms: {organisms}
- Total: {components.Count}

## Usageservices.AddComponentLibrary();## Components
{BuildComponentList(components)}
""";
        }

        private string BuildComponentList(List<ComponentTree> components)
        {
            var lines = components
                .GroupBy(c => c.ComponentType)
                .SelectMany(group => new[] { $"### {group.Key}s" }
                    .Concat(group.Select(c => $"- {c.Name}")));
            
            return string.Join("\n", lines);
        }

        private string BuildGlobalCssContent()
        {
            return """
.component-library {
    font-family: system-ui, sans-serif;
    line-height: 1.5;
}

.atom { display: inline-block; }
.molecule { display: block; }
.organism { display: block; margin-bottom: 24px; }

.stack {
    display: flex;
    flex-direction: column;
    gap: 16px;
}

.cluster {
    display: flex;
    flex-wrap: wrap;
    gap: 8px;
}
""";
        }
    }
}
