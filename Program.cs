using System.CommandLine;
using FigmaParser.Models;
using FigmaParser;
using FigmaParser.Services;
using FigmaParser.Generators;
using System.Text;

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

// Export Icons Command
var exportIconsCommand = new Command("export-icons", "Export icons from Figma as SVG/PNG files");
var iconFileOption = new Option<string>("--file", "Figma file key") { IsRequired = true };
var iconOutputOption = new Option<string>("--output", () => "Icons", "Output directory");
var iconTokenOption = new Option<string>("--token", "Figma access token (optional if configured)");
var iconFrameOption = new Option<string>("--frame", "Specific frame containing icons (optional)");
var iconNodeIdOption = new Option<string>("--node-id", "Specific node ID from Figma URL (e.g., 60653-13389)");
var iconUrlOption = new Option<string>("--url", "Figma URL to extract node ID from");
var formatsOption = new Option<string[]>("--formats", () => new[] { "svg" }, "Export formats (svg, png, jpg)");
var iconOptionsOption = new Option<string>("--options", () => "scale:1.0;manifest:true;blazor:true;namespace:Components.Icons;filter:smart", "Export options including filter mode as key:value pairs separated by semicolons");

exportIconsCommand.AddOption(iconFileOption);
exportIconsCommand.AddOption(iconFrameOption);
exportIconsCommand.AddOption(iconNodeIdOption);
exportIconsCommand.AddOption(iconUrlOption);
exportIconsCommand.AddOption(iconOutputOption);
exportIconsCommand.AddOption(formatsOption);
exportIconsCommand.AddOption(iconOptionsOption);
exportIconsCommand.AddOption(iconTokenOption);

exportIconsCommand.SetHandler(async (string file, string frame, string nodeId, string url, string output, string[] formats, string options, string token) =>
{
    Console.WriteLine($"🎯 Exporting icons from Figma file: {file}");
    
    // Extract node ID from URL if provided
    if (!string.IsNullOrEmpty(url) && string.IsNullOrEmpty(nodeId))
    {
        nodeId = FigmaClient.ExtractNodeIdFromUrl(url) ?? "";
        if (!string.IsNullOrEmpty(nodeId))
        {
            Console.WriteLine($"📍 Extracted node ID from URL: {nodeId}");
        }
    }
    
    // Parse options string
    var parsedOptions = ParseIconOptions(options);
    
    var client = new FigmaClient(token);
    var iconExporter = new IconExporter(client);
    
    var exportOptions = new IconExportOptions
    {
        IconFrameName = string.IsNullOrEmpty(frame) ? null : frame,
        NodeId = string.IsNullOrEmpty(nodeId) ? null : nodeId,
        Formats = formats,
        Scale = (double)(parsedOptions.GetValueOrDefault("scale", 1.0)),
        GenerateManifest = (bool)(parsedOptions.GetValueOrDefault("manifest", true)),
        GenerateBlazorComponent = (bool)(parsedOptions.GetValueOrDefault("blazor", true)),
        ComponentNamespace = parsedOptions.GetValueOrDefault("namespace", "Components.Icons")?.ToString() ?? "Components.Icons",
        FilterMode = parsedOptions.GetValueOrDefault("filter", "smart")?.ToString() ?? "smart"
    };
    
    var exportedIcons = await iconExporter.ExportIconsAsync(file, output, exportOptions);
    
    Console.WriteLine($"✅ Exported {exportedIcons.Count} icons to: {output}");
    if (exportOptions.GenerateBlazorComponent)
    {
        Console.WriteLine($"📦 Generated Blazor Icon component in namespace: {exportOptions.ComponentNamespace}");
    }
}, iconFileOption, iconFrameOption, iconNodeIdOption, iconUrlOption, iconOutputOption, formatsOption, iconOptionsOption, iconTokenOption);

// Scaffold Component Command
var scaffoldCommand = new Command("scaffold-component", "Generate a Razor component from Figma frame");
var frameOption = new Option<string>("--frame", "Frame name in Figma");
var nodeIdOption = new Option<string>("--node-id", "Figma node ID (e.g. 62948-29484 from the URL node-id param)");
var typeOption = new Option<ComponentType>("--type", () => ComponentType.Auto, "Component type (atom, molecule, organism, auto)");
var namespaceOption = new Option<string>("--namespace", () => "Components", "Component namespace");

scaffoldCommand.AddOption(fileOption);
scaffoldCommand.AddOption(frameOption);
scaffoldCommand.AddOption(nodeIdOption);
scaffoldCommand.AddOption(typeOption);
scaffoldCommand.AddOption(outputOption);
scaffoldCommand.AddOption(namespaceOption);
scaffoldCommand.AddOption(tokenOption);

