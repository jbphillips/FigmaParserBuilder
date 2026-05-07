# Blazor Design Component Library

A CLI-powered system that extracts Figma design files into a modular Razor component library for Blazor Hybrid 
applications. It bridges design and development by generating styled, reusable components across atoms, 
molecules, organisms, templates, and full pages.


Latest figma: SrCaW0YRe7UxqmXL025tnN

## Features

- 🎨 **Figma Integration**: Direct API connection to fetch design data
- 🔧 **Automatic Component Generation**: Converts Figma frames to Razor components
- 📱 **Responsive Design**: Extracts layout properties and CSS styling
- 🧩 **Component Hierarchy**: Maintains design structure in generated code
- 🎯 **MudBlazor Ready**: Generated components work with MudBlazor framework
- 📁 **Organized Output**: Creates structured component folders

## Prerequisites

- .NET 9 SDK
- Valid Figma Personal Access Token
- Access to Figma file you want to convert

## Installation

1. Clone the repository
2. Navigate to the project directory
3. Restore dependencies:


# Blazor Design Component Library

A CLI-powered system that extracts Figma design files into a modular Razor component library for Blazor Hybrid applications. It bridges design and development by generating styled, reusable components across atoms, molecules, organisms, templates, and full pages.

---

## 🔍 Why We Built It

Blazor lacks native tooling to scaffold reusable UI components from design systems. This library solves:
- Manual recreation of layouts
- Design inconsistencies
- Redundant markup across pages
- Poor scalability for rebranding

This tool converts verified Figma frames into functional UI components with design fidelity and semantic structure.

## 🧱 Atomic Architecture

| Layer         | Purpose                                        | Examples              |
|---------------|------------------------------------------------|-----------------------|
| Atoms         | UI primitives                                  | Button, Icon          |
| Molecules     | Small clusters                                 | InputGroup, CardHeader|
| Organisms     | Full sections                                  | EventsList, VenueFilter|
| Templates     | Layout scaffolds                               | FilterView            |
| Pages         | Full UI views                                  | Dashboard             |

---

## ⚙ CLI Command

```bash

// PURPL
dotnet run --project Blazorp.PageCreator scaffold-library  --file V30OyKe222fZXgJj9RhlzG  --output ./ComponentLibrary 

// Newest 
dotnet run --project Blazorp.PageCreator scaffold-library  --file SrCaW0YRe7UxqmXL025tnN  --output ./ComponentLibrary

````


🧠 Folder Output

ComponentLibrary/
├── Atoms/
│   └── Button.razor + .razor.css
├── Molecules/
│   └── CardHeader.razor
├── Organisms/
│   └── EventsList.razor
├── Templates/
│   └── FilterView.razor
├── Pages/
│   └── Dashboard.razor
├── PreviewPages/
│   └── EventCardPreview.razor
├── DesignTokens/
│   └── colors.json, spacing.json

🎨 Styling Strategy

- Each component gets a .razor.css file

- CSS tokens extracted from design (var(--token))

- Optional runtime theming via DesignTokenService

🚀 Usage

```
@using YourLibrary.Components.Atoms 

<DesignButton Text="Save" OnClick="@HandleSave" />


@using YourLibrary.Components.Organisms

<EventsList Events="@UpcomingEvents" />

