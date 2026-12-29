using Friflo.SmGui;
using Friflo.SmGui.OpenTK;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable RedundantOverriddenMember
namespace OpenTK;

// backend:  https://github.com/opentk/opentk
/// <summary>
/// Minimal <see cref="GameWindow"/> implementation based on <see href="https://github.com/opentk/opentk/blob/master/tests/LocalTest/Program.cs">OpenTK LocalTest GameWindow</see>.<br/>
/// You can copy this class for customization or for using OpenTK-specific APIs.
/// </summary>
class OpenTkWindow : GameWindow
{
    private             SmGuiApp?           app;
    private readonly    LocalHost           localHost = new();
    private             OpenTkGuiBackend?   guiBackend;
    private             OpenTkBatch?        batch;
    private readonly    OpenTkInputMouse    inputMouse  = new();
    private readonly    OpenTkInputKeys     inputKeys   = new();
    private readonly    CreateGuiApp        createGuiApp;
    
    public static OpenTkWindow Create(string title, int width, int height, CreateGuiApp createGuiApp)
    {
        GameWindowSettings gwSettings = new GameWindowSettings()
        {
            UpdateFrequency = 0, // 0: max fps, otherwise fps
            // Win32OnSizeMoveBehavior = Win32OnSizeMoveBehavior.SendFrameEvents,
        };

        NativeWindowSettings nwSettings = new NativeWindowSettings()
        {
            API = ContextAPI.OpenGL,
            APIVersion = new Version(3, 3),
            AutoLoadBindings = true,
            Flags = ContextFlags.Debug | ContextFlags.ForwardCompatible,
            IsEventDriven = false,
            Profile = ContextProfile.Core,
            ClientSize = (width, height),
            StartFocused = true,
            StartVisible = false,
            Title = title,
            WindowBorder = WindowBorder.Resizable,
            WindowState = WindowState.Normal,
        };

        var window = new OpenTkWindow(gwSettings, nwSettings, createGuiApp);
        window.CenterWindow();
        window.IsVisible = true;
        return window;
    }

    private OpenTkWindow(GameWindowSettings gwSettings, NativeWindowSettings nwSettings, CreateGuiApp createGuiApp)
        : base(gwSettings, nwSettings)
    {
        this.createGuiApp = createGuiApp;
    }

    protected override void OnLoad()
    {
        base.OnLoad();

        string ver = GLFW.GetVersionString();
        Console.WriteLine($"GLFW version: {ver}");
        
        guiBackend  = new OpenTkGuiBackend(new DefaultGuiAssets());
        app         = createGuiApp(new GuiContext(guiBackend, localHost));
        batch       = guiBackend.CreateBatch(localHost, SmBatch.DefaultVertexCount);
        
        localHost.SetClientActions(new OpenTkClientAction(this));
        if (OperatingSystem.IsWindows()) {
            Icon = OpenTkUtils.LoadWindowIcon(guiBackend.Assets); // fail on macOS
        }
    }

    protected override void OnUnload()
    {
        app?.Shutdown();
        app = null;
        batch?.Dispose();
        batch = null;
        guiBackend?.Dispose();
        guiBackend = null;
        
        base.OnUnload();
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        using var stats = new FrameStatsScope(batch);
        base.OnRenderFrame(args);
        var color = app?.ClearValue ?? 0x356AA7FF; // color from OpenTK icon
        GL.ClearColor(color.AsGlColor());
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        
        var width  = ClientSize.X;
        var height = ClientSize.Y;
        
        inputMouse.UpdateInput(localHost, this);
        inputKeys.UpdateInput(localHost, this);
        localHost.NewFrame();
        app?.RenderApp(batch!, width, height);
        batch?.DrawCommandList(width, height);
        inputMouse.SetMouseCursor(localHost, this);

        SwapBuffers();
    }

    protected override void OnFramebufferResize(FramebufferResizeEventArgs e)
    {
        base.OnFramebufferResize(e);

        GL.Viewport(0, 0, e.Width, e.Height);
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
    }

    protected override void OnMove(WindowPositionEventArgs e)
    {
        base.OnMove(e);
    }
}