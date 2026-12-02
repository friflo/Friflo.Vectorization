using Friflo.SmGui;

namespace SkiaMaui;

public partial class MainPage
{
    public MainPage()
    {
        InitializeComponent();
        
        GuiView.CreateGuiApp(GuiSetup.CreateGuiApp, new DefaultGuiAssets());
    }
}