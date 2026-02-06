using AsciiRender.Core;
using Xunit;

namespace AsciiRender.Tests;

/// <summary>
/// Behavioural tests for the <see cref="AsciiRenderer"/> covering uniform images,
/// gradients, determinism, output dimensions, aspect ratio, inversion, cell data,
/// and timing metadata.
/// </summary>
public class AsciiRendererTests
{
    private readonly AsciiRenderer _renderer = new();

    private static RenderConfig DefaultConfig(int columns = 80) => new()
    {
        OutputColumns = columns,
        AspectRatioCorrection = 0.5,
        CharacterRamp = CharacterRamps.Standard,
        InvertBrightness = false
    };

    // -------------------------------------------------------------------
    //  Solid white image
    // -------------------------------------------------------------------

    [Fact]
    public void SolidWhite_AllCellsAreLastRampChar()
    {
        var image = TestImageHelper.CreateSolidImage(100, 100, 255, 255, 255);
        var config = DefaultConfig();
        var result = _renderer.Render(image, config);

        char expected = CharacterRamps.Standard[^1]; // '@'

        foreach (char c in result.AsciiText)
        {
            if (c == '\n') continue;
            Assert.Equal(expected, c);
        }
    }

    [Fact]
    public void SolidWhite_Inverted_AllCellsAreFirstRampChar()
    {
        var image = TestImageHelper.CreateSolidImage(100, 100, 255, 255, 255);
        var config = DefaultConfig();
        config.InvertBrightness = true;
        var result = _renderer.Render(image, config);

        char expected = CharacterRamps.Standard[0]; // ' '

        foreach (char c in result.AsciiText)
        {
            if (c == '\n') continue;
            Assert.Equal(expected, c);
        }
    }

    // -------------------------------------------------------------------
    //  Solid black image
    // -------------------------------------------------------------------

    [Fact]
    public void SolidBlack_AllCellsAreFirstRampChar()
    {
        var image = TestImageHelper.CreateSolidImage(100, 100, 0, 0, 0);
        var config = DefaultConfig();
        var result = _renderer.Render(image, config);

        char expected = CharacterRamps.Standard[0]; // ' ' (space)

        foreach (char c in result.AsciiText)
        {
            if (c == '\n') continue;
            Assert.Equal(expected, c);
        }
    }

    // -------------------------------------------------------------------
    //  Horizontal gradient: chars progress from dark to light
    // -------------------------------------------------------------------

    [Fact]
    public void HorizontalGradient_CharsProgressFromDarkToLight()
    {
        var image = TestImageHelper.CreateGradientImage(200, 100);
        var config = DefaultConfig(columns: 40);
        var result = _renderer.Render(image, config);

        // Check the first row: char indices should be non-decreasing
        // from left (dark) to right (bright).
        int previousIndex = -1;
        for (int col = 0; col < result.Width; col++)
        {
            int currentIndex = result.CellData[0, col].CharIndex;
            Assert.True(currentIndex >= previousIndex,
                $"Column {col}: char index {currentIndex} should be >= previous {previousIndex}.");
            previousIndex = currentIndex;
        }

        // First column should be the darkest character.
        Assert.Equal(CharacterRamps.Standard[0], result.CellData[0, 0].Character);

        // Last column should be among the brightest characters. Because the cell
        // averages multiple pixels near the right edge, it may not reach the absolute
        // maximum ramp character, but it must be in the top portion of the ramp.
        int lastColIndex = result.CellData[0, result.Width - 1].CharIndex;
        int rampMax = CharacterRamps.Standard.Length - 1;
        Assert.True(lastColIndex >= rampMax - 1,
            $"Last column char index {lastColIndex} should be near the top of the ramp (max {rampMax}).");

        // The last column must have the highest (or tied-highest) char index in the row.
        int maxIndexInRow = Enumerable.Range(0, result.Width)
            .Max(c => result.CellData[0, c].CharIndex);
        Assert.Equal(maxIndexInRow, lastColIndex);
    }