```

🌟 Benefits

🔒 Design fidelity preserved

🧩 Components reused across pages

🕒 Rapid implementation

🎯 Shared visual language between teams

-------------------------------------------------------------------------

# Extract cpomponent by ID
dotnet run -- scaffold-component --file SrCaW0YRe7UxqmXL025tnN --node-id 62948-29484 --type molecule --output ./ComponentLibrary

# Extract design tokens from a Figma file
dotnet run --project Blazorp.PageCreator.csproj extract-tokens --file V30OyKe222fZXgJj9RhlzG

# Scaffold a specific component from a Figma frame as a molecule
dotnet run --project Blazorp.PageCreator.csproj scaffold-component --file V30OyKe222fZXgJj9RhlzG --frame "Card/Standard" --type molecule

# Generate a preview page for a component
dotnet run --project Blazorp.PageCreator.csproj generate-preview --component EventCard --route "/preview/event-card"

# Generate the full component library from a Figma file
dotnet run --project Blazorp.PageCreator.csproj scaffold-library --file V30OyKe222fZXgJj9RhlzG --output ./ComponentLibrary

-------	# Generate a full component library preview with custom output path

# Generate preview page registry (standalone)
dotnet run --project Blazorp.PageCreator.csproj emit-preview-registry --output ./ComponentLibrary

# Generate preview page registry with custom scan paths
dotnet run --project Blazorp.PageCreator.csproj emit-preview-registry --output ./ComponentLibrary --scan-paths "./PreviewPages" "./TestPages"
dotnet run --project Blazorp.PageCreator.csproj emit-preview-registry --output ./ComponentLibrary --scan-paths "./ComponentLibrary/PreviewPages"

# Generate preview page registry with opt-out folders
dotnet run --project Blazorp.PageCreator.csproj emit-preview-registry --output ./ComponentLibrary --opt-out-folders "Experimental" "Legacy"

# Generate preview page registry without component names (minimal)
dotnet run --project Blazorp.PageCreator.csproj emit-preview-registry --output ./ComponentLibrary --include-component-names false

# Generate preview page registry without index components
dotnet run --project Blazorp.PageCreator.csproj emit-preview-registry --output ./ComponentLibrary --generate-index false


**🎬What Blazorp.PageCreator Does:**
When you run the CLI tool with the generate-library command, it will:
1.	Analyze the Figma file (destination url) - Discovers all components from Figma design
2.  Generate Razor components - Creates .razor, .razor.cs, and .razor.css files for each component
3.	Create project structure - Generates the complete ComponentLibrary.csproj
4.	Extract design tokens - Creates DesignTokenService.cs without FigmaParser dependencies
5.	Generate documentation - Creates README and preview pages
6.	Add service extensions - Creates ServiceCollectionExtensions.cs for DI registration
	
**🏃‍♂️‍➡️How to Run It:**
```
cd "C:\Users\jammi\GitLab\NET projects\FigmaParserBuilder"
dotnet run -- generate-library --file V30OyKe222fZXgJj9RhlzG --output "C:\Users\jammi\GitLab\NET projects\ComponentLibrary"
```

**🎁What You'll Get:**
After running, the ComponentLibrary will contain:
- MAUI-compatible .csproj file (with static assets)
- Generated Razor components organized by type (atoms/molecules/organisms)
- Standalone DesignTokenService (no FigmaParser dependencies)
- ServiceCollectionExtensions for DI registration
- Preview pages for testing components
- Documentation with component lists

**📳The Shell Project:**
- Project reference the ComponentLibrary
- Use components like <Homecardslider> in razor pages
- Register services with builder.Services.AddComponentLibrary()
- Navigate to previews with routes like /preview/buttons

You'll get a complete, ready-to-use ComponentLibrary that's fully compatible with Blazor Hybrid Shell project

```mermaid
    flowchart TD
    A["Figma Design File"]
    B["Blazorp.PageCreator CLI"]
    C["Component Generation"]

    subgraph Library["Component Library"]
        D1["Atoms (Button, Icon)"]
        D2["Molecules (InputGroup, CardHeader)"]
        D3["Organisms (EventsList, VenueFilter)"]
        D4["Templates (FilterView)"]
        D5["Pages (Dashboard)"]
    end

    E["Accelerated App Development"]
    F["Consistent User Experience"]

    A --> B
    B --> C
    C --> Library
    Library --> E
    Library --> F
```

##Tips and Tricks and generally useful info:

The exporter gets components from the Figma file using the file key you provide (--file <fileKey>). By default, it retrieves components, frames, and styles directly from the Figma file’s document structure via the Figma API.

**Where does it get components?**
- It fetches all components, frames, and design tokens defined in the Figma file.
- If you specify a frame (e.g., --frame "Welcome Screen"), it targets that frame and its child components.
- For full library exports (e.g., scaffold-library), it typically scans the entire file for components organized by Figma’s structure (pages, frames, components).

**Where should you get them?**
- You should get components from the “Main components” section or dedicated component pages in your Figma file.
- For atomic design, ensure your Figma file has clear sections for Atoms, Molecules, Organisms, Templates, and Pages.
- “High-Fi designs” and “Wireframes” are useful for reference, but the exporter works best with finalized, reusable components (not wireframes or incomplete drafts).

**Are we getting them from the correct place?**
- If your Figma file is organized with a “Main components” page or section, and you run the exporter against that file (or specify the correct frame/page), you are getting them from the right place.
- If you run the exporter against a page with only wireframes or incomplete designs, you may not get production-ready components.
- Always verify that your Figma file’s structure matches your intended output (i.e., components are in the correct sections and are finalized).

**Summary:**
- The exporter pulls from the Figma file and frame you specify.
- For best results, use the “Main components” or dedicated component pages in Figma.
- Double-check your Figma file’s organization to ensure you’re exporting from the correct section.
