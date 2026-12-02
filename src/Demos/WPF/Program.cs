
namespace WPFApp;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.<br/>
    /// </summary>
    [STAThread] // Requires entry in csproj:  <StartupObject>WPFApp.Program</StartupObject>
    static void Main()
    {
        GuiSetup.RemoteSetupAsync();
        
        var app = new App();
        app.Run(new MainWindow());
    }
}