using AsciiRender.Core;
using Xunit;

namespace AsciiRender.Tests;

/// <summary>
/// Tests for the <see cref="ImageData"/> class, covering construction validation,
/// pixel access, and boundary conditions.
/// </summary>
public class ImageDataTests
{
    // -------------------------------------------------------------------
    //  GetPixel - correct RGBA value retrieval
    // -------------------------------------------------------------------

    [Fact]
    public void GetPixel_ReturnsCorrectRGBA_ForKnownPixel()
    {
        // Arrange: 2x2 image with distinct pixel colours
        var pixels = new byte[]
        {
            // Row 0
            10, 20, 30, 255,    // (0,0)
            40, 50, 60, 200,    // (1,0)
            // Row 1
            70, 80, 90, 150,    // (0,1)
            100, 110, 120, 100, // (1,1)
        };
        var image = new ImageData(2, 2, pixels);

        // Act & Assert
        var p00 = image.GetPixel(0, 0);
        Assert.Equal((byte)10, p00.R);
        Assert.Equal((byte)20, p00.G);
        Assert.Equal((byte)30, p00.B);
        Assert.Equal((byte)255, p00.A);

        var p10 = image.GetPixel(1, 0);
        Assert.Equal((byte)40, p10.R);
        Assert.Equal((byte)50, p10.G);
        Assert.Equal((byte)60, p10.B);
        Assert.Equal((byte)200, p10.A);

        var p01 = image.GetPixel(0, 1);
        Assert.Equal((byte)70, p01.R);
        Assert.Equal((byte)80, p01.G);
        Assert.Equal((byte)90, p01.B);
        Assert.Equal((byte)150, p01.A);

        var p11 = image.GetPixel(1, 1);
        Assert.Equal((byte)100, p11.R);
        Assert.Equal((byte)110, p11.G);
        Assert.Equal((byte)120, p11.B);
        Assert.Equal((byte)100, p11.A);
    }

    [Fact]
    public void GetPixel_ReturnsSameValues_AsSolidHelper()
    {
        // Verify that TestImageHelper produces consistent pixel data.
        var image = TestImageHelper.CreateSolidImage(5, 5, 42, 84, 168);
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                var (r, g, b, a) = image.GetPixel(x, y);
                Assert.Equal((byte)42, r);
                Assert.Equal((byte)84, g);
                Assert.Equal((byte)168, b);
                Assert.Equal((byte)255, a);
            }
        }
    }

    // -------------------------------------------------------------------
    //  Constructor validation
    // -------------------------------------------------------------------

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(-100, 10)]
    public void Constructor_ThrowsArgumentOutOfRange_WhenWidthInvalid(int width, int height)
    {
        var pixels = new byte[Math.Max(1, Math.Abs(width) * height * 4)];
        Assert.Throws<ArgumentOutOfRangeException>(() => new ImageData(width, height, pixels));
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(10, -1)]
    [InlineData(10, -100)]
    public void Constructor_ThrowsArgumentOutOfRange_WhenHeightInvalid(int width, int height)
    {
        var pixels = new byte[Math.Max(1, width * Math.Abs(height) * 4)];
        Assert.Throws<ArgumentOutOfRangeException>(() => new ImageData(width, height, pixels));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenPixelsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new ImageData(10, 10, null!));
    }

    [Theory]
    [InlineData(10, 10, 0)]          // empty array
    [InlineData(10, 10, 100)]        // too short
    [InlineData(10, 10, 401)]        // one byte too many
    [InlineData(5, 3, 59)]           // off by one (expected 60)
    public void Constructor_ThrowsArgumentException_WhenPixelLengthWrong(
        int width, int height, int arrayLength)
    {
        var pixels = new byte[arrayLength];
        Assert.Throws<ArgumentException>(() => new ImageData(width, height, pixels));
    }

    [Fact]
    public void Constructor_AcceptsCorrectPixelLength()
    {
        int w = 7, h = 3;
        var pixels = new byte[w * h * ImageData.BytesPerPixel];
        var image = new ImageData(w, h, pixels);

        Assert.Equal(w, image.Width);
        Assert.Equal(h, image.Height);
        Assert.Same(pixels, image.Pixels);
    }

    // -------------------------------------------------------------------
    //  Boundary pixel access (corners)
    // -------------------------------------------------------------------

    [Fact]
    public void GetPixel_TopLeftCorner_ReturnsFirstPixel()
    {
        var image = TestImageHelper.CreateGradientImage(50, 50);
        var (r, g, b, a) = image.GetPixel(0, 0);

        // Top-left of a horizontal gradient is black.
        Assert.Equal((byte)0, r);
        Assert.Equal((byte)0, g);
        Assert.Equal((byte)0, b);
        Assert.Equal((byte)255, a);
    }

    [Fact]
    public void GetPixel_TopRightCorner_ReturnsCorrectPixel()
    {
        var image = TestImageHelper.CreateGradientImage(50, 50);
        var (r, g, b, a) = image.GetPixel(49, 0);

        // Top-right of a horizontal gradient is white.
        Assert.Equal((byte)255, r);
        Assert.Equal((byte)255, g);
        Assert.Equal((byte)255, b);
        Assert.Equal((byte)255, a);
    }

    [Fact]
    public void GetPixel_BottomLeftCorner_ReturnsCorrectPixel()
    {
        var image = TestImageHelper.CreateGradientImage(50, 50);
        var (r, g, b, a) = image.GetPixel(0, 49);

        // Bottom-left of a horizontal gradient is still black (gradient is horizontal).
        Assert.Equal((byte)0, r);
        Assert.Equal((byte)0, g);
        Assert.Equal((byte)0, b);
        Assert.Equal((byte)255, a);
    }

    [Fact]
    public void GetPixel_BottomRightCorner_ReturnsCorrectPixel()
    {
        var image = TestImageHelper.CreateGradientImage(50, 50);
        var (r, g, b, a) = image.GetPixel(49, 49);

        // Bottom-right of a horizontal gradient is white.
        Assert.Equal((byte)255, r);
        Assert.Equal((byte)255, g);
        Assert.Equal((byte)255, b);
        Assert.Equal((byte)255, a);
    }

    // -------------------------------------------------------------------
    //  Out-of-bounds access
    // -------------------------------------------------------------------

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(10, 0)]   // x == width
    [InlineData(0, 10)]   // y == height
    [InlineData(100, 100)]
    public void GetPixel_ThrowsArgumentOutOfRange_WhenCoordinatesOutOfBounds(int x, int y)
    {
        var image = TestImageHelper.CreateSolidImage(10, 10, 128, 128, 128);
        Assert.Throws<ArgumentOutOfRangeException>(() => image.GetPixel(x, y));
    }

    // -------------------------------------------------------------------
    //  Minimum-size image (1x1)
    // -------------------------------------------------------------------

    [Fact]
    public void Constructor_Accepts1x1Image()
    {
        var pixels = new byte[] { 42, 84, 168, 255 };
        var image = new ImageData(1, 1, pixels);

        Assert.Equal(1, image.Width);
        Assert.Equal(1, image.Height);

        var (r, g, b, a) = image.GetPixel(0, 0);
        Assert.Equal((byte)42, r);
        Assert.Equal((byte)84, g);
        Assert.Equal((byte)168, b);
        Assert.Equal((byte)255, a);
    }
}
