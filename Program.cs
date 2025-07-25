using Scriban;
using System.Text;
using FigmaParser.Models;
using FigmaParser;

var argsDict = args
    .Select(arg => arg.Split('='))
    .Where(p => p.Length == 2)
    .ToDictionary(p => p[0].TrimStart('-'), p => p[1]);

string? fileKey = argsDict.GetValueOrDefault("file");
string? frameName = argsDict.GetValueOrDefault("frame");
string outputDir = argsDict.GetValueOrDefault("output", "GeneratedComponents");

// Enable page mode if --page flag is present or output contains "Page"
bool pageMode = argsDict.ContainsKey("page") || outputDir.ToLower().Contains("page");

if (string.IsNullOrWhiteSpace(fileKey))
{
    Console.WriteLine("❌ Please specify --file=YourFigmaFileKey");
    Console.WriteLine("💡 Get file key from Figma URL: https://www.figma.com/file/FILE_KEY/..."); 
    return;
}

if (string.IsNullOrWhiteSpace(frameName))
{
    Console.WriteLine("❌ Please specify --frame=YourFrameName");
    return;
}

Console.WriteLine("🎨 Initializing Figma Parser...");

// Initialize design tokens
var designTokens = new DesignTokens();

// Create Figma client and parser (token is now hardcoded)
var figmaClient = new FigmaClient();
var figmaParser = new FigmaParser.FigmaParser(figmaClient, designTokens);

try
{
    Console.WriteLine($"📡 Fetching frame '{frameName}' from Figma...");
    
    // Ensure output directory is created in the project directory
    var projectDirectory = Directory.GetCurrentDirectory();
    var fullOutputPath = Path.Combine(projectDirectory, outputDir);
    Directory.CreateDirectory(fullOutputPath);

    if (pageMode)
    {
        Console.WriteLine("📄 Generating complete page...");
        var page = await figmaParser.GeneratePageAsync(fileKey, frameName);
        
        var razorFilePath = Path.Combine(fullOutputPath, $"{page.Name}.razor");
        var codeFilePath = Path.Combine(fullOutputPath, $"{page.Name}.razor.cs");
        
        await File.WriteAllTextAsync(razorFilePath, page.Template);
        await File.WriteAllTextAsync(codeFilePath, page.CodeBehind);
        
        Console.WriteLine($"✅ Generated complete page: {page.Name}");
        Console.WriteLine($"   📄 {razorFilePath}");
        Console.WriteLine($"   📄 {codeFilePath}");
        Console.WriteLine($"🎉 Page generation completed successfully!");
    }
    else
    {
        Console.WriteLine("🔧 Generating individual components...");
        
        // Parse Figma frame to component tree
        var componentTree = await figmaParser.ParseFrameToComponentTreeAsync(fileKey, frameName);
        Console.WriteLine($"✅ Parsed component tree with {componentTree.Children.Count} children");

        // Generate Razor components
        var razorComponents = await figmaParser.GenerateRazorComponentsAsync(fileKey, frameName);
        Console.WriteLine($"📁 Creating output directory: {fullOutputPath}");

        // Write generated components to files
        foreach (var component in razorComponents)
        {
            var componentDir = Path.Combine(fullOutputPath, component.Name);

            // Ensure the directory for the .razor and .razor.cs files exists (handles nested names)
            Directory.CreateDirectory(componentDir);

            var razorFilePath = Path.Combine(componentDir, $"{component.Name}.razor");
            var codeFilePath = Path.Combine(componentDir, $"{component.Name}.razor.cs");

            // Ensure parent directories exist for both files (in case component.Name contains slashes)
            Directory.CreateDirectory(Path.GetDirectoryName(razorFilePath)!);
            Directory.CreateDirectory(Path.GetDirectoryName(codeFilePath)!);

            await File.WriteAllTextAsync(razorFilePath, component.Template);
            await File.WriteAllTextAsync(codeFilePath, component.CodeBehind);

            Console.WriteLine($"✅ Generated component: {component.Name}");
            Console.WriteLine($"   📄 {razorFilePath}");
            Console.WriteLine($"   📄 {codeFilePath}");
        }

        Console.WriteLine($"🎉 Successfully generated {razorComponents.Count} Razor components in '{fullOutputPath}'");
        Console.WriteLine($"📁 Output folder created at: {fullOutputPath}");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Error: {ex.Message}");
    if (ex.InnerException != null)
    {
        Console.WriteLine($"❌ Inner Error: {ex.InnerException.Message}");
    }
}