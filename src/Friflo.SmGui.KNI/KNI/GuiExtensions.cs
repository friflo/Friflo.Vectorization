// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.KNI;


public static class KniGuiExtensions
{
    public static SmTexture AsSmTexture(this KniTexture texture2D)
    {
        return new SmTexture(texture2D, 0);
    }
    
    public static KniTexture AsGpuTexture(in this SmTexture tmTexture)
    {
        return (KniTexture)tmTexture.native;
    }
    
    public static Color AsXnaColor(this Color32 c) => new(c.R, c.G, c.B, c.A);
}