    // -------------------------------------------------------------------
    //  Determinism: identical input always yields identical output
    // -------------------------------------------------------------------

    [Fact]
    public void Determinism_SameInputProducesIdenticalOutput_Over5Runs()
    {
        var image = TestImageHelper.CreateGradientImage(100, 100);
        var config = DefaultConfig(columns: 50);

        string? baseline = null;
        for (int run = 0; run < 5; run++)
        {
            var result = _renderer.Render(image, config);
            if (baseline == null)
            {
                baseline = result.AsciiText;
            }
            else
            {
                Assert.Equal(baseline, result.AsciiText);
            }
        }
    }

    // -------------------------------------------------------------------
    //  Output dimensions: column count matches config
    // -------------------------------------------------------------------

    [Theory]
    [InlineData(40)]
    [InlineData(80)]
    [InlineData(120)]
    public void OutputDimensions_ColumnsMatchConfig(int columns)
    {
        var image = TestImageHelper.CreateSolidImage(200, 100, 128, 128, 128);
        var config = DefaultConfig(columns);
        var result = _renderer.Render(image, config);

        // Width reported by result should match requested columns.
        Assert.Equal(columns, result.Width);

        // Every line should be exactly `columns` characters wide.
        string[] lines = result.AsciiText.Split('\n');
        foreach (string line in lines)
        {
            Assert.Equal(columns, line.Length);
        }
    }

    [Fact]
    public void OutputDimensions_40Columns200x100Image_Has40Columns()
    {
        var image = TestImageHelper.CreateSolidImage(200, 100, 128, 128, 128);
        var config = DefaultConfig(columns: 40);
        var result = _renderer.Render(image, config);

        Assert.Equal(40, result.Width);

        string[] lines = result.AsciiText.Split('\n');
        Assert.All(lines, line => Assert.Equal(40, line.Length));
    }

    // -------------------------------------------------------------------
    //  Aspect ratio correction: row count reflects correction factor
    // -------------------------------------------------------------------

    [Fact]
    public void AspectRatio_RowCountAccountsForCorrection()
    {
        var image = TestImageHelper.CreateSolidImage(200, 100, 128, 128, 128);

        // Render with aspect correction of 0.5.
        var config05 = new RenderConfig
        {
            OutputColumns = 40,
            AspectRatioCorrection = 0.5,
            CharacterRamp = CharacterRamps.Standard
        };
        var result05 = _renderer.Render(image, config05);

        // Render with aspect correction of 1.0.
        var config10 = new RenderConfig
        {
            OutputColumns = 40,
            AspectRatioCorrection = 1.0,
            CharacterRamp = CharacterRamps.Standard
        };
        var result10 = _renderer.Render(image, config10);

        // With correction = 0.5, cells are taller (fewer rows).
        // With correction = 1.0, cells are normal height (more rows).
        Assert.True(result10.Height > result05.Height,
            $"Aspect 1.0 should produce more rows ({result10.Height}) " +
            $"than aspect 0.5 ({result05.Height}).");

        // The row count should match the result's Height property.
        string[] lines05 = result05.AsciiText.Split('\n');
        Assert.Equal(result05.Height, lines05.Length);

        string[] lines10 = result10.AsciiText.Split('\n');
        Assert.Equal(result10.Height, lines10.Length);
    }

    [Fact]
    public void AspectRatio_ExpectedRowCount_200x100At40Cols()
    {
        var image = TestImageHelper.CreateSolidImage(200, 100, 128, 128, 128);
        var config = DefaultConfig(columns: 40);
        // cellWidth = 200/40 = 5.0
        // cellHeight = 5.0 / 0.5 = 10.0
        // rows = Math.Round(100 / 10.0) = 10
        var result = _renderer.Render(image, config);

        Assert.Equal(10, result.Height);
    }

    // -------------------------------------------------------------------
    //  InvertBrightness produces different output
    // -------------------------------------------------------------------

