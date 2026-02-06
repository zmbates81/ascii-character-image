# Contributing Guide

Thank you for your interest in contributing to ASCII Art Renderer. This document covers the development setup, project structure, code conventions, and workflows for common contribution tasks.

## Prerequisites

- **.NET 8 SDK** (version 8.0 or later) -- [Download](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)
- **Windows 10/11** -- Required for building and running the WPF application project (`AsciiRender.App`). The Core library and tests can be built on any platform.
- **Git** -- For version control
- A code editor with C# support (Visual Studio 2022, VS Code with C# Dev Kit, JetBrains Rider)

## Clone and Build

```bash
git clone <repository-url>
cd ascii-character-image
dotnet build
```

The solution file `AsciiRender.sln` at the repository root builds all three projects.

## Running Tests

```bash
dotnet test
```

This runs all unit tests and golden reference tests in the `AsciiRender.Tests` project. Tests target `net8.0` (not `net8.0-windows`) so they can run on Linux CI environments.

To run a specific test class:
```bash
dotnet test --filter "FullyQualifiedName~AsciiRender.Tests.LuminanceTests"
```

To see detailed test output (including benchmark timing data):
```bash
dotnet test --logger "console;verbosity=detailed"
```

## Project Structure

```
ascii-character-image/
├── AsciiRender.sln                      # Solution file
├── src/
│   ├── AsciiRender.Core/               # Algorithm library (no UI dependencies)
│   │   ├── AsciiRenderer.cs            # Main rendering engine (IRenderService)
│   │   ├── ImageData.cs                # Raw RGBA pixel data container
│   │   ├── RenderConfig.cs             # Rendering configuration (columns, ramp, etc.)
│   │   ├── RenderResult.cs             # Immutable render output
│   │   ├── RenderTiming.cs             # Performance timing instrumentation
│   │   ├── CellInfo.cs                 # Per-cell diagnostic data (readonly struct)
│   │   ├── CharacterRamps.cs           # Built-in character ramp presets
│   │   ├── IRenderService.cs           # Render service interface
│   │   └── IImageLoader.cs             # Image decoding abstraction
│   └── AsciiRender.App/                # WPF desktop application
│       ├── ViewModels/
│       │   ├── MainViewModel.cs        # Primary view model (state + commands)
│       │   ├── ViewModelBase.cs        # INotifyPropertyChanged base class
│       │   └── RelayCommand.cs         # ICommand implementations (sync + async)
│       ├── Services/
│       │   ├── WpfImageLoader.cs       # IImageLoader using WPF BitmapImage
│       │   └── SettingsService.cs      # JSON settings persistence
│       ├── Controls/
│       │   └── LearnPanel.xaml(.cs)    # Educational "How It Works" panel
│       ├── Styles/
│       │   └── DarkTheme.xaml          # Dark theme resources
│       ├── Converters/
│       │   └── ValueConverters.cs      # WPF value converters
│       ├── MainWindow.xaml(.cs)        # Main application window
│       └── App.xaml(.cs)               # Application entry point
├── tests/
│   └── AsciiRender.Tests/              # xUnit test project
│       ├── AsciiRendererTests.cs       # Behavioural tests for the renderer
│       ├── ImageDataTests.cs           # ImageData construction and pixel access
│       ├── LuminanceTests.cs           # Rec. 601 luminance formula verification
│       ├── RenderConfigTests.cs        # Config validation, cloning, and presets
│       ├── GoldenTests.cs              # Golden reference file comparisons
│       ├── BenchmarkTests.cs           # Performance regression guards
│       └── TestImageHelper.cs          # Synthetic test image generators
├── assets/
│   └── goldens/                        # Golden reference text files
│       ├── solid_white.txt
│       ├── solid_black.txt
│       ├── horizontal_gradient.txt
│       └── checkerboard.txt
└── docs/
    ├── user/
    │   └── quickstart.md               # User-facing quickstart guide
    └── dev/
        ├── architecture.md             # Architecture documentation
        ├── contributing.md             # This file
        └── decisions.md                # Architecture decision log
```

## Code Style

### General Conventions

