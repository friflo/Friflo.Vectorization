using Friflo.SmGui;

namespace SkiaMaui;

public partial class MainPage
{
    public MainPage()
    {
        InitializeComponent();
        
        GuiView.CreateGuiApp(SmGuiSetup.CreateGuiApp, new DefaultGuiAssets());
    }
}