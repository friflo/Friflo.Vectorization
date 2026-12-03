
namespace WPFApp;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.<br/>
    /// </summary>
    [STAThread] // Requires entry in csproj:  <StartupObject>WPFApp.Program</StartupObject>
    static void Main()
    {
        SmGuiSetup.StartRemoteServices();
        
        var app = new App();
        app.Run(new MainWindow());
    }
}