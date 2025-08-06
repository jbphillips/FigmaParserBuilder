# Blazor Design Component Library

A CLI-powered system that extracts Figma design files into a modular Razor component library for Blazor Hybrid 
applications. It bridges design and development by generating styled, reusable components across atoms, 
molecules, organisms, templates, and full pages.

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

dotnet run --project Blazorp.PageCreator scaffold-library  --file V30OyKe222fZXgJj9RhlzG  --output ./ComponentLibrary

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
        %% CLI
        A1["User runs CLI command"]
        A2["Parse CLI arguments"]
        A3["Select operation (scaffold-library, extract-tokens, scaffold-component, generate-preview, emit-preview-registry)"]

        %% Figma API
        B1["FigmaClient"]
        B2["Fetch Figma file data"]
        B3["Fetch frames, components, styles, tokens"]

        %% Core
        C1["FigmaParser"]
        C2["Analyze design structure"]
        C3["Extract atomic hierarchy (Atoms, Molecules, Organisms, Templates, Pages)"]
        C4["Extract design tokens"]
        C5["Generate Razor components"]
        C6["Generate .razor.css files"]
        C7["Generate .razor.cs files"]
        C8["Generate preview pages"]
        C9["Generate documentation (README, registry)"]
        C10["Generate ServiceCollectionExtensions"]
        C11["Generate DesignTokenService"]

        %% Output
        D1["ComponentLibrary.csproj"]
        D2["Atoms/"]
        D3["Molecules/"]
        D4["Organisms/"]
        D5["Templates/"]
        D6["Pages/"]
        D7["PreviewPages/"]
        D8["DesignTokens/"]
        D9["README.md"]
        D10["ServiceCollectionExtensions.cs"]
        D11["DesignTokenService.cs"]

        %% CLI flow
        A1 --> A2 --> A3

        %% Figma API interaction
        A3 --> B1
        B1 --> B2 --> B3

        %% Core processing
        B3 --> C1
        C1 --> C2 --> C3
        C2 --> C4
        C3 --> C5
        C4 --> C11
        C5 --> C6
        C5 --> C7
        C5 --> C8
        C5 --> C9
        C5 --> C10

        %% Output structure
        C5 --> D2
        C5 --> D3
        C5 --> D4
        C5 --> D5
        C5 --> D6
        C8 --> D7
        C4 --> D8
        C9 --> D9
        C10 --> D10
        C11 --> D11
        C5 --> D1

        %% Legend
        classDef cli fill:#e3f2fd,stroke:#2196f3,stroke-width:2px;
        classDef api fill:#fff3e0,stroke:#fb8c00,stroke-width:2px;
        classDef core fill:#e8f5e9,stroke:#43a047,stroke-width:2px;
        classDef output fill:#f3e5f5,stroke:#8e24aa,stroke-width:2px;

        class A1,A2,A3 cli
        class B1,B2,B3 api
        class C1,C2,C3,C4,C5,C6,C7,C8,C9,C10,C11 core
        class D1,D2,D3,D4,D5,D6,D7,D8,D9,D10,D11 output
```