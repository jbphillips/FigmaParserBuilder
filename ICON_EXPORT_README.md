# Icon Export Feature

## Overview

The Figma parser now supports exporting icons from Figma files as SVG, PNG, or JPG files, with automatic generation of Blazor components for easy use in your applications.

## Usage

### Basic Icon Export

Export all icons from a Figma file as SVG:

```bash
dotnet run export-icons --file SrCaW0YRe7UxqmXL025tnN --output ./Icons
```

### Export Icons from Specific Frame

If your icons are organized in a specific frame (e.g., "Icons" or "Icon Library"):

```bash
dotnet run export-icons --file YOUR_FIGMA_FILE_KEY --frame "Icons" --output ./Icons
```

### Export Icons from Specific Layer by Node ID

For precise targeting of a specific layer using the node ID from the Figma URL:

```bash
dotnet run export-icons --file SrCaW0YRe7UxqmXL025tnN --node-id "60653:13389" --output ./Icons
```

### Export Icons from Specific Layer by Figma URL

You can also provide the complete Figma URL and the system will extract the node ID automatically:

```bash
dotnet run export-icons --file SrCaW0YRe7UxqmXL025tnN --url "https://www.figma.com/design/SrCaW0YRe7UxqmXL025tnN/TVA?node-id=60653-13389&p=f&t=LoDnNo0G7OOC049f-0" --output ./Icons
```

### Export Multiple Formats

Export icons in multiple formats:

```bash
dotnet run export-icons --file YOUR_FIGMA_FILE_KEY --formats svg png --output ./Icons
```

### Custom Options

Customize the export with various options:

```bash
dotnet run export-icons --file YOUR_FIGMA_FILE_KEY --output ./Icons --options "scale:2.0;manifest:true;blazor:true;namespace:MyApp.Icons"
```

## Available Options

| Option | Description | Default |
|--------|-------------|---------|
| `--file` | Figma file key (required) | - |
| `--frame` | Specific frame containing icons | All frames |
| `--node-id` | Specific node ID (e.g., 60653:13389) | - |
| `--url` | Complete Figma URL to extract node ID from | - |
| `--output` | Output directory | `Icons` |
| `--formats` | Export formats (svg, png, jpg) | `svg` |
| `--token` | Figma access token | Environment variable |
| `--options` | Additional options (see below) | See defaults |

### Options String Format

The `--options` parameter accepts semicolon-separated key:value pairs:

- `scale:1.5` - Export scale factor (default: 1.0)
- `manifest:false` - Generate icon manifest file (default: true)
- `blazor:false` - Generate Blazor component (default: true)
- `namespace:MyApp.Icons` - Component namespace (default: Components.Icons)
- `filter:smart` - Icon filtering mode (default: smart)

### Filter Modes

Control which icons are exported to avoid getting thousands of generic "vector" icons:

- **`smart`** (default): Excludes generic names like "vector", requires meaningful names or icon keywords
- **`named-only`**: Only exports icons with meaningful, non-generic names
- **`components-only`**: Only exports Figma components (usually the cleanest icons)
- **`all`**: Exports everything that could be an icon (use with caution - may export 16,000+ items)

## Generated Files

The export process creates:

1. **Icon Files**: Individual icon files in the specified formats
   ```
   Icons/
   ??? svg/
   ?   ??? home.svg
   ?   ??? user.svg
   ?   ??? ...
   ??? png/
       ??? home.png
       ??? user.png
       ??? ...
   ```

2. **Icon Manifest** (`icon-manifest.json`): Metadata about all exported icons
   ```json
   {
     "generatedAt": "2024-01-01T00:00:00Z",
     "totalIcons": 25,
     "formats": ["svg", "png"],
     "icons": [
       {
         "name": "home",
         "figmaId": "123:456",
         "width": 24,
         "height": 24,
         "formats": {
           "svg": "home.svg",
           "png": "home.png"
         }
       }
     ]
   }
   ```

3. **Blazor Components**: Ready-to-use Blazor components
   - `Icon.razor` - Main icon component
   - `Icon.razor.cs` - Component code-behind
   - `IconType.cs` - Enum with all icon types

## Using Generated Blazor Icons

