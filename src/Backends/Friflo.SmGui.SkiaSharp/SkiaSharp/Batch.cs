// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using SkiaSharp;

// ReSharper disable SuggestVarOrType_BuiltInTypes
// ReSharper disable InconsistentNaming
// ReSharper disable SuggestVarOrType_Elsewhere
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SkiaSharp;


public sealed class SkiaSharpBatch : SmBatch
{
    private readonly    SKPaint     paint;
    private             SKPoint[]   positionsBuffer = [];
    private             SKPoint[]   texsBuffer      = [];
    private             SKColor[]   colorsBuffer    = [];
    private             ushort[]    skIndicesBuffer = [];
    private             bool        isDisposed;
    private readonly    Dictionary<(nint,SamplerFilter), SKShader> bitmapShader = new();
    
        
    internal SkiaSharpBatch(SkiaSharpGuiBackend backend, GuiHost host, int maxVertices)
        : base(default, backend, host, maxVertices, null)
    {
        paint = new SKPaint { IsAntialias = false };
    }
    
    protected override void Shutdown()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        foreach (var shader in bitmapShader.Values) {
            shader.Dispose();   
        }
        bitmapShader.Clear();
        paint.Dispose();
        base.Shutdown();
    }

    protected override void InitBatch() { }
    
    public void DrawCommandList(SKCanvas canvas, int x, int y, int width, int height)
    {
        EndBatch();

        canvas.Save();
        canvas.ClipRect(new SKRect(x, y, x + width, y + height));   // in device space, before the transform

        // Map clip space [-1..1] (Y up) into target rect (x, y, width, height) in canvas pixels (Y down).
        var targetRectMatrix =
            Matrix4x4.CreateScale(width * 0.5f, -height * 0.5f, 1f) *
            Matrix4x4.CreateTranslation(x + width * 0.5f, y + height * 0.5f, 0f);

        var vertices = gpuVertexBuffer.Memory.Span;
        var indices  = gpuIndexBuffer. Memory.Span;
        
        if (positionsBuffer.Length < vertices.Length) {
            var newLen = (int)(vertices.Length * 1.3);
            positionsBuffer = new SKPoint[newLen];
            texsBuffer      = new SKPoint[newLen];
            colorsBuffer    = new SKColor[newLen]; 
        }

        foreach (var cmd in DrawList)
        {
            var indexView   = cmd.indexView;
            var vertexView  = cmd.vertexView;
            int indexLen    = indexView.length;
            if (indexLen == 0) {
                continue;
            }
            canvas.Save();

            // Combine command projection with target rect mapping.
            var m = cmd.projection * targetRectMatrix;
            var skMatrix = new SKMatrix(
                m.M11, m.M21, m.M41,
                m.M12, m.M22, m.M42,
                m.M14, m.M24, m.M44
            );

            if (skIndicesBuffer.Length < indexLen) {
                skIndicesBuffer = new ushort[(int)(indexLen * 1.3)];
            }
            // indices are relative to vertexView.offset (like baseVertex) -> no subtraction
            var skIndices = skIndicesBuffer.AsSpan(0, indexLen);
            for (int i = 0; i < indexLen; i++) {
                skIndices[i] = (ushort)indices[indexView.offset + i];
            }
            uint vertexLen      = (uint)vertexView.length;
            int  vertexOffset   = vertexView.offset;

            var image       = ((SkiaSharpTexture)cmd.texture.native).Image;
            var bmWidth     = (float)image.Width;
            var bmHeight    = (float)image.Height;
            var positions   = positionsBuffer .AsSpan(0, (int)vertexLen);
            var texs        = texsBuffer      .AsSpan(0, (int)vertexLen);
            var colors      = colorsBuffer    .AsSpan(0, (int)vertexLen);
            for (int i = 0; i < vertexLen; i++) {
                ref readonly var v = ref vertices[vertexOffset + i];
                positions[i] = new SKPoint(v.position.X, v.position.Y);
                texs[i]      = new SKPoint(v.uv.X * bmWidth, v.uv.Y * bmHeight);   // Skia: bitmap shader uses pixel coords
                colors[i]    = ToSKColor(v.color);
            }

            var pos  = cmd.scissor.pos;
            var size = cmd.scissor.size;
            canvas.ClipRect(new SKRect(pos.X, pos.Y, pos.X + size.X, pos.Y + size.Y));   // viewport space: scaled by the transform

            canvas.Concat(skMatrix);

            var key = (image.Handle, cmd.samplerFilter);
            if (!bitmapShader.TryGetValue(key, out var shader))
            {
                var sampling = cmd.samplerFilter == SamplerFilter.Linear
                    ? new SKSamplingOptions(SKFilterMode.Linear,  SKMipmapMode.None)
                    : new SKSamplingOptions(SKFilterMode.Nearest, SKMipmapMode.None);
                shader = image.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, sampling);
                bitmapShader[key] = shader;
            }
            paint.Shader = shader;
            
            // was: canvas.DrawVertices(SKVertexMode.Triangles, positions, texs, colors, skIndices, paint);
            
            var blendMode = GetBlendMode(cmd.blendState);
            
            nint skVertices = SkiaApiNative.CreateCopy(SKVertexMode.Triangles, positions, texs, colors, skIndices);
            // var skVertices = SKVertices.CreateCopy(SKVertexMode.Triangles, positions, texs, colors, skIndices);
            
            SkiaApiNative.DrawVertices(canvas.Handle, skVertices, blendMode, paint.Handle);
            // canvas.DrawVertices(skVertices, blendMode, paint);
            
            SkiaApiNative.DisposeVertices(skVertices);

            canvas.Restore();
        }
        paint.Shader = null;
        canvas.Restore();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SKColor ToSKColor(uint rgbaPacked) {
        // Swap R and B channels directly in packed uint (0xAABBGGRR -> 0xAARRGGBB).
        uint argb =    (rgbaPacked & 0xFF00FF00u)
                    | ((rgbaPacked & 0x00FF0000u) >> 16)
                    | ((rgbaPacked & 0x000000FFu) << 16);
        return new SKColor(argb);
    }
    
    private static SKBlendMode GetBlendMode(BlendState blendState) {
        return blendState switch {
            BlendState.Alpha            => SKBlendMode.Modulate,
            BlendState.Opaque           => SKBlendMode.Src,
            BlendState.Additive         => SKBlendMode.Plus,        // Closest SKBlendMode equivalent to SrcAlpha + One.
            BlendState.Multiply         => SKBlendMode.Modulate,
            BlendState.AddColors        => SKBlendMode.Plus,
            BlendState.SubtractColors   => SKBlendMode.Difference,  // Approximation; SkiaSharp has no direct subtract mode.
            _                           => SKBlendMode.Modulate
        };
    }
}