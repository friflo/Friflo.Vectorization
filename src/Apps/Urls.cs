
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
