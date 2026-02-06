# ASCII Art Renderer

A Windows desktop application that converts images into ASCII art, teaching you how the rendering works under the hood.

Built with .NET 8 and WPF. Inspired by Alex Harri's "ASCII characters are not pixels" article.

## Features (Round 1)
- Import PNG/JPG images
- Side-by-side preview (original + ASCII output)
- Adjustable output width (20-200 columns)
- Multiple character ramp presets (Standard, Detailed, Blocks, Simple)
- Brightness inversion
- Export as .txt or copy to clipboard
- **Learning UX**: Built-in "Learn" panel explaining every step of the rendering
- **Cell Inspector**: Hover/click any character to see its sampled brightness and mapping
- Settings persistence

## Quick Start
```
dotnet build
dotnet run --project src/AsciiRender.App
```

## Self-Contained Publish (Windows)
```
dotnet publish src/AsciiRender.App -c Release -r win-x64 --self-contained -o publish/
```

## Run Tests
```
dotnet test
```

## Project Structure
```
src/AsciiRender.Core/   - Algorithm library (no UI dependencies)
src/AsciiRender.App/    - WPF application (MVVM)
tests/AsciiRender.Tests/ - Unit + golden tests
docs/                    - Documentation
assets/                  - Test images and golden references
```

## Rendering Method (Round 1)
The baseline renderer uses a density ramp approach:
1. Divide the image into a grid of character cells
2. For each cell, compute average luminance (Rec. 601: L = 0.299R + 0.587G + 0.114B)
3. Map luminance to a character from the ramp string
4. Aspect ratio correction compensates for characters being taller than wide

Future rounds will implement the Harri method (glyph shape vectors, 6D matching, contrast enhancement).

## License
See LICENSE file.
