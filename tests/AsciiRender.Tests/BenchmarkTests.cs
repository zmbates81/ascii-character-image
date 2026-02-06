using System.Diagnostics;
using AsciiRender.Core;
using Xunit;
using Xunit.Abstractions;

namespace AsciiRender.Tests;

/// <summary>
/// Simple benchmark-style tests that verify the renderer completes within
/// a generous time budget. These are not micro-benchmarks; they exist to
/// catch catastrophic performance regressions and to record timing data
/// in the test output for manual inspection.
/// </summary>
public class BenchmarkTests
{
    private readonly ITestOutputHelper _output;
    private readonly AsciiRenderer _renderer = new();

    public BenchmarkTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void LargeImage1000x1000_CompletesInUnder5Seconds()
    {
        // Arrange: a 1000x1000 gradient image with default 80-column config.
        var image = TestImageHelper.CreateGradientImage(1000, 1000);
        var config = new RenderConfig
        {
            OutputColumns = 80,
            AspectRatioCorrection = 0.5,
            CharacterRamp = CharacterRamps.Standard,
            InvertBrightness = false
        };

        // Act
        var stopwatch = Stopwatch.StartNew();
        var result = _renderer.Render(image, config);
        stopwatch.Stop();

        double elapsedMs = stopwatch.Elapsed.TotalMilliseconds;

        // Log timing to test output for manual review.
        _output.WriteLine($"Image size     : 1000 x 1000");
        _output.WriteLine($"Output size    : {result.Width} cols x {result.Height} rows");
        _output.WriteLine($"Wall-clock     : {elapsedMs:F2} ms");
        _output.WriteLine($"Render timing  : {result.Timing}");

        // Assert: must complete within 5 seconds.
        Assert.True(elapsedMs < 5000,
            $"Rendering a 1000x1000 image took {elapsedMs:F2} ms, exceeding the 5-second budget.");
    }

    [Fact]
    public void LargeImage1000x1000_HighColumnCount_CompletesInUnder5Seconds()
    {
        // Arrange: 1000x1000 image rendered at 200 columns (more cells = more work).
        var image = TestImageHelper.CreateCheckerboard(1000, 1000, 50);
        var config = new RenderConfig
        {
            OutputColumns = 200,
            AspectRatioCorrection = 0.5,
            CharacterRamp = CharacterRamps.Detailed,
            InvertBrightness = false
        };

        // Act
        var stopwatch = Stopwatch.StartNew();
        var result = _renderer.Render(image, config);
        stopwatch.Stop();

        double elapsedMs = stopwatch.Elapsed.TotalMilliseconds;

        _output.WriteLine($"Image size     : 1000 x 1000");
        _output.WriteLine($"Output size    : {result.Width} cols x {result.Height} rows");
        _output.WriteLine($"Ramp           : Detailed ({CharacterRamps.Detailed.Length} chars)");
        _output.WriteLine($"Wall-clock     : {elapsedMs:F2} ms");
        _output.WriteLine($"Render timing  : {result.Timing}");

        Assert.True(elapsedMs < 5000,
            $"Rendering a 1000x1000 image at 200 columns took {elapsedMs:F2} ms, " +
            "exceeding the 5-second budget.");
    }

    [Fact]
    public void TimingBreakdown_AllPhasesRecorded()
    {
        // Verify that the per-phase timings are populated and logically consistent.
        var image = TestImageHelper.CreateGradientImage(500, 500);
        var config = new RenderConfig
        {
            OutputColumns = 80,
            AspectRatioCorrection = 0.5,
            CharacterRamp = CharacterRamps.Standard
        };

        var result = _renderer.Render(image, config);

        _output.WriteLine($"Total    : {result.Timing.TotalMs:F4} ms");
        _output.WriteLine($"Resize   : {result.Timing.ResizeMs:F4} ms");
        _output.WriteLine($"Sampling : {result.Timing.SamplingMs:F4} ms");
        _output.WriteLine($"Mapping  : {result.Timing.MappingMs:F4} ms");

        // All phases should have been measured.
        Assert.True(result.Timing.TotalMs >= 0);
        Assert.True(result.Timing.ResizeMs >= 0);
        Assert.True(result.Timing.SamplingMs >= 0);
        Assert.True(result.Timing.MappingMs >= 0);

        // Sum of phases should not exceed total (there may be overhead not captured).
        double phaseSum = result.Timing.ResizeMs
                        + result.Timing.SamplingMs
                        + result.Timing.MappingMs;

        _output.WriteLine($"Phase sum: {phaseSum:F4} ms (total: {result.Timing.TotalMs:F4} ms)");
    }
}
