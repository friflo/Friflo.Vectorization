// ReSharper disable RedundantUsingDirective
using Demos.BasicDraw;
using Demos.BasicGui;
using Demos.HelloWorld;
using Friflo.SmGui;

#pragma warning disable CA1050 // Declare types in namespaces

// ReSharper disable once CheckNamespace
public static class SignalingServer
{
    /// <summary>
    /// Alternatively, you can run a signaling server on <c>localhost</c>.<br/>
    /// To use a local server instead, pass <c>"https://localhost:8081/?app=demo-app"</c> to <c>Connect()</c>.
    /// </summary>
    public const string Url = "https://smgui.runasp.net/?app=demo-app";
//  public const string Url = "https://localhost:8081/?app=demo-app";
}

/// <summary>
/// Simple factory class to test the same <see cref="SmGuiApp"/> with all UI frameworks:<br/>
/// WinForms, WPF, WinUI, MAUI, Avalonia, Uno
/// </summary>
public static class AppFactory
{
    public static SmGuiApp CreateApp(SmGuiBackend backend) => new BasicGuiApp(backend);
//  public static SmGuiApp CreateApp(SmGuiBackend backend) => new BasicDrawApp(backend);
//  public static SmGuiApp CreateApp(SmGuiBackend backend) => new HelloGuiApp(backend);
}
