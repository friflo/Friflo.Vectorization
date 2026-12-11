using System;
using Microsoft.Maui.Controls;

// ReSharper disable UseNullPropagation
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;


// Note: not sealed by intention. Application may extend with custom commands
public partial class MauiClientAction : ClientAction
{
    private readonly VisualElement element;

    public MauiClientAction(VisualElement element)
    {
        this.element = element;
    }

    public override void SetDisplayMode(SmDisplayMode mode)
    {
        var window = element.Window;
        if (window == null) {
            return;
        }

        switch (mode) {
            case SmDisplayMode.Fullscreen:
                SetFullscreen(window, true);
                break;
            case SmDisplayMode.Windowed:
                SetFullscreen(window, false);
                break;
        }
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
        var window = element.Window;
        if (window == null) {
            return;
        }
        var title = value.ToString();
        window.Dispatcher.Dispatch(() => {
            if (window.TitleBar is TitleBar oldTitleBar) {
                window.TitleBar = new TitleBar {
                    Title           = title,
                    Subtitle        = oldTitleBar.Subtitle,
                    Icon            = oldTitleBar.Icon,
                    Style           = oldTitleBar.Style,
                    Content         = oldTitleBar.Content,
                    LeadingContent  = oldTitleBar.LeadingContent,
                    TrailingContent = oldTitleBar.TrailingContent
                };
            } else {
                window.TitleBar = new TitleBar { Title = title };
            }
        });
    }

    /// Called from <see cref="SmGuiApp.RenderApp"/>, so defer execution to the UI message loop.
    public override void CloseWindow()
    {
        var window = element.Window;
        if (window == null) {
            return;
        }
        window.Dispatcher.Dispatch(() => Application.Current?.CloseWindow(window));
    }

    /// Called from <see cref="SmGuiApp.RenderApp"/>, so defer execution to the UI message loop.
    private static void SetFullscreen(Window window, bool fullscreen)
    {
        // Ensure window mode changes run on the UI thread
        window.Dispatcher.Dispatch(() => ApplyFullscreenPlatform(window, fullscreen));
    }
}