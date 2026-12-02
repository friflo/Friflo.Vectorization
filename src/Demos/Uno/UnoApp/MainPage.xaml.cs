using Friflo.SmGui;


namespace UnoApp;

public sealed partial class MainPage : Page
{
    public MainPage() {
        InitializeComponent();
        GuiControl.CreateGuiApp(SmGuiSetup.CreateGuiApp, new DefaultGuiAssets());
    }
}
