# Architecture

This document describes the high-level architecture of the ASCII Art Renderer, covering the project structure, component responsibilities, data flow, and design principles.

## Solution Overview

The solution (`AsciiRender.sln`) contains three projects:

| Project                  | Type            | Target Framework    | Purpose                                  |
|--------------------------|-----------------|---------------------|------------------------------------------|
| `AsciiRender.Core`       | Class Library   | `net8.0`            | Platform-independent rendering algorithm |
| `AsciiRender.App`        | WPF Application | `net8.0-windows`    | Desktop UI (MVVM pattern)                |
| `AsciiRender.Tests`      | xUnit Tests     | `net8.0`            | Unit tests and golden reference tests    |

## Dependency Diagram

```mermaid
graph TD
    App[AsciiRender.App<br/>WPF/MVVM] --> Core[AsciiRender.Core<br/>Algorithm Library]
    Tests[AsciiRender.Tests<br/>xUnit] --> Core
```

The App project depends on Core. The Tests project depends on Core. There is no dependency from Core to App or Tests, and no dependency from Tests to App. This ensures the rendering algorithm can be tested without any WPF infrastructure.

## Core Library (`AsciiRender.Core`)

The Core library contains all rendering logic with zero UI dependencies. It targets plain `net8.0` and can run on any platform supported by .NET 8.

### Key Types

#### `ImageData`

Represents raw, decoded image pixel data in RGBA format. Each pixel occupies 4 consecutive bytes (Red, Green, Blue, Alpha) in a flat `byte[]` array stored in row-major order. Provides `GetPixel(x, y)` for individual pixel access and `GetLuminance(x, y)` for computing Rec. 601 perceived brightness.

- Width, Height, Pixels properties
- `BytesPerPixel` constant (always 4)
- Constructor validates dimensions and pixel buffer length

#### `RenderConfig`

Mutable configuration object controlling rendering behavior:

- `OutputColumns` (int, default 80) -- horizontal character resolution
- `AspectRatioCorrection` (double, default 0.5) -- compensates for characters being taller than wide
- `CharacterRamp` (string, default Standard) -- characters ordered dark-to-bright
- `InvertBrightness` (bool, default false) -- reverses the ramp mapping
- `Validate()` -- throws `ArgumentException` for invalid values
- `Clone()` -- creates a deep copy for config snapshotting

Supports JSON serialization via `System.Text.Json` attributes for settings persistence.

#### `CharacterRamps`

Static class providing four built-in character ramp presets:

| Name       | Length | Characters                                   |
|------------|--------|----------------------------------------------|
| Standard   | 10     | ` .:-=+*#%@`                                 |
| Detailed   | 70     | Full 70-character high-fidelity ramp          |
| Blocks     | 5      | ` ░▒▓█` (Unicode block elements)             |
| Simple     | 5      | ` .oO@`                                      |

Provides `GetAllPresets()` returning a read-only dictionary and `TryGetPreset(name, out ramp)` with case-insensitive lookup.

#### `AsciiRenderer`

The main rendering engine implementing `IRenderService`. Algorithm phases:

1. **Grid Computation** -- Calculates cell dimensions from output columns, image size, and aspect ratio correction. Clamps columns to image width.
2. **Pixel Sampling** -- For each cell, iterates over all source pixels in the cell region and computes average luminance using Rec. 601 coefficients (0.299R + 0.587G + 0.114B).
3. **Character Mapping** -- Maps each cell's normalized luminance [0.0, 1.0] to a ramp index, applies inversion if configured, and assembles the output string.

Constructor overloads:
- `AsciiRenderer()` -- no image loader; only the `Render(ImageData, RenderConfig)` overload is available
- `AsciiRenderer(IImageLoader)` -- enables `Render(byte[], RenderConfig)` and `Render(Stream, RenderConfig)` overloads that decode encoded image data before rendering

All rendering is deterministic: identical inputs always produce identical outputs.

#### `IRenderService`

Interface defining three render overloads:
- `Render(byte[] imageData, RenderConfig config)` -- from encoded bytes
- `Render(Stream imageStream, RenderConfig config)` -- from a stream
- `Render(ImageData image, RenderConfig config)` -- from pre-decoded pixels

#### `IImageLoader`

Platform abstraction for decoding encoded image data (PNG, JPEG, etc.) into `ImageData`. Implementations are platform-specific:
- `WpfImageLoader` (in App project) uses WPF's `BitmapImage` and `FormatConvertedBitmap`
- Test code bypasses this entirely by constructing `ImageData` directly from synthetic pixel arrays

Methods:
- `LoadImage(byte[] data)` -- decode from byte array
- `LoadImage(Stream stream)` -- decode from stream

#### `CellInfo`

Immutable readonly struct containing per-cell diagnostic data:
- `Row`, `Column` -- position in output grid
- `AverageBrightness` -- normalized luminance [0.0, 1.0]
- `CharIndex` -- index into the character ramp (after inversion)
- `Character` -- the chosen ramp character

#### `RenderResult`

Immutable result object returned from every render operation:
- `AsciiText` -- the final ASCII art string (lines separated by `\n`)
- `Width`, `Height` -- output grid dimensions
- `CellData` -- 2D array of `CellInfo` indexed as `[row, column]`
- `Timing` -- performance instrumentation (`RenderTiming`)
- `Config` -- snapshot (clone) of the config used for this render
- `RenderTimeMs` -- convenience accessor for `Timing.TotalMs`

