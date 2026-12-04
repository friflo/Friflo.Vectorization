using System.Windows;
using Friflo.SmGui;

namespace WPFApp;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow() {
        InitializeComponent();
        GuiElement.CreateGuiApp(SmGuiSetup.CreateGuiApp, new DefaultGuiAssets());
    }

    protected override void OnClosed(EventArgs e) {
        GuiElement.Dispose();
        base.OnClosed(e);
    }
}