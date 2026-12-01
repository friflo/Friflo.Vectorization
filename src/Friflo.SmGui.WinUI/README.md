# Friflo.SmGui.WinUI


SmGui backend for WinUI using Skia: https://github.com/microsoft/microsoft-ui-XAML


## Example

MainWindow.xaml
```xml
<?xml version="1.0" encoding="utf-8" ?>
<Window
    x:Class="WinUIApp.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
    xmlns:smGui="using:Friflo.SmGui.WinUI"
    xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
    Title="WinUIApp"
    mc:Ignorable="d">
    <Window.SystemBackdrop>
        <MicaBackdrop />
    </Window.SystemBackdrop>

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="*" />
        </Grid.RowDefinitions>
        
        <TitleBar x:Name="AppTitleBar" Title="WinUIApp" />
        
        <smGui:SkiaGuiControl x:Name="GuiControl"
                              Grid.Row="1" />
    </Grid>
</Window>
```

MainWindow.xaml.cs
```csharp
public sealed partial class MainWindow : Window
{
	public MainWindow()
	{
		InitializeComponent();

		ExtendsContentIntoTitleBar = true;
		SetTitleBar(AppTitleBar);
		
		GuiControl.CreateGuiApp(backend => new BasicGuiApp(backend), new DefaultGuiAssets());
	}
}
```