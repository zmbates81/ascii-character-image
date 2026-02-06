namespace AsciiRender.Core;

/// <summary>
/// The complete result of an ASCII rendering operation, including the rendered text,
/// per-cell diagnostic data, and performance timing information.
/// </summary>
public class RenderResult
{
    /// <summary>
    /// The final ASCII art as a single string with lines separated by <c>\n</c>.
    /// </summary>
    public string AsciiText { get; }

    /// <summary>
    /// The number of character columns (width) in the rendered output.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// The number of character rows (height) in the rendered output.
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// A two-dimensional array of <see cref="CellInfo"/> values providing per-cell
    /// diagnostic information. Indexed as <c>CellData[row, column]</c>.
    /// </summary>
    public CellInfo[,] CellData { get; }

    /// <summary>
    /// Performance timing breakdown for the rendering operation.
    /// </summary>
    public RenderTiming Timing { get; }

    /// <summary>
    /// The configuration that was used to produce this result. This is a snapshot
    /// (clone) of the config at the time of rendering, so subsequent mutations to
    /// the original config object will not affect this value.
    /// </summary>
    public RenderConfig Config { get; }

    /// <summary>
    /// Total render time in milliseconds. Convenience accessor equivalent to
    /// <c>Timing.TotalMs</c>.
    /// </summary>
    public double RenderTimeMs => Timing.TotalMs;

    /// <summary>
    /// Initializes a new <see cref="RenderResult"/>.
    /// </summary>
    /// <param name="asciiText">The rendered ASCII art string.</param>
    /// <param name="width">The number of output columns.</param>
    /// <param name="height">The number of output rows.</param>
    /// <param name="cellData">Per-cell diagnostic data.</param>
    /// <param name="timing">Performance timing data.</param>
    /// <param name="config">The render configuration used.</param>
    public RenderResult(
        string asciiText,
        int width,
        int height,
        CellInfo[,] cellData,
        RenderTiming timing,
        RenderConfig config)
    {
        AsciiText = asciiText ?? throw new ArgumentNullException(nameof(asciiText));
        Width = width;
        Height = height;
        CellData = cellData ?? throw new ArgumentNullException(nameof(cellData));
        Timing = timing ?? throw new ArgumentNullException(nameof(timing));
        Config = config ?? throw new ArgumentNullException(nameof(config));
    }
}
