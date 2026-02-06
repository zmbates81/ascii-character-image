using System.Diagnostics;
using System.Text;

namespace AsciiRender.Core;

/// <summary>
/// Default implementation of <see cref="IRenderService"/> that converts images into
/// ASCII art using a density-based character ramp algorithm.
/// <para>
/// <b>Algorithm (Round 1 - Baseline Density Ramp):</b>
/// <list type="number">
///   <item>Compute cell dimensions from the desired output column count and aspect ratio correction.</item>
///   <item>For each cell, sample all source pixels within the cell region and compute average luminance.</item>
///   <item>Map the luminance to a character from the configured ramp string.</item>
///   <item>Assemble the output string with consistent <c>\n</c> line endings.</item>
/// </list>
/// </para>
/// </summary>
public class AsciiRenderer : IRenderService
{
    private readonly IImageLoader? _imageLoader;

    /// <summary>
    /// Initializes a new <see cref="AsciiRenderer"/> with no image loader.
    /// Only the <see cref="Render(ImageData, RenderConfig)"/> overload will be available;
    /// calling the byte[] or Stream overloads will throw <see cref="InvalidOperationException"/>.
    /// </summary>
    public AsciiRenderer()
    {
        _imageLoader = null;
    }

    /// <summary>
    /// Initializes a new <see cref="AsciiRenderer"/> with the specified image loader,
    /// enabling all render overloads.
    /// </summary>
    /// <param name="imageLoader">
    /// The platform-specific image loader used to decode encoded image data.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="imageLoader"/> is <c>null</c>.
    /// </exception>
    public AsciiRenderer(IImageLoader imageLoader)
    {
        _imageLoader = imageLoader ?? throw new ArgumentNullException(nameof(imageLoader));
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Thrown when no <see cref="IImageLoader"/> was provided to the constructor.
    /// </exception>
    public RenderResult Render(byte[] imageData, RenderConfig config)
    {
        ArgumentNullException.ThrowIfNull(imageData);
        ArgumentNullException.ThrowIfNull(config);

        if (_imageLoader is null)
            throw new InvalidOperationException(
                "Cannot render from encoded byte data: no IImageLoader was provided. " +
                "Either supply an IImageLoader in the constructor or use the Render(ImageData, RenderConfig) overload.");

        ImageData image = _imageLoader.LoadImage(imageData);
        return Render(image, config);
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Thrown when no <see cref="IImageLoader"/> was provided to the constructor.
    /// </exception>
    public RenderResult Render(Stream imageStream, RenderConfig config)
    {
        ArgumentNullException.ThrowIfNull(imageStream);
        ArgumentNullException.ThrowIfNull(config);

        if (_imageLoader is null)
            throw new InvalidOperationException(
                "Cannot render from a stream: no IImageLoader was provided. " +
                "Either supply an IImageLoader in the constructor or use the Render(ImageData, RenderConfig) overload.");

        ImageData image = _imageLoader.LoadImage(imageStream);
        return Render(image, config);
    }

    /// <inheritdoc />
    public RenderResult Render(ImageData image, RenderConfig config)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(config);

        config.Validate();

        // Snapshot the config so mutations after the call don't affect the result.
        RenderConfig configSnapshot = config.Clone();
        string ramp = configSnapshot.CharacterRamp;
        int rampLength = ramp.Length;

        var timing = new RenderTiming();
        var totalStopwatch = Stopwatch.StartNew();

        // --- Phase 1: Compute grid dimensions ---
        var resizeStopwatch = Stopwatch.StartNew();

        int outputColumns = configSnapshot.OutputColumns;

        // Clamp columns to image width so we never have cells narrower than 1 pixel.
        if (outputColumns > image.Width)
            outputColumns = image.Width;

        double cellWidth = (double)image.Width / outputColumns;
        double cellHeight = cellWidth / configSnapshot.AspectRatioCorrection;

        int outputRows = Math.Max(1, (int)Math.Round(image.Height / cellHeight));

        // Recompute actual cell height to distribute rows evenly across the image.
        cellHeight = (double)image.Height / outputRows;

        resizeStopwatch.Stop();
        timing.ResizeMs = resizeStopwatch.Elapsed.TotalMilliseconds;

        // --- Phase 2: Sample pixels and compute luminance per cell ---
        var samplingStopwatch = Stopwatch.StartNew();

        var cellData = new CellInfo[outputRows, outputColumns];
        var luminanceGrid = new double[outputRows, outputColumns];

        for (int row = 0; row < outputRows; row++)
        {
            int yStart = (int)(row * cellHeight);
            int yEnd = (int)((row + 1) * cellHeight);

            // Clamp to image bounds.
            yStart = Math.Clamp(yStart, 0, image.Height - 1);
            yEnd = Math.Clamp(yEnd, yStart + 1, image.Height);

            for (int col = 0; col < outputColumns; col++)
            {
                int xStart = (int)(col * cellWidth);
                int xEnd = (int)((col + 1) * cellWidth);

                // Clamp to image bounds.
                xStart = Math.Clamp(xStart, 0, image.Width - 1);
                xEnd = Math.Clamp(xEnd, xStart + 1, image.Width);

                double luminanceSum = 0.0;
                int sampleCount = 0;

                for (int y = yStart; y < yEnd; y++)
                {
                    // Compute the base offset for this row to avoid repeated multiplication.
                    int rowOffset = y * image.Width;

                    for (int x = xStart; x < xEnd; x++)
                    {
                        int pixelOffset = (rowOffset + x) * ImageData.BytesPerPixel;
                        byte r = image.Pixels[pixelOffset];
                        byte g = image.Pixels[pixelOffset + 1];
                        byte b = image.Pixels[pixelOffset + 2];

                        // Rec. 601 luminance formula.
                        luminanceSum += 0.299 * r + 0.587 * g + 0.114 * b;
                        sampleCount++;
                    }
                }

                double averageLuminance = sampleCount > 0
                    ? (luminanceSum / sampleCount) / 255.0
                    : 0.0;

                // Clamp to [0, 1] to guard against floating-point drift.
                averageLuminance = Math.Clamp(averageLuminance, 0.0, 1.0);
                luminanceGrid[row, col] = averageLuminance;
            }
        }

        samplingStopwatch.Stop();
        timing.SamplingMs = samplingStopwatch.Elapsed.TotalMilliseconds;

        // --- Phase 3: Map luminance to characters and build output string ---
        var mappingStopwatch = Stopwatch.StartNew();

        // Pre-allocate: each row has outputColumns chars + 1 newline, except the last row.
        var sb = new StringBuilder(outputRows * (outputColumns + 1));

        for (int row = 0; row < outputRows; row++)
        {
            if (row > 0)
                sb.Append('\n');

            for (int col = 0; col < outputColumns; col++)
            {
                double luminance = luminanceGrid[row, col];

                // Map luminance to ramp index.
                int charIndex = (int)(luminance * (rampLength - 1));
                charIndex = Math.Clamp(charIndex, 0, rampLength - 1);

                if (configSnapshot.InvertBrightness)
                    charIndex = (rampLength - 1) - charIndex;

                char character = ramp[charIndex];
                sb.Append(character);

                cellData[row, col] = new CellInfo(
                    row: row,
                    column: col,
                    averageBrightness: luminance,
                    charIndex: charIndex,
                    character: character);
            }
        }

        string asciiText = sb.ToString();

        mappingStopwatch.Stop();
        timing.MappingMs = mappingStopwatch.Elapsed.TotalMilliseconds;

        totalStopwatch.Stop();
        timing.TotalMs = totalStopwatch.Elapsed.TotalMilliseconds;

        return new RenderResult(
            asciiText: asciiText,
            width: outputColumns,
            height: outputRows,
            cellData: cellData,
            timing: timing,
            config: configSnapshot);
    }
}
