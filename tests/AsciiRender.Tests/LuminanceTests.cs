using AsciiRender.Core;
using Xunit;

namespace AsciiRender.Tests;

/// <summary>
/// Tests for the <see cref="ImageData.GetLuminance"/> method which computes
/// perceived brightness using the Rec. 601 luma formula:
/// L = (0.299 R + 0.587 G + 0.114 B) / 255.
/// All assertions use 4-decimal-place tolerance.
/// </summary>
public class LuminanceTests
{
    private const int Precision = 4;

    /// <summary>
    /// Creates a 1x1 image with the given RGB values and returns its luminance.
    /// </summary>
    private static double LuminanceOf(byte r, byte g, byte b)
    {
        var pixels = new byte[] { r, g, b, 255 };
        var image = new ImageData(1, 1, pixels);
        return image.GetLuminance(0, 0);
    }

    // -------------------------------------------------------------------
    //  Pure colours
    // -------------------------------------------------------------------

    [Fact]
    public void PureWhite_ReturnsOne()
    {
        double lum = LuminanceOf(255, 255, 255);
        Assert.Equal(1.0, lum, Precision);
    }

    [Fact]
    public void PureBlack_ReturnsZero()
    {
        double lum = LuminanceOf(0, 0, 0);
        Assert.Equal(0.0, lum, Precision);
    }

    [Fact]
    public void PureRed_ReturnsApprox0299()
    {
        double lum = LuminanceOf(255, 0, 0);
        Assert.Equal(0.299, lum, Precision);
    }

    [Fact]
    public void PureGreen_ReturnsApprox0587()
    {
        double lum = LuminanceOf(0, 255, 0);
        Assert.Equal(0.587, lum, Precision);
    }

    [Fact]
    public void PureBlue_ReturnsApprox0114()
    {
        double lum = LuminanceOf(0, 0, 255);
        Assert.Equal(0.114, lum, Precision);
    }

    [Fact]
    public void MidGray128_ReturnsApprox0502()
    {
        // 128/255 = 0.50196...
        double lum = LuminanceOf(128, 128, 128);
        Assert.Equal(0.5020, lum, Precision);
    }

    // -------------------------------------------------------------------
    //  Theory: parameterised luminance checks
    // -------------------------------------------------------------------

    [Theory]
    [InlineData(255, 255, 255, 1.0)]
    [InlineData(0, 0, 0, 0.0)]
    [InlineData(255, 0, 0, 0.2990)]
    [InlineData(0, 255, 0, 0.5870)]
    [InlineData(0, 0, 255, 0.1140)]
    [InlineData(128, 128, 128, 0.5020)]
    public void GetLuminance_ReturnsExpectedValue(
        int r, int g, int b, double expectedLuminance)
    {
        double lum = LuminanceOf((byte)r, (byte)g, (byte)b);
        Assert.Equal(expectedLuminance, lum, Precision);
    }

    // -------------------------------------------------------------------
    //  Boundary and supplementary checks
    // -------------------------------------------------------------------

    [Fact]
    public void Luminance_IsAlwaysBetweenZeroAndOne()
    {
        // Spot-check a range of colours.
        var testValues = new (byte R, byte G, byte B)[]
        {
            (0, 0, 0), (255, 255, 255), (128, 128, 128),
            (255, 0, 0), (0, 255, 0), (0, 0, 255),
            (1, 1, 1), (254, 254, 254),
            (123, 45, 67), (200, 100, 50),
        };

        foreach (var (r, g, b) in testValues)
        {
            double lum = LuminanceOf(r, g, b);
            Assert.InRange(lum, 0.0, 1.0);
        }
    }

    [Fact]
    public void Luminance_GreenContributionIsDominant()
    {
        // Green channel has the largest Rec. 601 coefficient (0.587).
        double lumRed = LuminanceOf(255, 0, 0);
        double lumGreen = LuminanceOf(0, 255, 0);
        double lumBlue = LuminanceOf(0, 0, 255);

        Assert.True(lumGreen > lumRed, "Green luminance should exceed red.");
        Assert.True(lumGreen > lumBlue, "Green luminance should exceed blue.");
        Assert.True(lumRed > lumBlue, "Red luminance should exceed blue.");
    }

    [Fact]
    public void Luminance_SumsToOneForWhite()
    {
        // (0.299*255 + 0.587*255 + 0.114*255) / 255 = 1.0 exactly.
        double lumR = LuminanceOf(255, 0, 0);
        double lumG = LuminanceOf(0, 255, 0);
        double lumB = LuminanceOf(0, 0, 255);

        Assert.Equal(1.0, lumR + lumG + lumB, Precision);
    }

    [Fact]
    public void Luminance_AlphaChannelIsIgnored()
    {
        // Two pixels: same RGB, different alpha. Luminance must be identical.
        var pixels1 = new byte[] { 100, 150, 200, 255 };
        var pixels2 = new byte[] { 100, 150, 200, 0 };

        var img1 = new ImageData(1, 1, pixels1);
        var img2 = new ImageData(1, 1, pixels2);

        Assert.Equal(img1.GetLuminance(0, 0), img2.GetLuminance(0, 0), Precision);
    }
}
