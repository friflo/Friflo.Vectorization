using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Friflo.SmGui.Session;

// ReSharper disable CheckNamespace
internal static class TerminalUtils
{
    internal static LoopRunner UseTerminalTuiSessions(this LoopRunner runner, IPEndPoint endPoint)
    {
        _ = Task.Run(() => RunTcpServerAsync(runner.loop, endPoint));
        
        return runner;
    }
    
    private static async Task RunTcpServerAsync(SmSessionLoop loop, IPEndPoint endPoint)
    {
        using var serverSocket = new Socket(endPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        if (endPoint.AddressFamily == AddressFamily.InterNetworkV6) {
            serverSocket.DualMode = true;   // accept IPv4 and IPv6 on the same socket. Set before Bind()
        }
        serverSocket.Bind(endPoint);
        serverSocket.Listen();

        while (true) {
            var clientSocket = await serverSocket.AcceptAsync();
            var client = new SocketClient(clientSocket, loop);
            _ = client.HandleTerminalIOAsync();
        }
    }
}