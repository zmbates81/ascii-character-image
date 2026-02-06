namespace AsciiRender.Core;

/// <summary>
/// Performance instrumentation data for each phase of the ASCII rendering pipeline.
/// All durations are expressed in milliseconds.
/// </summary>
public class RenderTiming
{
    /// <summary>
    /// Total wall-clock time for the entire render operation, in milliseconds.
    /// This should approximately equal the sum of the individual phase timings plus
    /// any overhead not captured by the per-phase measurements.
    /// </summary>
    public double TotalMs { get; set; }

    /// <summary>
    /// Time spent computing the output grid dimensions and preparing the cell layout,
    /// in milliseconds.
    /// </summary>
    public double ResizeMs { get; set; }

    /// <summary>
    /// Time spent sampling pixel data from the source image and computing average
    /// luminance for each cell, in milliseconds.
    /// </summary>
    public double SamplingMs { get; set; }

    /// <summary>
    /// Time spent mapping luminance values to characters and assembling the final
    /// ASCII string output, in milliseconds.
    /// </summary>
    public double MappingMs { get; set; }

    /// <inheritdoc />
    public override string ToString() =>
        $"Total={TotalMs:F2}ms (Resize={ResizeMs:F2}ms, Sampling={SamplingMs:F2}ms, Mapping={MappingMs:F2}ms)";
}
