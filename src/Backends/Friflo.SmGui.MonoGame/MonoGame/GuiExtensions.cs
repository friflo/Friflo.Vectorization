// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MonoGame;


public static class MonoGameGuiExtensions
{
    public static SmTexture AsSmTexture(this MonoGameTexture texture)
    {
        return new SmTexture(texture, 0);
    }
    
    public static MonoGameTexture AsGpuTexture(in this SmTexture tmTexture)
    {
        return (MonoGameTexture)tmTexture.native;
    }
    
    public static Color AsXnaColor(this Color32 c) => new(c.R, c.G, c.B, c.A);
}