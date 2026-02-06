# Quick Start Guide

This guide walks you through installing, launching, and using the ASCII Art Renderer application.

## System Requirements

- **Operating System**: Windows 10 (version 1809 or later) or Windows 11
- **Runtime**: .NET 8 Desktop Runtime (included in self-contained builds)
- **Display**: Any resolution; a wider display helps when rendering at high column counts
- **Disk Space**: ~60 MB for a self-contained publish, or ~5 MB if the .NET runtime is already installed

## Installation

### Option A: Self-Contained Build (Recommended)

A self-contained build bundles the .NET runtime, so you do not need to install anything separately.

1. Download or build the self-contained publish:
   ```
   dotnet publish src/AsciiRender.App -c Release -r win-x64 --self-contained -o publish/
   ```
2. Copy the contents of the `publish/` folder to a location of your choice.
3. Run `AsciiRender.App.exe` from that folder.

### Option B: Build from Source

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0).
2. Clone the repository:
   ```
   git clone <repository-url>
   cd ascii-character-image
   ```
3. Build the solution:
   ```
   dotnet build
   ```
4. Run the application:
   ```
   dotnet run --project src/AsciiRender.App
   ```

## Launching the App

When the application starts, you will see:
- A toolbar across the top with Import, Render, Export, and Copy buttons
- A side-by-side content area (left: original image preview, right: ASCII output)
- A settings panel with controls for columns, ramp selection, and inversion
- A Learn panel on the right side explaining how the renderer works
- A status bar at the bottom showing current state and cell inspector information

## Importing an Image

1. Click the **Import** button in the toolbar (or use the file menu).
2. In the file dialog, select a PNG, JPG, JPEG, BMP, GIF, or TIFF image.
3. The original image will appear in the left preview pane.
4. The status bar will display the file name and image dimensions (e.g., "Loaded: photo.jpg (1920x1080)").

### Supported Formats

| Format | Extensions        |
|--------|-------------------|
| PNG    | `.png`            |
| JPEG   | `.jpg`, `.jpeg`   |
| BMP    | `.bmp`            |
| GIF    | `.gif`            |
| TIFF   | `.tiff`, `.tif`   |

## Adjusting Settings

Before rendering, configure the output to your preference:

### Output Columns (20-200)

The **Output Columns** slider controls the horizontal resolution of the ASCII output. Each column corresponds to one character in the output.

- **Lower values** (20-40): Coarse output, suitable for small displays or thumbnails
- **Medium values** (60-100): Good balance of detail and size
- **Higher values** (120-200): High detail, requires a wide display or small font

### Character Ramp

Select one of the four built-in character ramp presets from the dropdown:

| Preset     | Characters                        | Description                          |
|------------|-----------------------------------|--------------------------------------|
| Standard   | ` .:-=+*#%@`                      | 10-character general-purpose ramp    |
| Detailed   | 70 characters (see app)           | High-fidelity smooth gradients       |
| Blocks     | ` ░▒▓█`                           | Unicode block characters (pixel art) |
| Simple     | ` .oO@`                           | Minimal 5-character ramp             |

Each ramp is ordered from darkest (space) to brightest. More characters in the ramp produce smoother brightness gradations.

### Invert Brightness

Toggle the **Invert** checkbox to swap the brightness mapping. When inverted:
- Bright image regions map to dark characters (e.g., spaces)
- Dark image regions map to dense characters (e.g., `@`)

This is useful when your display or export target has a dark background, since dense characters appear brighter on dark backgrounds.

## Rendering

1. After importing an image and configuring settings, click the **Render** button.
2. The rendering runs on a background thread, so the UI remains responsive.
3. When complete, the ASCII output appears in the right pane.
4. The status bar shows the render time, output grid dimensions, and ramp details.

## Exporting

### Save as Text File

1. Click **Export** in the toolbar.
2. Choose a location and file name in the save dialog (defaults to `<imagename>_ascii.txt`).
3. The ASCII art is saved as a plain `.txt` file with consistent `\n` line endings.

### Copy to Clipboard

1. Click **Copy** in the toolbar.
2. The entire ASCII output is placed on the system clipboard.
3. Paste into any text editor, terminal, or messaging application.

## Using the Learn Panel

The Learn panel, visible on the right side of the window, explains each step of the rendering process:

1. **What is a Character Cell?** -- How monospaced character grids work and why aspect ratio correction is needed.
2. **Resizing to Fit** -- How the output columns slider controls the grid dimensions and how row count is calculated.
3. **Measuring Brightness** -- The Rec. 601 luminance formula (L = 0.299R + 0.587G + 0.114B) and how it models human perception.
4. **The Character Ramp** -- How brightness values map to characters and what each preset offers.

Each section is collapsible. Toggle the entire Learn panel on or off using the **Learn** button in the toolbar. Your preference is saved between sessions.

## Using the Cell Inspector

The Cell Inspector lets you examine the rendering decision for any individual character:

1. Render an image so ASCII output is visible.
2. Hover your mouse over any character in the ASCII output area.
3. The status bar at the bottom displays:
   - **Cell position**: Row and column in the grid (e.g., `Cell [12,45]`)
   - **Brightness**: The average luminance of the sampled pixels (e.g., `Brightness: 73.2%`)
   - **Character**: The character chosen from the ramp (e.g., `Character: '#'`)
   - **Ramp Index**: The index into the ramp string (e.g., `Ramp Index: 7`)

This is particularly useful for understanding how different image regions map to different characters and for verifying that the brightness calculation behaves as expected.

## Troubleshooting

### Image is too large / rendering is slow

- Large images (e.g., 4000x3000) with high column counts may take longer to render. Try reducing the Output Columns to 60-80 for faster iteration.
- The renderer processes all source pixels within each cell region. Very high-resolution images produce more pixel sampling work per cell.

### No output appears after clicking Render

- Ensure you have imported an image first. The status bar should show "Loaded: ..." after a successful import.
- Check the status bar for error messages. If the render service is not initialized, the status bar will indicate this.

### Garbled or unexpected characters

- If you see boxes or question marks instead of block characters when using the **Blocks** ramp, your display font may not support Unicode block-drawing characters. Switch to the Standard, Detailed, or Simple ramp, or change the output font to one that includes Unicode Block Elements (e.g., Consolas, Cascadia Code, DejaVu Sans Mono).
- If characters appear scrambled when pasting from the clipboard, ensure the target application uses a monospaced font. Proportional fonts will misalign the ASCII art columns.

### Settings are not remembered

- Settings are saved to `%APPDATA%\AsciiRender\settings.json`. If this directory is read-only or inaccessible, settings will not persist between sessions. The application will fall back to defaults silently.
- Deleting the `settings.json` file resets all preferences to defaults.

### Application does not start

- Verify that you have the .NET 8 Desktop Runtime installed (for framework-dependent builds), or use a self-contained publish.
- On Windows 10, ensure you are running version 1809 or later.
