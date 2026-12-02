# Friflo.SmGui.Uno


SmGui backend for Uno using Skia: https://github.com/unoplatform/uno


## Example

MainPage.xaml
```xml
<Page x:Class="UnoApp.MainPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:smGui="using:Friflo.SmGui.Uno"
      Background="{ThemeResource BackgroundBrush}">

    <smGui:SkiaGuiControl x:Name="GuiControl" />
    
</Page>
```

MainPage.xaml.cs
```csharp
public sealed partial class MainPage : Page
{
    public MainPage() {
        InitializeComponent();
        GuiControl.CreateGuiApp(backend => new MyGuiApp(backend), new DefaultGuiAssets());
    }
}
```



## Notes

To enable application-specific features through SmGui, call `UnoClientAction.SetMainWindow(MainWindow)` at startup - for example, inside an `Application.OnLaunched()` override.

Supported features include:
- Setting the application title
- Closing the application
- Switching between fullscreen and windowed mode