After generation, you can use icons in your Blazor components:

```razor
@using Components.Icons

<!-- Basic usage -->
<Icon Type="IconType.Home" />

<!-- With custom styling -->
<Icon Type="IconType.User" Width="32" Height="32" CssClass="text-primary" />

<!-- Different format -->
<Icon Type="IconType.Settings" Format="IconFormat.Png" />
```

## Icon Detection

The system automatically detects icons based on:

- Names containing "icon", "ico", "symbol", "glyph", or "pictogram"
- Vector shapes that are roughly square (within 20% variance)
- Reasonable size constraints (8-200px)
- Components with vector fills

## Figma Setup Recommendations

For best results:

1. **Organize Icons**: Place icons in a dedicated frame named "Icons" or similar
2. **Consistent Naming**: Use clear, descriptive names for your icons
3. **Proper Sizing**: Keep icons at consistent sizes (e.g., 24x24px)
4. **Vector Format**: Use vector shapes rather than raster images

## Examples

### Export Icons from "Icon Library" Frame

```bash
dotnet run export-icons --file abc123def456 --frame "Icon Library" --output ./src/Icons
```

### Export Icons from Specific Layer by Node ID

```bash
dotnet run export-icons --file SrCaW0YRe7UxqmXL025tnN --node-id "60653:13389" --output ./Icons
```

### Export Icons from Figma URL

```bash
dotnet run export-icons --file SrCaW0YRe7UxqmXL025tnN --url "https://www.figma.com/design/SrCaW0YRe7UxqmXL025tnN/TVA?node-id=60653-13389" --output ./Icons
```

### Export Only Named Icons (Avoid Generic "vector" Files)

```bash
dotnet run export-icons --file SrCaW0YRe7UxqmXL025tnN --node-id "60653:13389" --options "filter:named-only" --output ./Icons
```

### Export Only Figma Components (Cleanest Icons)

```bash
dotnet run export-icons --file SrCaW0YRe7UxqmXL025tnN --node-id "60653:13389" --options "filter:components-only" --output ./Icons
```

### High Resolution PNG Export

```bash
dotnet run export-icons --file abc123def456 --formats png --options "scale:3.0" --output ./Icons
```

### Multiple Formats with Custom Namespace and Filtering

```bash
dotnet run export-icons --file abc123def456 --formats svg png --options "namespace:MyCompany.UI.Icons;blazor:true;filter:named-only" --output ./Icons
```

## Node ID vs Frame Name

### Using Node ID (Recommended for Precision)
- **Pros**: Exact targeting, faster execution, works with nested layers
- **Cons**: Requires extracting ID from Figma URL
- **Best for**: Specific layers, complex nested structures

### Using Frame Name  
- **Pros**: Human-readable, easier to remember
- **Cons**: May fail with special characters or deeply nested structures
- **Best for**: Top-level frames with simple names

### Getting Node ID from Figma
1. Open your Figma file
2. Select the specific layer/frame you want to export
3. Copy the URL from your browser
4. The node ID is the part after `node-id=` (e.g., `60653-13389`)
5. Use either the `--node-id` parameter with the ID, or `--url` parameter with the full URL

## Duplicate Handling

The system automatically handles duplicate icons in several ways:

### **Duplicate Icon Names**
When multiple icons have the same name (e.g., multiple "vector" icons), the system will:
- Skip processing duplicates during export
- Generate unique filenames (e.g., `icon.svg`, `icon_1.svg`, `icon_2.svg`) 
- Group them properly in the manifest file
- Create a single entry in the Blazor enum

### **File Conflicts**
If files with the same name already exist in the output directory:
- New files get unique names with numeric suffixes
- No existing files are overwritten
- The manifest tracks the actual filenames used

### **Error Prevention**
The updated system prevents the `ArgumentException: An item with the same key has already been added` error by:
- Using HashSet to track processed icons
- Properly handling duplicate keys in dictionaries
- Graceful handling of naming conflicts

### **Logging**
The system provides helpful feedback about duplicates:
```
??  Found 15 icons with duplicate names:
   - vector
   - shape  
   - icon
   ... and 12 more
   Duplicates will be automatically handled with unique filenames.