    [Fact]
    public void InvertBrightness_ProducesDifferentOutput()
    {
        var image = TestImageHelper.CreateGradientImage(100, 100);

        var normalConfig = DefaultConfig(columns: 40);
        var invertedConfig = DefaultConfig(columns: 40);
        invertedConfig.InvertBrightness = true;

        var normalResult = _renderer.Render(image, normalConfig);
        var invertedResult = _renderer.Render(image, invertedConfig);

        Assert.NotEqual(normalResult.AsciiText, invertedResult.AsciiText);
    }

    [Fact]
    public void InvertBrightness_FlipsCharacterOrder()
    {
        var image = TestImageHelper.CreateGradientImage(100, 100);

        var normalConfig = DefaultConfig(columns: 40);
        var invertedConfig = DefaultConfig(columns: 40);
        invertedConfig.InvertBrightness = true;

        var normalResult = _renderer.Render(image, normalConfig);
        var invertedResult = _renderer.Render(image, invertedConfig);

        string ramp = CharacterRamps.Standard;

        // For each cell in row 0, the inverted char index should be the
        // complement of the normal char index.
        for (int col = 0; col < normalResult.Width; col++)
        {
            int normalIdx = normalResult.CellData[0, col].CharIndex;
            int invertedIdx = invertedResult.CellData[0, col].CharIndex;
            Assert.Equal(ramp.Length - 1, normalIdx + invertedIdx);
        }
    }

    // -------------------------------------------------------------------
    //  CellData dimensions and population
    // -------------------------------------------------------------------

    [Fact]
    public void CellData_HasCorrectDimensions()
    {
        var image = TestImageHelper.CreateSolidImage(200, 100, 128, 128, 128);
        var config = DefaultConfig(columns: 40);
        var result = _renderer.Render(image, config);

        Assert.Equal(result.Height, result.CellData.GetLength(0));
        Assert.Equal(result.Width, result.CellData.GetLength(1));
    }

    [Fact]
    public void CellData_RowAndColumnIndicesAreCorrect()
    {
        var image = TestImageHelper.CreateSolidImage(100, 100, 128, 128, 128);
        var config = DefaultConfig(columns: 20);
        var result = _renderer.Render(image, config);

        for (int row = 0; row < result.Height; row++)
        {
            for (int col = 0; col < result.Width; col++)
            {
                Assert.Equal(row, result.CellData[row, col].Row);
                Assert.Equal(col, result.CellData[row, col].Column);
            }
        }
    }

    [Fact]
    public void CellData_BrightnessIsInValidRange()
    {
        var image = TestImageHelper.CreateGradientImage(200, 100);
        var config = DefaultConfig(columns: 40);
        var result = _renderer.Render(image, config);

        for (int row = 0; row < result.Height; row++)
        {
            for (int col = 0; col < result.Width; col++)
            {
                double brightness = result.CellData[row, col].AverageBrightness;
                Assert.InRange(brightness, 0.0, 1.0);
            }
        }
    }

    [Fact]
    public void CellData_CharacterMatchesRampAtCharIndex()
    {
        var image = TestImageHelper.CreateGradientImage(200, 100);
        var config = DefaultConfig(columns: 40);
        var result = _renderer.Render(image, config);
        string ramp = CharacterRamps.Standard;

        for (int row = 0; row < result.Height; row++)
        {
            for (int col = 0; col < result.Width; col++)
            {
                var cell = result.CellData[row, col];
                Assert.Equal(ramp[cell.CharIndex], cell.Character);
            }
        }
    }

    // -------------------------------------------------------------------
    //  RenderTiming values are non-negative
    // -------------------------------------------------------------------

    [Fact]
    public void RenderTiming_ValuesAreNonNegative()
    {
        var image = TestImageHelper.CreateSolidImage(100, 100, 128, 128, 128);
        var config = DefaultConfig();
        var result = _renderer.Render(image, config);

        Assert.True(result.Timing.TotalMs >= 0,
            $"TotalMs should be non-negative, was {result.Timing.TotalMs}.");
        Assert.True(result.Timing.ResizeMs >= 0,
            $"ResizeMs should be non-negative, was {result.Timing.ResizeMs}.");
        Assert.True(result.Timing.SamplingMs >= 0,
            $"SamplingMs should be non-negative, was {result.Timing.SamplingMs}.");
        Assert.True(result.Timing.MappingMs >= 0,
            $"MappingMs should be non-negative, was {result.Timing.MappingMs}.");
    }

