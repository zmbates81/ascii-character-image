using AsciiRender.Core;
using Xunit;

namespace AsciiRender.Tests;

/// <summary>
/// Golden (reference) tests that render known synthetic images with a fixed
/// configuration and compare the output character-for-character against stored
/// reference files.
/// <para>
/// Golden files live in <c>{repo}/assets/goldens/</c>. To regenerate them after
/// intentional rendering changes, run the <see cref="UpdateGoldens"/> test manually.
/// </para>
/// </summary>
public class GoldenTests
{
    private readonly AsciiRenderer _renderer = new();

    /// <summary>
    /// Fixed configuration used for all golden tests. Must never change without
    /// also regenerating the golden files.
    /// </summary>
    private static RenderConfig GoldenConfig() => new()
    {
        OutputColumns = 40,
        AspectRatioCorrection = 0.5,
        CharacterRamp = CharacterRamps.Standard,
        InvertBrightness = false
    };

    /// <summary>
    /// All golden test scenarios keyed by a short name used as the file name stem.
    /// </summary>
    private static readonly (string Name, Func<ImageData> CreateImage)[] Scenarios =
    {
        ("solid_white",       () => TestImageHelper.CreateSolidImage(100, 100, 255, 255, 255)),
        ("solid_black",       () => TestImageHelper.CreateSolidImage(100, 100, 0, 0, 0)),
        ("horizontal_gradient", () => TestImageHelper.CreateGradientImage(100, 100)),
        ("checkerboard",      () => TestImageHelper.CreateCheckerboard(100, 100, 25)),
    };

    // -------------------------------------------------------------------
    //  Path resolution
    // -------------------------------------------------------------------

    /// <summary>
    /// Walks up from the binary output directory until it finds the solution file,
    /// then returns <c>{repo}/assets/goldens</c>.
    /// </summary>
    private static string GetGoldensDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AsciiRender.sln")))
        {
            dir = dir.Parent;
        }

        if (dir == null)
            throw new InvalidOperationException(
                "Could not locate the repository root (AsciiRender.sln). " +
                "Ensure the test is run from within the repository.");

        return Path.Combine(dir.FullName, "assets", "goldens");
    }

    private static string GoldenFilePath(string scenarioName) =>
        Path.Combine(GetGoldensDirectory(), $"{scenarioName}.txt");

    // -------------------------------------------------------------------
    //  Core comparison helper
    // -------------------------------------------------------------------

    /// <summary>
    /// Renders the given image with <see cref="GoldenConfig"/> and compares the
    /// result character-for-character against the stored golden file.
    /// </summary>
    private void AssertMatchesGolden(string scenarioName, ImageData image)
    {
        string goldenPath = GoldenFilePath(scenarioName);

        Assert.True(File.Exists(goldenPath),
            $"Golden file not found: {goldenPath}. " +
            "Run the UpdateGoldens test to generate golden reference files.");

        string expected = File.ReadAllText(goldenPath);
        var result = _renderer.Render(image, GoldenConfig());

        Assert.Equal(expected, result.AsciiText);
    }

    // -------------------------------------------------------------------
    //  Individual golden tests
    // -------------------------------------------------------------------

    [Fact]
    public void SolidWhite_MatchesGolden()
    {
        var image = TestImageHelper.CreateSolidImage(100, 100, 255, 255, 255);
        AssertMatchesGolden("solid_white", image);
    }

    [Fact]
    public void SolidBlack_MatchesGolden()
    {
        var image = TestImageHelper.CreateSolidImage(100, 100, 0, 0, 0);
        AssertMatchesGolden("solid_black", image);
    }

    [Fact]
    public void HorizontalGradient_MatchesGolden()
    {
        var image = TestImageHelper.CreateGradientImage(100, 100);
        AssertMatchesGolden("horizontal_gradient", image);
    }

    [Fact]
    public void Checkerboard_MatchesGolden()
    {
        var image = TestImageHelper.CreateCheckerboard(100, 100, 25);
        AssertMatchesGolden("checkerboard", image);
    }

    // -------------------------------------------------------------------
    //  Golden file output structure validation
    // -------------------------------------------------------------------

    [Fact]
    public void GoldenOutput_HasConsistentLineLengths()
    {
        // Every golden scenario should produce lines of equal length.
        foreach (var (name, createImage) in Scenarios)
        {
            var image = createImage();
            var result = _renderer.Render(image, GoldenConfig());
            string[] lines = result.AsciiText.Split('\n');

            int expectedLength = GoldenConfig().OutputColumns;
            foreach (string line in lines)
            {
                Assert.Equal(expectedLength, line.Length);
            }
        }
    }

    // -------------------------------------------------------------------
    //  Golden regeneration (run manually)
    // -------------------------------------------------------------------

    [Fact(Skip = "Run manually to update golden files")]
    public void UpdateGoldens()
    {
        string goldensDir = GetGoldensDirectory();
        Directory.CreateDirectory(goldensDir);

        foreach (var (name, createImage) in Scenarios)
        {
            var image = createImage();
            var result = _renderer.Render(image, GoldenConfig());

            string path = Path.Combine(goldensDir, $"{name}.txt");
            File.WriteAllText(path, result.AsciiText);
        }
    }
}
