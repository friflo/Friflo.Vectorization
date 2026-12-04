// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

// file: GuiExtensions.cs
using Godot;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot;


public static class GodotGuiExtensions
{
    public static SmTexture AsSmTexture(this GodotTexture texture2D)
    {
        return new SmTexture(texture2D, 0);
    }
    
    public static GodotTexture AsGpuTexture(in this SmTexture tmTexture)
    {
        return (GodotTexture)tmTexture.native;
    }
}