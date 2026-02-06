using AsciiRender.Core;
using Xunit;

namespace AsciiRender.Tests;

/// <summary>
/// Tests for <see cref="RenderConfig"/> defaults, validation, cloning, and
/// the <see cref="CharacterRamps"/> preset catalogue.
/// </summary>
public class RenderConfigTests
{
    // -------------------------------------------------------------------
    //  Default values
    // -------------------------------------------------------------------

    [Fact]
    public void DefaultConfig_OutputColumnsIsPositive()
    {
        var config = new RenderConfig();
        Assert.True(config.OutputColumns > 0,
            "Default OutputColumns must be positive.");
    }

    [Fact]
    public void DefaultConfig_AspectRatioCorrectionIsPositive()
    {
        var config = new RenderConfig();
        Assert.True(config.AspectRatioCorrection > 0.0,
            "Default AspectRatioCorrection must be positive.");
    }

    [Fact]
    public void DefaultConfig_CharacterRampIsNonEmpty()
    {
        var config = new RenderConfig();
        Assert.False(string.IsNullOrEmpty(config.CharacterRamp),
            "Default CharacterRamp must not be null or empty.");
    }

    [Fact]
    public void DefaultConfig_InvertBrightnessIsFalse()
    {
        var config = new RenderConfig();
        Assert.False(config.InvertBrightness,
            "Default InvertBrightness should be false.");
    }

    [Fact]
    public void DefaultConfig_PassesValidation()
    {
        var config = new RenderConfig();
        var exception = Record.Exception(() => config.Validate());
        Assert.Null(exception);
    }

    // -------------------------------------------------------------------
    //  Validation
    // -------------------------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-999)]
    public void Validate_ThrowsOnInvalidOutputColumns(int columns)
    {
        var config = new RenderConfig { OutputColumns = columns };
        Assert.Throws<ArgumentException>(() => config.Validate());
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.1)]
    [InlineData(-1.0)]
    public void Validate_ThrowsOnInvalidAspectRatioCorrection(double aspect)
    {
        var config = new RenderConfig { AspectRatioCorrection = aspect };
        Assert.Throws<ArgumentException>(() => config.Validate());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_ThrowsOnNullOrEmptyCharacterRamp(string? ramp)
    {
        var config = new RenderConfig { CharacterRamp = ramp! };
        Assert.Throws<ArgumentException>(() => config.Validate());
    }

    [Fact]
    public void Validate_AcceptsValidConfig()
    {
        var config = new RenderConfig
        {
            OutputColumns = 120,
            AspectRatioCorrection = 0.45,
            CharacterRamp = CharacterRamps.Detailed,
            InvertBrightness = true
        };
        var exception = Record.Exception(() => config.Validate());
        Assert.Null(exception);
    }

    // -------------------------------------------------------------------
    //  Clone
    // -------------------------------------------------------------------

    [Fact]
    public void Clone_CreatesIndependentCopy()
    {
        var original = new RenderConfig
        {
            OutputColumns = 120,
            AspectRatioCorrection = 0.45,
            CharacterRamp = CharacterRamps.Detailed,
            InvertBrightness = true
        };

        var clone = original.Clone();

        // Values match.
        Assert.Equal(original.OutputColumns, clone.OutputColumns);
        Assert.Equal(original.AspectRatioCorrection, clone.AspectRatioCorrection);
        Assert.Equal(original.CharacterRamp, clone.CharacterRamp);
        Assert.Equal(original.InvertBrightness, clone.InvertBrightness);

        // Mutation of original does not affect clone.
        original.OutputColumns = 999;
        original.InvertBrightness = false;
        Assert.Equal(120, clone.OutputColumns);
        Assert.True(clone.InvertBrightness);
    }

    // -------------------------------------------------------------------
    //  Character ramp presets
    // -------------------------------------------------------------------

    [Fact]
    public void CharacterRampPresets_ContainExpectedNames()
    {
        var presets = CharacterRamps.GetAllPresets();

        Assert.True(presets.Count >= 4,
            "There should be at least 4 built-in ramp presets.");

        Assert.True(presets.ContainsKey("Standard"));
        Assert.True(presets.ContainsKey("Detailed"));
        Assert.True(presets.ContainsKey("Blocks"));
        Assert.True(presets.ContainsKey("Simple"));
    }

    [Fact]
    public void CharacterRampPresets_AllNonEmpty()
    {
        var presets = CharacterRamps.GetAllPresets();
        foreach (var (name, ramp) in presets)
        {
            Assert.False(string.IsNullOrEmpty(ramp),
                $"Preset '{name}' must not be null or empty.");
            Assert.True(ramp.Length >= 2,
                $"Preset '{name}' should have at least 2 characters for meaningful rendering.");
        }
    }

    [Theory]
    [InlineData("Standard")]
    [InlineData("standard")]
    [InlineData("STANDARD")]
    public void TryGetPreset_IsCaseInsensitive(string name)
    {
        bool found = CharacterRamps.TryGetPreset(name, out string? ramp);
        Assert.True(found);
        Assert.Equal(CharacterRamps.Standard, ramp);
    }

    [Fact]
    public void TryGetPreset_ReturnsFalseForUnknownName()
    {
        bool found = CharacterRamps.TryGetPreset("NonExistent", out string? ramp);
        Assert.False(found);
        Assert.Null(ramp);
    }

    [Fact]
    public void TryGetPreset_ReturnsFalseForNull()
    {
        bool found = CharacterRamps.TryGetPreset(null!, out string? ramp);
        Assert.False(found);
        Assert.Null(ramp);
    }

    [Fact]
    public void StandardRamp_StartsWithSpaceEndsWithAt()
    {
        // The standard ramp should go from darkest (space) to brightest (@).
        Assert.Equal(' ', CharacterRamps.Standard[0]);
        Assert.Equal('@', CharacterRamps.Standard[^1]);
    }
}