    [Fact]
    public void RenderTimeMs_EqualsTimingTotalMs()
    {
        var image = TestImageHelper.CreateSolidImage(100, 100, 128, 128, 128);
        var config = DefaultConfig();
        var result = _renderer.Render(image, config);

        Assert.Equal(result.Timing.TotalMs, result.RenderTimeMs);
    }

    // -------------------------------------------------------------------
    //  RenderResult.Config is a snapshot
    // -------------------------------------------------------------------

    [Fact]
    public void Config_IsSnapshotNotReference()
    {
        var image = TestImageHelper.CreateSolidImage(100, 100, 128, 128, 128);
        var config = DefaultConfig(columns: 60);
        var result = _renderer.Render(image, config);

        // Mutate the original config after rendering.
        config.OutputColumns = 999;
        config.InvertBrightness = true;

        // The result's config snapshot should retain the original values.
        Assert.Equal(60, result.Config.OutputColumns);
        Assert.False(result.Config.InvertBrightness);
    }

    // -------------------------------------------------------------------
    //  Edge case: columns > image width (clamped by renderer)
    // -------------------------------------------------------------------

    [Fact]
    public void ColumnsExceedingImageWidth_AreClamped()
    {
        // 50-pixel-wide image rendered at 200 columns.
        var image = TestImageHelper.CreateSolidImage(50, 50, 128, 128, 128);
        var config = DefaultConfig(columns: 200);
        var result = _renderer.Render(image, config);

        // The renderer clamps columns to image width.
        Assert.True(result.Width <= image.Width,
            $"Width {result.Width} should be <= image width {image.Width}.");
        Assert.True(result.Width >= 1);
    }

    // -------------------------------------------------------------------
    //  Edge case: 1x1 image
    // -------------------------------------------------------------------

    [Fact]
    public void Render_1x1Image_ProducesSingleCharacter()
    {
        var image = TestImageHelper.CreateSolidImage(1, 1, 128, 128, 128);
        var config = DefaultConfig(columns: 1);
        var result = _renderer.Render(image, config);

        Assert.Equal(1, result.Width);
        Assert.Equal(1, result.Height);
        Assert.Single(result.AsciiText); // exactly one character, no newlines
    }

    // -------------------------------------------------------------------
    //  Vertical gradient: rows progress from dark to light
    // -------------------------------------------------------------------

    [Fact]
    public void VerticalGradient_RowsBrightnessIncreases()
    {
        var image = TestImageHelper.CreateVerticalGradient(100, 200);
        var config = DefaultConfig(columns: 20);
        var result = _renderer.Render(image, config);

        // Check the first column: average brightness should be non-decreasing
        // from top (dark) to bottom (bright).
        double previousBrightness = -1.0;
        for (int row = 0; row < result.Height; row++)
        {
            double brightness = result.CellData[row, 0].AverageBrightness;
            Assert.True(brightness >= previousBrightness - 0.001,
                $"Row {row}: brightness {brightness:F4} should be >= previous {previousBrightness:F4}.");
            previousBrightness = brightness;
        }
    }

    // -------------------------------------------------------------------
    //  Checkerboard: alternating bright and dark cells
    // -------------------------------------------------------------------

    [Fact]
    public void Checkerboard_HasVariation()
    {
        var image = TestImageHelper.CreateCheckerboard(200, 200, 50);
        var config = DefaultConfig(columns: 40);
        var result = _renderer.Render(image, config);

        // The output should not be entirely uniform.
        var distinctChars = result.AsciiText.Replace("\n", "").Distinct().ToList();
        Assert.True(distinctChars.Count > 1,
            "Checkerboard should produce more than one distinct character.");
    }
}
