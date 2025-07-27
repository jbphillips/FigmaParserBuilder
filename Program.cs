using System.CommandLine;
using FigmaParser.Models;
using FigmaParser;
using FigmaParser.Services;
using FigmaParser.Generators;

var rootCommand = new RootCommand("Figma to Blazor Component Library CLI Tool");

// Extract Tokens Command
var extractTokensCommand = new Command("extract-tokens", "Extract design tokens from Figma");
var fileOption = new Option<string>("--file", "Figma file key") { IsRequired = true };
var outputOption = new Option<string>("--output", () => "DesignTokens", "Output directory");
var tokenOption = new Option<string>("--token", "Figma access token (optional if configured)");

extractTokensCommand.AddOption(fileOption);
extractTokensCommand.AddOption(outputOption);
extractTokensCommand.AddOption(tokenOption);

extractTokensCommand.SetHandler(async (string file, string output, string token) =>
{
    Console.WriteLine("🎨 Extracting design tokens from Figma...");
    
    var client = new FigmaClient(token);
    var tokenExtractor = new DesignTokenExtractor(client);
    var tokens = await tokenExtractor.ExtractTokensAsync(file);
    
    var tokenGenerator = new TokenGenerator();
    await tokenGenerator.GenerateTokenFilesAsync(tokens, output);
    
    Console.WriteLine($"✅ Design tokens extracted to: {output}");
}, fileOption, outputOption, tokenOption);

// Scaffold Component Command
var scaffoldCommand = new Command("scaffold-component", "Generate a Razor component from Figma frame");
var frameOption = new Option<string>("--frame", "Frame name in Figma") { IsRequired = true };
var typeOption = new Option<ComponentType>("--type", () => ComponentType.Auto, "Component type (atom, molecule, organism, auto)");
var namespaceOption = new Option<string>("--namespace", () => "Components", "Component namespace");

scaffoldCommand.AddOption(fileOption);
scaffoldCommand.AddOption(frameOption);
scaffoldCommand.AddOption(typeOption);
scaffoldCommand.AddOption(outputOption);
scaffoldCommand.AddOption(namespaceOption);
scaffoldCommand.AddOption(tokenOption);

scaffoldCommand.SetHandler(async (string file, string frame, ComponentType type, string output, string ns, string token) =>
{
    Console.WriteLine($"🔧 Scaffolding {type} component from frame: {frame}");
    
    var client = new FigmaClient(token);
    var designTokens = new DesignTokens(); // Add missing variable
    var parser = new FigmaParser.FigmaParser(client, designTokens);
    var generator = new ComponentGenerator();
    
    var componentTree = await parser.ParseFrameToComponentTreeAsync(file, frame);
    var actualType = type == ComponentType.Auto ? ClassifyComponent(componentTree) : type;
    
    var component = await generator.GenerateComponentAsync(componentTree, actualType, ns);
    await generator.WriteComponentAsync(component, output, actualType);
    
    Console.WriteLine($"✅ Generated {actualType} component: {component.Name}");
}, fileOption, frameOption, typeOption, outputOption, namespaceOption, tokenOption);

// Generate Preview Command
var previewCommand = new Command("generate-preview", "Generate preview pages for components");
var componentOption = new Option<string>("--component", "Component name to preview");
var routeOption = new Option<string>("--route", "Route path for preview page");

previewCommand.AddOption(componentOption);
previewCommand.AddOption(routeOption);
previewCommand.AddOption(outputOption);

previewCommand.SetHandler(async (string component, string route, string output) =>
{
    Console.WriteLine($"📄 Generating preview page for: {component}");
    
    var previewGenerator = new PreviewPageGenerator();
    await previewGenerator.GeneratePreviewAsync(component, route, output);
    
    Console.WriteLine($"✅ Preview page generated at: {route}");
}, componentOption, routeOption, outputOption);

// Scaffold Library Command
var libraryCommand = new Command("scaffold-library", "Generate complete component library from Figma file");
var structureOption = new Option<bool>("--atomic", () => true, "Use atomic design structure");

libraryCommand.AddOption(fileOption);
libraryCommand.AddOption(outputOption);
libraryCommand.AddOption(structureOption);
libraryCommand.AddOption(tokenOption);

libraryCommand.SetHandler(async (string file, string output, bool atomic, string token) =>
{
    Console.WriteLine("🏗️  Scaffolding complete component library...");
    
    var libraryGenerator = new ComponentLibraryGenerator(new FigmaClient(token));
    await libraryGenerator.GenerateLibraryAsync(file, output, atomic);
    
    Console.WriteLine($"✅ Component library generated in: {output}");
}, fileOption, outputOption, structureOption, tokenOption);

rootCommand.AddCommand(extractTokensCommand);
rootCommand.AddCommand(scaffoldCommand);
rootCommand.AddCommand(previewCommand);
rootCommand.AddCommand(libraryCommand);

return await rootCommand.InvokeAsync(args);

static ComponentType ClassifyComponent(ComponentTree tree)
{
    var descendantCount = CountDescendants(tree);
    var hasInteraction = tree.Properties.ContainsKey("onClick") || tree.Type.Contains("BUTTON");
    
    return descendantCount switch
    {
        <= 3 when hasInteraction => ComponentType.Atom,
        <= 8 => ComponentType.Molecule,
        _ => ComponentType.Organism
    };
}

static int CountDescendants(ComponentTree tree)
{
    return tree.Children.Sum(child => 1 + CountDescendants(child));
}