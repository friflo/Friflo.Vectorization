using Avalonia.Controls;
using Friflo.SmGui;

namespace AvaloniaApp;


public partial class MainWindow : Window
{
    public MainWindow() {
        InitializeComponent();
        GuiControl.CreateGuiApp(SmGuiSetup.CreateGuiApp, new DefaultGuiAssets());
    }
}