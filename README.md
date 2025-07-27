# Blazorp PageCreator

A .NET 9 console application that converts Figma designs into Blazor Razor components. This tool connects to the Figma API, parses design frames, and generates corresponding Razor components with proper styling and structure.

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


### Discovery Commands:

# List all available frames in a Figma file (use any frame name to see all)
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="NonExistent"
```

# Test API connection with minimal frame
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Desktop - 1"
```


### Basic Generation Commands:

# Generate from main desktop frame
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Desktop - 1"
```

# Generate with custom output directory
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Desktop - 1" --output="MyComponents"
```

# Generate from nested frame
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Frame 1"
```


### Target Specific Components:

# Generate logo component only
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Logo Copy right"
```

# Generate from different file (when you find the correct one)
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="My Villages / Tabs"
```

# Generate events page (when correct file is found)
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Events/Calendar"
```


### Organize Output Commands:

# Generate UI components to specific folder
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Desktop - 1" --output="UIComponents"
```

# Generate pages to pages folder
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="HomePage" --output="Pages"
```

# Generate layouts to layouts folder
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="MainLayout" --output="Layouts"
```

### Batch Processing Commands:

# Generate multiple components (run sequentially)
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Desktop - 1" --output="Components/Desktop"
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Frame 1" --output="Components/Frame"
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Logo Copy right" --output="Components/Logo"
```

# Generate app screens (when correct file found)
```
dotnet run --project Blazorp.PageCreator.csproj --file=CORRECT_FILE_KEY --frame="Home" --output="Pages/Home"
dotnet run --project Blazorp.PageCreator.csproj --file=CORRECT_FILE_KEY --frame="Events" --output="Pages/Events"
dotnet run --project Blazorp.PageCreator.csproj --file=CORRECT_FILE_KEY --frame="Profile" --output="Pages/Profile"
```

# Generate HTML preview
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Welcome Screen" --output="Pages" --html
```

# Or use --preview
```
dotnet run --project Blazorp.PageCreator.csproj --file=V30OyKe222fZXgJj9RhlzG --frame="Welcome Screen" --output="Pages" --preview
```

# Extract design tokens from a Figma file
dotnet run --project Blazorp.PageCreator.csproj extract-tokens --file V30OyKe222fZXgJj9RhlzG

# Scaffold a specific component from a Figma frame as a molecule
dotnet run --project Blazorp.PageCreator.csproj scaffold-component --file V30OyKe222fZXgJj9RhlzG --frame "Card/Standard" --type molecule

# Generate a preview page for a component
dotnet run --project Blazorp.PageCreator.csproj generate-preview --component EventCard --route "/preview/event-card"

# Generate the full component library from a Figma file
dotnet run --project Blazorp.PageCreator.csproj scaffold-library --file V30OyKe222fZXgJj9RhlzG --output ./ComponentLibrary