- **Language**: C# with .NET 8, using file-scoped namespaces
- **Nullable reference types**: Enabled in all projects (`<Nullable>enable</Nullable>`)
- **Implicit usings**: Enabled (`<ImplicitUsings>enable</ImplicitUsings>`)
- **Indentation**: 4 spaces (see `.editorconfig` at the repository root)
- **Line endings**: LF (`\n`)
- **XML documentation**: Required on all public types and members in the Core library. Recommended for App layer public members.

### Naming

- Types and public members: `PascalCase`
- Private fields: `_camelCase` (with underscore prefix)
- Local variables and parameters: `camelCase`
- Constants: `PascalCase`
- Interfaces: `IPascalCase` (prefixed with `I`)

### Key Patterns

- **Immutable results**: `RenderResult`, `CellInfo`, and `RenderTiming` should not have public setters once constructed (with the exception of `RenderTiming` which is populated during rendering).
- **Config snapshotting**: Always call `config.Clone()` before reading configuration in long-running operations.
- **Guard clauses**: Use `ArgumentNullException.ThrowIfNull()` and explicit range checks at the start of public methods.
- **MVVM**: All UI state flows through `MainViewModel` properties. No code-behind logic beyond wiring up the DataContext.

## How to Add a New Character Ramp Preset

1. Open `src/AsciiRender.Core/CharacterRamps.cs`.

2. Add a new constant for the ramp string:
   ```csharp
   /// <summary>
   /// Description of the new ramp.
   /// </summary>
   public const string MyNewRamp = " .-~:;=!*#$@";
   ```

3. Add a name constant:
   ```csharp
   public const string MyNewRampName = "MyNewRamp";
   ```

4. Add an entry to the `PresetsDictionary`:
   ```csharp
   { MyNewRampName, MyNewRamp }
   ```

5. Add tests in `tests/AsciiRender.Tests/RenderConfigTests.cs`:
   - Verify the preset appears in `GetAllPresets()`
   - Verify `TryGetPreset` retrieves it by name
   - Ensure the ramp has at least 2 characters

6. The App layer automatically picks up new presets because `MainViewModel` populates `AvailableRamps` from `CharacterRamps.GetAllPresets()` at startup. No App code changes are needed.

## How to Add a New Test Image / Golden Test

### Adding a Synthetic Test Image Generator

1. Open `tests/AsciiRender.Tests/TestImageHelper.cs`.

2. Add a new static method that creates an `ImageData` from computed pixel values:
   ```csharp
   public static ImageData CreateMyPattern(int width, int height)
   {
       var pixels = new byte[width * height * ImageData.BytesPerPixel];
       // Fill pixels...
       return new ImageData(width, height, pixels);
   }
   ```

3. Write unit tests in the appropriate test class that exercise the new image pattern.

### Adding a New Golden Test

1. Add a new scenario entry to the `Scenarios` array in `tests/AsciiRender.Tests/GoldenTests.cs`:
   ```csharp
   ("my_pattern", () => TestImageHelper.CreateMyPattern(100, 100)),
   ```

2. Add a corresponding test method:
   ```csharp
   [Fact]
   public void MyPattern_MatchesGolden()
   {
       var image = TestImageHelper.CreateMyPattern(100, 100);
       AssertMatchesGolden("my_pattern", image);
   }
   ```

3. Generate the golden reference file (see below).

## How to Update Golden Reference Files

Golden files are stored in `assets/goldens/` and contain the exact expected ASCII output for each test scenario rendered with the fixed `GoldenConfig()` (40 columns, aspect ratio 0.5, Standard ramp, no inversion).

To regenerate all golden files after an intentional rendering change:

1. Open `tests/AsciiRender.Tests/GoldenTests.cs`.
2. Temporarily remove the `Skip` attribute from the `UpdateGoldens` test:
   ```csharp
   [Fact]  // Remove: (Skip = "Run manually to update golden files")
   public void UpdateGoldens()
   ```
3. Run the test:
   ```bash
   dotnet test --filter "FullyQualifiedName~GoldenTests.UpdateGoldens"
   ```
4. Verify the updated golden files look correct by inspecting them in `assets/goldens/`.
5. Restore the `Skip` attribute.
6. Run the full test suite to confirm all golden tests pass:
   ```bash
   dotnet test
   ```
7. Commit the updated golden files alongside the rendering changes.

**Important**: Golden tests use synthetic images (not real photos) so they are fully reproducible across platforms and do not depend on external image files.
