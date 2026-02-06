using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AsciiRender.App.ViewModels;

namespace AsciiRender.App;

/// <summary>
/// Main application window. Uses minimal code-behind; all logic is in
/// <see cref="MainViewModel"/>. The only code-behind handles DataContext setup
/// and mouse-based cell inspection on the ASCII output.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    /// <summary>
    /// Initializes the main window, creates the view model, and wires up services.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel();

        // Try to create a render service if one is available in the Core assembly.
        // The IRenderService implementation may be registered separately.
        TryInitializeRenderService();

        DataContext = _viewModel;
    }

    /// <summary>
    /// Attempts to locate and instantiate an <see cref="AsciiRender.Core.IRenderService"/>
    /// implementation. Searches the Core assembly for a concrete class.
    /// If no implementation is found, the render button will show an appropriate message.
    /// </summary>
    private void TryInitializeRenderService()
    {
        try
        {
            var coreAssembly = typeof(AsciiRender.Core.IRenderService).Assembly;
            var serviceType = coreAssembly.GetTypes()
                .FirstOrDefault(t => typeof(AsciiRender.Core.IRenderService).IsAssignableFrom(t)
                                     && t.IsClass
                                     && !t.IsAbstract);

            if (serviceType != null)
            {
                // Check if the constructor requires an IImageLoader parameter
                var ctorWithLoader = serviceType.GetConstructor(
                    new[] { typeof(AsciiRender.Core.IImageLoader) });

                AsciiRender.Core.IRenderService? service;
                if (ctorWithLoader != null)
                {
                    var imageLoader = new Services.WpfImageLoader();
                    service = (AsciiRender.Core.IRenderService)ctorWithLoader.Invoke(
                        new object[] { imageLoader });
                }
                else
                {
                    service = (AsciiRender.Core.IRenderService?)Activator.CreateInstance(serviceType);
                }

                if (service != null)
                {
                    _viewModel.SetRenderService(service);
                }
            }
        }
        catch
        {
            // If service initialization fails, the render command will show an error.
        }
    }

    /// <summary>
    /// Handles mouse movement over the ASCII output text box to update the cell
    /// inspector with information about the character under the cursor.
    /// </summary>
    private void AsciiOutputBox_MouseMove(object sender, MouseEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            UpdateCellInspector(textBox, e.GetPosition(textBox));
        }
    }

    /// <summary>
    /// Handles mouse clicks on the ASCII output text box for cell inspection.
    /// </summary>
    private void AsciiOutputBox_MouseClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            UpdateCellInspector(textBox, e.GetPosition(textBox));
        }
    }

    /// <summary>
    /// Converts a mouse position within the ASCII output text box to a character index
    /// and notifies the view model to update cell inspector data.
    /// </summary>
    private void UpdateCellInspector(TextBox textBox, Point position)
    {
        try
        {
            int charIndex = textBox.GetCharacterIndexFromPoint(position, true);
            if (charIndex >= 0)
            {
                _viewModel.InspectCellAtIndex(charIndex);
            }
        }
        catch
        {
            // Ignore any errors from hit testing
        }
    }
}
