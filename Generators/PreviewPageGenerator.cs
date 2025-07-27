using FigmaParser.Models;

namespace FigmaParser.Generators
{
    public class PreviewPageGenerator
    {
        public async Task GeneratePreviewAsync(string componentName, string route, string outputPath)
        {
            var previewPath = Path.Combine(outputPath, "PreviewPages");
            Directory.CreateDirectory(previewPath);
            
            var previewContent = GeneratePreviewRazor(componentName, route);
            var previewCodeBehind = GeneratePreviewCodeBehind(componentName);
            
            await File.WriteAllTextAsync(
                Path.Combine(previewPath, $"{componentName}Preview.razor"), 
                previewContent);
                
            await File.WriteAllTextAsync(
                Path.Combine(previewPath, $"{componentName}Preview.razor.cs"), 
                previewCodeBehind);
        }

        private string GeneratePreviewRazor(string componentName, string route)
        {
            return $@"
@page ""{route}""
@using Components

<PageTitle>{componentName} Preview</PageTitle>

<div class=""preview-container"">
    <header class=""preview-header"">
        <h1>{componentName} Component</h1>
        <p>Interactive preview and documentation</p>
    </header>

    <section class=""preview-showcase"">
        <h2>Default State</h2>
        <div class=""component-preview"">
            <{componentName} />
        </div>
        
        <h2>With Sample Data</h2>
        <div class=""component-preview"">
            <{componentName} Text=""Sample Text Content"" />
        </div>
        
        <h2>Variations</h2>
        <div class=""component-grid"">
            <{componentName} class=""variant-primary"" Text=""Primary Variant"" />
            <{componentName} class=""variant-secondary"" Text=""Secondary Variant"" />
            <{componentName} class=""variant-large"" Text=""Large Size"" />
        </div>
    </section>
    
    <section class=""preview-code"">
        <h2>Usage Examples</h2>
        <pre><code>
&lt;{componentName} Text=""Your content here"" /&gt;
&lt;{componentName} class=""custom-class""&gt;
    &lt;ChildContent&gt;Custom content&lt;/ChildContent&gt;
&lt;/{componentName}&gt;
        </code></pre>
    </section>
</div>

<style>
    .preview-container {{
        max-width: 1200px;
        margin: 0 auto;
        padding: 2rem;
    }}
    
    .preview-header {{
        margin-bottom: 3rem;
        text-align: center;
    }}
    
    .component-preview {{
        border: 1px solid #e0e0e0;
        border-radius: 8px;
        padding: 2rem;
        margin: 1rem 0;
        background: #fff;
    }}
    
    .component-grid {{
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
        gap: 1rem;
        margin: 1rem 0;
    }}
    
    .preview-code pre {{
        background: #f5f5f5;
        padding: 1rem;
        border-radius: 4px;
        overflow-x: auto;
    }}
</style>";
        }

        private string GeneratePreviewCodeBehind(string componentName)
        {
            return $@"
using Microsoft.AspNetCore.Components;

namespace PreviewPages
{{
    public partial class {componentName}Preview : ComponentBase
    {{
        protected override void OnInitialized()
        {{
            // Preview page initialization
        }}
    }}
}}";
        }
    }
}