using Friflo.SmGui;
using Friflo.SmGui.OpenTK;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;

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
    private readonly OpenTkGui gui;
    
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
        // nwSettings.Title = $"{title} - {nwSettings.API}";

        var window = new OpenTkWindow(gwSettings, nwSettings, createGuiApp);
        window.CenterWindow();
        window.IsVisible = true;
        return window;
    }

    private OpenTkWindow(GameWindowSettings gwSettings, NativeWindowSettings nwSettings, CreateGuiApp createGuiApp)
        : base(gwSettings, nwSettings)
    {
        gui = new OpenTkGui(createGuiApp) { ClientAction = new OpenTkClientAction(this) };
    }

    protected override void OnLoad()
    {
        base.OnLoad();
        gui.Initialize(new DefaultGuiAssets());
        if (OperatingSystem.IsWindows()) {
            Icon = gui.LoadOpenTkIcon(); // fail on macOS
        }
    }

    protected override void OnUnload()
    {
        gui.Dispose();
        base.OnUnload();
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);
        
        var color = gui.App?.ClearValue ?? 0x356AA7FF; // color from OpenTK icon
        GL.ClearColor(color.AsGlColor());
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        gui.Draw(this);
        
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