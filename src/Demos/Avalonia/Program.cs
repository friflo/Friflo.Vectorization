using Avalonia;
using System;
using Friflo.SmGui;

namespace AvaloniaApp;

class Program
{
    private static readonly AppConfig Config = new AppConfig();
    
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        GuiSetup.RemoteSetupAsync();

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        Console.WriteLine("Main finished");
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}