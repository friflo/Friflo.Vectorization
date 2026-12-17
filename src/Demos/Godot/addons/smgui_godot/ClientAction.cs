// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Godot;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public class GodotClientAction : ClientAction
{
    private readonly Node treeHost;

    public GodotClientAction(Node treeHost)
    {
        this.treeHost = treeHost;
    }

    public override void SetDisplayMode(SmDisplayMode mode)
    {
        var window = treeHost.GetTree().Root;
        switch (mode) {
            case SmDisplayMode.Fullscreen:
                if (window.Mode != Window.ModeEnum.Fullscreen) {
                    window.Mode = Window.ModeEnum.Fullscreen;
                }
                break;
            case SmDisplayMode.Windowed:
                if (window.Mode != Window.ModeEnum.Windowed) {
                    window.Mode = Window.ModeEnum.Windowed;
                }
                break;
        }
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
        treeHost.GetTree().Root.Title = value.ToString();
    }

    public override void CloseWindow()
    {
        treeHost.GetTree().Quit();
    }
}