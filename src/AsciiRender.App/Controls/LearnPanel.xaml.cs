using System.Windows.Controls;

namespace AsciiRender.App.Controls;

/// <summary>
/// A user control that provides educational content explaining how ASCII art rendering
/// works. Contains expandable sections covering character cells, resizing, brightness
/// measurement, and character ramps.
/// </summary>
public partial class LearnPanel : UserControl
{
    /// <summary>
    /// Initializes a new instance of <see cref="LearnPanel"/>.
    /// </summary>
    public LearnPanel()
    {
        InitializeComponent();
    }
}