#### `RenderTiming`

Performance instrumentation with millisecond-resolution timing for each phase:
- `TotalMs` -- wall-clock time for the entire render
- `ResizeMs` -- grid dimension computation
- `SamplingMs` -- pixel sampling and luminance calculation
- `MappingMs` -- character mapping and string assembly

## Data Flow

```
Image File (PNG/JPG/...)
    |
    v
IImageLoader.LoadImage(byte[] or Stream)
    |
    v
ImageData (width, height, RGBA byte[])
    |
    v
AsciiRenderer.Render(ImageData, RenderConfig)
    |
    +---> Phase 1: Grid Computation  --> cell dimensions, row/col counts
    |
    +---> Phase 2: Pixel Sampling    --> luminance grid [rows x cols]
    |
    +---> Phase 3: Character Mapping --> ASCII string + CellInfo[,]
    |
    v
RenderResult
    ├── AsciiText (string)
    ├── CellData  (CellInfo[,])
    ├── Timing    (RenderTiming)
    └── Config    (RenderConfig snapshot)
```

## App Layer (`AsciiRender.App`)

The App project is a WPF application following the Model-View-ViewModel (MVVM) pattern.

### MVVM Structure

```
ViewModels/
    ViewModelBase.cs       -- INotifyPropertyChanged base class with SetProperty<T>
    MainViewModel.cs       -- Primary view model (all state and commands)
    RelayCommand.cs        -- ICommand implementations (sync and async)

Services/
    WpfImageLoader.cs      -- IImageLoader implementation using WPF BitmapImage
    SettingsService.cs     -- JSON persistence to %APPDATA%/AsciiRender/settings.json

Controls/
    LearnPanel.xaml        -- Educational "How It Works" panel

Styles/
    DarkTheme.xaml         -- Dark theme resource dictionary

Converters/
    ValueConverters.cs     -- WPF value converters for data binding
```

### MainViewModel

The `MainViewModel` is the central coordination point. It manages:

**Properties (bindable):**
- `OutputColumns` (clamped 20-200), `SelectedRamp`, `InvertBrightness`
- `OriginalImageSource` (WPF BitmapImage for preview)
- `AsciiOutput` (rendered text)
- `StatusText`, `RenderTimeText`, `ImageDimensionsText`, `OutputSizeText`
- `IsLearnPanelVisible`, `SelectedCellInfo`, `IsRendering`

**Commands:**
- `ImportCommand` -- opens file dialog, loads image bytes, creates BitmapImage preview
- `RenderCommand` (async) -- resolves ramp preset, constructs `RenderConfig`, calls `IRenderService.Render` on a background thread
- `ExportCommand` -- saves ASCII output to a `.txt` file via save dialog
- `CopyCommand` -- copies ASCII output to the system clipboard
- `ToggleLearnPanelCommand` -- toggles Learn panel visibility

**Cell Inspector:**
- `InspectCellAtIndex(int charIndex)` -- maps a flat character index in `AsciiOutput` to a `CellInfo` from the last `RenderResult` and updates `SelectedCellInfo`

### WpfImageLoader

Implements `IImageLoader` using WPF's imaging pipeline:
1. Creates a `BitmapImage` from the encoded byte data or stream
2. Converts to `Bgra32` pixel format if necessary using `FormatConvertedBitmap`
3. Extracts raw pixel bytes and swaps from BGRA to RGBA order
4. Returns a new `ImageData` instance

### SettingsService

Persists user preferences as JSON to `%APPDATA%/AsciiRender/settings.json`:
- Output columns, selected ramp name, invert brightness, last file path, learn panel visibility
- Gracefully handles missing or corrupt settings files by returning defaults
- Silently ignores write failures (e.g., permission issues)

The `UserSettings` data class is serialized with `System.Text.Json` using camelCase property names.

## Design Principles

### Core Has No UI Dependencies

`AsciiRender.Core` targets `net8.0` (not `net8.0-windows`) and contains no references to WPF, System.Drawing, or any GUI framework. This enables:
- Running tests on Linux CI (where WPF is unavailable)
- Future portability to other UI frameworks (Avalonia, MAUI, console)
- Clean separation of algorithm logic from presentation

### Deterministic Rendering

Given the same `ImageData` and `RenderConfig`, the renderer always produces byte-identical output. This is validated by the determinism test (5 consecutive runs compared) and is foundational to the golden test strategy.

### Immutable Results

`RenderResult`, `CellInfo`, and `RenderTiming` are effectively immutable once created. The `RenderConfig` stored in the result is a clone (snapshot) taken at the start of rendering, so mutations to the caller's config object after the render call do not retroactively affect the result.

### Config Snapshotting

`AsciiRenderer.Render` calls `config.Clone()` before reading any configuration values. This prevents race conditions if the caller mutates the config from another thread during rendering, and ensures the `RenderResult.Config` accurately reflects the settings that produced the output.

### IImageLoader Abstraction

The `IImageLoader` interface decouples image decoding from the rendering algorithm. The WPF-based implementation (`WpfImageLoader`) uses `BitmapImage` which is only available on Windows. By abstracting this behind an interface:
- The Core library remains platform-independent
- Tests construct `ImageData` directly from synthetic pixel arrays without needing WPF
- Future implementations could use SkiaSharp, ImageSharp, or other cross-platform libraries
