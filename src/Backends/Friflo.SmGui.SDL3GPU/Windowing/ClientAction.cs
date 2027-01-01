// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using SDL3;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SDL3GPU;


// Note: not sealed by intention. Application may extend with custom commands
public class Sdl3ClientAction : ClientAction
{
    private readonly nint window;
    
    public Sdl3ClientAction (nint window) {
        this.window = window;
    }
        
    public override void SetDisplayMode(SmDisplayMode mode)
    {
        switch (mode) {
            case SmDisplayMode.Fullscreen:
                SDL.SetWindowFullscreen(window, true);
                break;
            case SmDisplayMode.Windowed:
                SDL.SetWindowFullscreen(window, false);
                break;
        }
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
        SDL.SetWindowTitle(window, value.ToString());
    }
    
    public override void CloseWindow()
    {
        var ev = new SDL.Event { Type = (uint)SDL.EventType.Quit };
        SDL.PushEvent(ref ev);
    }
}