scaffoldCommand.SetHandler(async (string file, string frame, string nodeId, ComponentType type, string output, string ns, string token) =>
{
    if (string.IsNullOrEmpty(frame) && string.IsNullOrEmpty(nodeId))
    {
        Console.WriteLine("❌ Provide either --frame or --node-id.");
        return;
    }

    var client = new FigmaClient(token);
    var designTokens = new DesignTokens();
    var parser = new FigmaParser.FigmaParser(client, designTokens);
    var generator = new ComponentGenerator();

    ComponentTree componentTree;
    if (!string.IsNullOrEmpty(nodeId))
    {
        Console.WriteLine($"🔧 Scaffolding {type} component from node ID: {nodeId}");
        componentTree = await parser.ParseNodeByIdAsync(file, nodeId);
    }
    else
    {
        Console.WriteLine($"🔧 Scaffolding {type} component from frame: {frame}");
        componentTree = await parser.ParseFrameToComponentTreeAsync(file, frame);
    }

    var actualType = type == ComponentType.Auto ? ClassifyComponent(componentTree) : type;
    var component = await generator.GenerateComponentAsync(componentTree, actualType, ns);
    await generator.WriteComponentAsync(component, output, actualType);

    Console.WriteLine($"✅ Generated {actualType} component: {component.Name}");
}, fileOption, frameOption, nodeIdOption, typeOption, outputOption, namespaceOption, tokenOption);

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

// Emit Preview Registry Command
var emitPreviewRegistryCommand = new Command("emit-preview-registry", "Generate preview page registry for components");
var scanPathsOption = new Option<string[]>("--scan-paths", description: "Folders to scan for preview pages") { Arity = ArgumentArity.ZeroOrMore };
var optOutFoldersOption = new Option<string[]>("--opt-out-folders", description: "Folders to exclude from registry") { Arity = ArgumentArity.ZeroOrMore };
var includeComponentNamesOption = new Option<bool>("--include-component-names", () => true, "Include component names in registry");
var generateIndexOption = new Option<bool>("--generate-index", () => true, "Generate index components in registry");

emitPreviewRegistryCommand.AddOption(outputOption);
emitPreviewRegistryCommand.AddOption(scanPathsOption);
emitPreviewRegistryCommand.AddOption(optOutFoldersOption);
emitPreviewRegistryCommand.AddOption(includeComponentNamesOption);
emitPreviewRegistryCommand.AddOption(generateIndexOption);

emitPreviewRegistryCommand.SetHandler(
    async (string output, string[] scanPaths, string[] optOutFolders, bool includeComponentNames, bool generateIndex) =>
    {
        Console.WriteLine("🗂️  Generating preview page registry...");

        // Use the PreviewPageRegistryGenerator to create the registry
        var generator = new PreviewPageRegistryGenerator();
        await generator.EmitRegistryAsync(
            output,
            scanPaths.Length > 0 ? scanPaths : null,
            optOutFolders.Length > 0 ? optOutFolders : null,
            includeComponentNames,
            generateIndex
        );
    },
    outputOption, scanPathsOption, optOutFoldersOption, includeComponentNamesOption, generateIndexOption
);

rootCommand.AddCommand(extractTokensCommand);
rootCommand.AddCommand(exportIconsCommand);
rootCommand.AddCommand(scaffoldCommand);
rootCommand.AddCommand(previewCommand);
rootCommand.AddCommand(libraryCommand);
rootCommand.AddCommand(emitPreviewRegistryCommand);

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

static Dictionary<string, object> ParseIconOptions(string optionsString)
{
    var options = new Dictionary<string, object>
    {
        ["scale"] = 1.0,
        ["manifest"] = true,
        ["blazor"] = true,
        ["namespace"] = "Components.Icons",
        ["filter"] = "smart"
    };
    
    if (string.IsNullOrEmpty(optionsString))
        return options;
    
    var pairs = optionsString.Split(';', StringSplitOptions.RemoveEmptyEntries);
    
    foreach (var pair in pairs)
    {
        var keyValue = pair.Split(':', 2);
        if (keyValue.Length == 2)
        {
            var key = keyValue[0].Trim().ToLower();
            var value = keyValue[1].Trim();
            
            switch (key)
            {
                case "scale":
                    if (double.TryParse(value, out var scale))
                        options[key] = scale;
                    break;
                case "manifest":
                case "blazor":
                    if (bool.TryParse(value, out var boolValue))
                        options[key] = boolValue;
                    break;
                case "namespace":
                case "filter":
                    options[key] = value;
                    break;
            }
        }
    }
    
    return options;
}