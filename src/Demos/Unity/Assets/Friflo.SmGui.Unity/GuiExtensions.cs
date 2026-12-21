// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public static class UnityGuiExtensions
{
    public static SmTexture AsSmTexture(this UnityOffscreenTexture texture2D)
    {
        return new SmTexture(texture2D, 0);
    }
}