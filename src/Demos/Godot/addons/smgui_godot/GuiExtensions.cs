// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public static class GodotGuiExtensions
{
    internal static SmTexture AsSmTexture(this GodotCanvasTexture texture2D)
    {
        return new SmTexture(texture2D, 0);
    }
    
    public static SmTexture AsSmTexture(this GodotOffscreenTexture texture2D)
    {
        return new SmTexture(texture2D, 0);
    }
}