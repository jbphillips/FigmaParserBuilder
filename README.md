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

# Extract design tokens from a Figma file
dotnet run --project Blazorp.PageCreator.csproj extract-tokens --file V30OyKe222fZXgJj9RhlzG

# Scaffold a specific component from a Figma frame as a molecule
dotnet run --project Blazorp.PageCreator.csproj scaffold-component --file V30OyKe222fZXgJj9RhlzG --frame "Card/Standard" --type molecule

# Generate a preview page for a component
dotnet run --project Blazorp.PageCreator.csproj generate-preview --component EventCard --route "/preview/event-card"

# Generate the full component library from a Figma file
dotnet run --project Blazorp.PageCreator.csproj scaffold-library --file V30OyKe222fZXgJj9RhlzG --output ./ComponentLibrary