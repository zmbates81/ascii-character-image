# Architecture Decision Log

This document records significant technical decisions made during development of the ASCII Art Renderer, along with the context and rationale for each.

---

## 2026-02-06: Stack Choice -- .NET 8 + WPF

**Context**: We needed a technology stack for building a Windows desktop application that converts images to ASCII art with a rich UI including side-by-side previews, interactive controls, and an educational panel.

**Decision**: Use .NET 8 with WPF (Windows Presentation Foundation).

**Rationale**:
- .NET 8 is a Long-Term Support (LTS) release with strong performance and tooling
- WPF provides a mature, native Windows UX with powerful data binding and the MVVM pattern
- C# offers strong static typing, nullable reference types, and excellent IDE support
- WPF's built-in `BitmapImage` and `FormatConvertedBitmap` provide robust image decoding for PNG, JPEG, BMP, GIF, and TIFF without third-party dependencies
- The target audience is Windows users; cross-platform UI was not a Round 1 requirement

**Tradeoffs**: WPF is Windows-only. If cross-platform desktop support is needed in the future, the Core library is already portable and could be paired with Avalonia or MAUI.

---

## 2026-02-06: Core/App Project Separation

**Context**: The rendering algorithm needs to be thoroughly tested, and WPF-based code cannot run on Linux CI environments.

**Decision**: Separate the solution into two main projects: `AsciiRender.Core` (algorithm library targeting `net8.0`) and `AsciiRender.App` (WPF application targeting `net8.0-windows`). Tests depend only on Core.

**Rationale**:
- Core targets plain `net8.0` with no Windows-specific dependencies, enabling tests to run on any platform
- Clean dependency direction: App depends on Core, never the reverse
- The algorithm can be reused in other contexts (console tool, web API, different UI framework) without pulling in WPF
- Testability is maximized: all rendering logic can be tested with synthetic `ImageData` arrays, no image files or UI infrastructure needed

**Tradeoffs**: Slightly more project ceremony than a single-project solution. The benefit in testability and portability outweighs this cost.

---

## 2026-02-06: IImageLoader Abstraction

**Context**: WPF's `BitmapImage` class is used to decode PNG/JPEG files into pixel data, but it is only available on Windows and requires WPF infrastructure. Tests need to run on Linux CI and should not depend on actual image files.

**Decision**: Define an `IImageLoader` interface in Core that abstracts image decoding. Implement it in the App project as `WpfImageLoader`. The `AsciiRenderer` accepts an optional `IImageLoader` via its constructor.

**Rationale**:
- Decouples the rendering algorithm from the image decoding mechanism
- Tests construct `ImageData` directly from synthetic pixel arrays via `TestImageHelper`, bypassing `IImageLoader` entirely
- The renderer's `Render(ImageData, RenderConfig)` overload requires no loader, making it the primary entry point for testing
- Future implementations could use SkiaSharp, ImageSharp, or other cross-platform image libraries without changing Core

**Tradeoffs**: An extra interface and constructor overload. The complexity is minimal and the decoupling benefit is significant.

---

## 2026-02-06: ImageData with Raw RGBA Pixels

**Context**: We need a platform-independent representation of image pixel data that the rendering algorithm can process.

**Decision**: Use a simple `ImageData` class containing `Width`, `Height`, and a `byte[]` of raw RGBA pixels (4 bytes per pixel, row-major order).

**Rationale**:
- No dependency on `System.Drawing`, `System.Windows.Media`, or any platform-specific imaging library
- Simple and efficient: direct array access with computed offsets, no virtual dispatch per pixel
- Easy to construct in tests: just fill a byte array with known values
- RGBA format is universal and maps directly to how image data is typically stored

**Tradeoffs**: The caller (or `IImageLoader`) must handle format conversion (e.g., BGRA to RGBA). `WpfImageLoader` performs this swap explicitly. The simplicity of the Core representation is worth this one-time conversion cost.

---

## 2026-02-06: Golden Test Strategy

**Context**: We need to detect unintentional changes to the rendering algorithm's output while allowing intentional changes to be validated and committed.

**Decision**: Use golden (reference) tests that render known synthetic images with a fixed configuration and compare the output character-for-character against stored text files in `assets/goldens/`.

**Rationale**:
- Synthetic test images (solid colors, gradients, checkerboards) are generated programmatically via `TestImageHelper`, ensuring perfect reproducibility across platforms and over time
- No dependency on external photo files that could have format or metadata variations
- Golden files are human-readable plain text, easy to review in diffs
- A skipped `UpdateGoldens` test provides a one-command workflow for regenerating reference files after intentional changes
- Four scenarios cover key rendering behaviors: uniform brightness, gradient progression, pattern fidelity, and edge interactions

**Tradeoffs**: Golden tests are brittle by design -- any rendering change breaks them. This is intentional: it forces explicit review of output changes. The `UpdateGoldens` workflow makes regeneration straightforward.

---

## 2026-02-06: Rec. 601 Luminance Formula

**Context**: The renderer needs to compute perceived brightness from RGB pixel values to map image regions to characters.

**Decision**: Use the ITU-R BT.601 (Rec. 601) luma formula: `L = 0.299R + 0.587G + 0.114B`, normalized to [0.0, 1.0].

**Rationale**:
- Industry standard formula used widely in image processing, video encoding, and color science
- Models human visual perception: green contributes most to perceived brightness (0.587), followed by red (0.299), then blue (0.114)
- Used in the original reference article and in most ASCII art implementations
- Simple and fast: three multiply-adds per pixel with no transcendental functions

**Tradeoffs**: Rec. 709 coefficients (0.2126, 0.7152, 0.0722) are technically more accurate for sRGB displays, but the visual difference is negligible for ASCII art and Rec. 601 is the more widely recognized standard in this domain.

---

## 2026-02-06: Aspect Ratio Correction Default 0.5

**Context**: Monospaced font characters are typically about twice as tall as they are wide. Without correction, ASCII art output appears vertically stretched compared to the original image.

**Decision**: Default `AspectRatioCorrection` to 0.5, meaning each character cell samples a region that is twice as tall as it is wide in the source image.

**Rationale**:
- A typical monospaced character (e.g., Consolas at any size) has a width-to-height ratio of approximately 0.5 (the character is about half as wide as it is tall)
- With correction = 0.5: `cellHeight = cellWidth / 0.5 = 2 * cellWidth`, so each cell covers more vertical pixels, producing fewer rows and a proportionally correct output
- The value is configurable in `RenderConfig` for users with unusual font metrics

**Tradeoffs**: The "correct" ratio depends on the specific font and display settings. 0.5 works well for common monospaced fonts (Consolas, Courier New, Cascadia Code). Users with atypical setups may need to adjust.

---

## 2026-02-06: Dark Theme

**Context**: ASCII art relies on the visual density of characters against a background. The choice of background color significantly affects readability and aesthetic quality.

**Decision**: Use a dark theme as the default and only theme for the application.

**Rationale**:
- ASCII art looks best on dark backgrounds, where denser characters (like `@`, `#`, `%`) appear visually brighter and lighter characters (like `.`, `:`) recede naturally
- Dark backgrounds reduce eye strain during extended use
- A single well-designed theme is better than two mediocre themes; dark was chosen because it optimizes for the primary use case
- The Learn panel, status bar, and all UI elements are styled consistently with the dark theme

**Tradeoffs**: Users who prefer light themes do not have an option in Round 1. A light theme could be added in the future if requested, though the invert brightness toggle partially addresses this by allowing users to swap the character mapping.
