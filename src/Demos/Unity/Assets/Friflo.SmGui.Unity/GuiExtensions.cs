// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public static class UnityGuiExtensions
{
    public static SmTexture AsSmTexture(this UnityTexture texture2D)
    {
        return new SmTexture(texture2D, 0);
    }
    
    private const float Scale = 255f;
    public static Color32 AsColor32(this Color c) => new((byte)(c.r * Scale), (byte)(c.g * Scale), (byte)(c.b * Scale), (byte)(c.a * Scale));
}