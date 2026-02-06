namespace AsciiRender.Core;

/// <summary>
/// Diagnostic information about a single cell in the rendered ASCII output.
/// Each cell corresponds to a rectangular region of pixels in the source image.
/// </summary>
public readonly struct CellInfo
{
    /// <summary>
    /// The zero-based row index of this cell in the output grid.
    /// </summary>
    public int Row { get; }

    /// <summary>
    /// The zero-based column index of this cell in the output grid.
    /// </summary>
    public int Column { get; }

    /// <summary>
    /// The average brightness (luminance) of all pixels sampled within this cell,
    /// normalized to the range [0.0, 1.0] where 0.0 is black and 1.0 is white.
    /// </summary>
    public double AverageBrightness { get; }

    /// <summary>
    /// The index into the character ramp that was selected for this cell,
    /// after any inversion has been applied.
    /// </summary>
    public int CharIndex { get; }

    /// <summary>
    /// The character that was chosen to represent this cell in the final output.
    /// </summary>
    public char Character { get; }

    /// <summary>
    /// Initializes a new <see cref="CellInfo"/> with the specified diagnostic values.
    /// </summary>
    /// <param name="row">Zero-based row index.</param>
    /// <param name="column">Zero-based column index.</param>
    /// <param name="averageBrightness">Average luminance in [0.0, 1.0].</param>
    /// <param name="charIndex">Index into the character ramp.</param>
    /// <param name="character">The selected ramp character.</param>
    public CellInfo(int row, int column, double averageBrightness, int charIndex, char character)
    {
        Row = row;
        Column = column;
        AverageBrightness = averageBrightness;
        CharIndex = charIndex;
        Character = character;
    }

    /// <inheritdoc />
    public override string ToString() =>
        $"[{Row},{Column}] Brightness={AverageBrightness:F3} Char='{Character}' (index {CharIndex})";
}
