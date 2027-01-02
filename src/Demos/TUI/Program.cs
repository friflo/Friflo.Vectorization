using System;
using System.Net;
using System.Threading.Tasks;
using Friflo.SmGui;
using Friflo.SmGui.Headless;
using Friflo.SmGui.Http;
using Friflo.SmGui.Session;
using Friflo.SmGui.WebRTC;
using Microsoft.AspNetCore.Builder;
using Demos.BasicTui;

/*
    Console           - local,  one session (console)       via: Console
    --------------------------------------------------------------------
Windows / macOS / Linux          dotnet ./Tests-TuiTerminal.dll


    Browser           - remote, multi session (url)         via: HTTP & WebRTC
    --------------------------------------------------------------------------
Chrome, Firefox, Edge, Safari    https://localhost:8080/


    Terminal Emulator - remote, multi session (host:port)   via: TCP
    ----------------------------------------------------------------
Windows plink(PuTTY)    plink -raw -t -P 9000 127.0.0.1       with args: echo --view logs --theme dark | plink -raw -t -P 9000 127.0.0.1
Windows WSL             stty raw -echo; nc $(ip route show default | awk '{print $3}') 9000; stty sane
macOS / Linux           stty raw -echo; nc localhost 9000; stty sane

PuTTY - Session                 Host Name: localhost    Port: 9000    Connection type: Other - Telnet
      - Terminal                Local echo: Force off   Local line editing: Force off
                > Keyboard      The Function keys and keypad:           VT100+
                > Features      Disable application cursor keys mode:   Enabled
      - Window  > Appearance    Font:                                   Cascadia Code, Regular, 12 px
                > Translation   Remote character set:                   UTF-8

  Or use an SSH Proxy to redirect SSH client connections to the SmGui TCP server:
  Client (All OS):         ssh tmgui@127.0.0.1
  Server Windows:
    - Setup:   Add-WindowsCapability -Online -Name OpenSSH.Server~~~~0.0.1.0; Start-Service sshd
    - Config:  Match User tmgui -> ForceCommand powershell -Command "$s=New-Object System.Net.Sockets.TcpClient('127.0.0.1',9000);$st=$s.GetStream();$i=[Console]::OpenStandardInput();$o=[Console]::OpenStandardOutput();Start-ThreadJob{$i.CopyTo($st)};$st.CopyTo($o)"
  Server Linux / macOS:
    - Setup:   sudo apt install openssh-server (Linux) / brew install openssh (macOS)
    - Config:  Match User tmgui -> ForceCommand nc 127.0.0.1 9000
*/

Console.WriteLine("App");

var cpuBackend  = new CpuBackend("TUI", new DefaultGuiAssets());
var appState    = new AppState(cpuBackend);

// Create one session loop per App
var loop = new SmSessionLoop(cpuBackend, null, new LoopOptions {
    UseSecureSessionGuids = false
}) {
    ViewFactory = session => new BasicTuiView(appState, session)
};

var config = new AppConfig(loop);

// WebRTC browser sessions: signaling server hosts the page.  nuget: Friflo.SmGui.WebRTC
var client = SmSignalingClient.Connect(config, new Uri(SignalingServer.Url), AppIdType.Auto);

// WebSocket browser sessions: this app hosts the page.  nuget: Friflo.SmGui.Http
var webApp = HttpUtils.CreateWebApplication(new IPEndPoint(IPAddress.IPv6Any, 8080));
webApp.UseWebSocketGuiSessions(config, new Uri("https://localhost:8080"));
webApp.MapGet("/api/speed", async () => {
    await loop.DispatchAsync();             // continue execution on loop thread to avoid explicit locks and contention
    var speed = appState.speed;             // capture state safely on loop thread
    await Task.Run(() => Task.Delay(1000)); // avoid blocking loop thread: run heavy / IO operations on worker thread (example)
    return speed;
});
HttpUtils.Start(webApp);

var runner = new LoopRunner(loop);

// Acquire stdin/stdout for Console session
runner.UseConsoleTuiSession();

// TCP server for Terminal Emulator sessions.  source: TerminalUtils.cs
runner.UseTerminalTuiSessions(new IPEndPoint(IPAddress.IPv6Any, 9000));

runner.Run(); // Blocks Main-Thread directly

HttpUtils.Stop(webApp);
client.Close();
