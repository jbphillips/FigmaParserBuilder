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
    
    // Parse Figma frame to component tree
    var componentTree = await figmaParser.ParseFrameToComponentTreeAsync(fileKey, frameName);
    Console.WriteLine($"✅ Parsed component tree with {componentTree.Children.Count} children");

    // Generate Razor components
    Console.WriteLine("🔧 Generating Razor components...");
    var razorComponents = await figmaParser.GenerateRazorComponentsAsync(fileKey, frameName);

    // Ensure output directory is created in the project directory
    var projectDirectory = Directory.GetCurrentDirectory();
    var fullOutputPath = Path.Combine(projectDirectory, outputDir);
    
    Console.WriteLine($"📁 Creating output directory: {fullOutputPath}");
    Directory.CreateDirectory(fullOutputPath);

    // Write generated components to files
    foreach (var component in razorComponents)
    {
        var componentDir = Path.Combine(fullOutputPath, component.Name);
        Directory.CreateDirectory(componentDir);

        var razorFilePath = Path.Combine(componentDir, $"{component.Name}.razor");
        var codeFilePath = Path.Combine(componentDir, $"{component.Name}.razor.cs");

        await File.WriteAllTextAsync(razorFilePath, component.Template);
        await File.WriteAllTextAsync(codeFilePath, component.CodeBehind);

        Console.WriteLine($"✅ Generated component: {component.Name}");
        Console.WriteLine($"   📄 {razorFilePath}");
        Console.WriteLine($"   📄 {codeFilePath}");
    }

    Console.WriteLine($"🎉 Successfully generated {razorComponents.Count} Razor components in '{fullOutputPath}'");
    Console.WriteLine($"📁 Output folder created at: {fullOutputPath}");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Error: {ex.Message}");
}