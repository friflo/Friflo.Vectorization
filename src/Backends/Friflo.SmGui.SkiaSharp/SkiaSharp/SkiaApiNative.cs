// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SkiaSharp;

using sk_vertices_t = nint;
using sk_canvas_t   = nint;
using sk_paint_t    = nint;

// ReSharper disable UseSymbolAlias
// ReSharper disable InconsistentNaming
// ReSharper disable BuiltInTypeReferenceStyle
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.SkiaSharp;

#pragma warning disable CS1574 // XML comment has cref attribute 'GetObject' that could not be resolved

internal static unsafe class SkiaApiNative
{
    /// Use native method to avoid allocation required otherwise.
    /// <see cref="SKVertices.CreateCopy(SKVertexMode, SKPoint[], SKPoint[], SKColor[], ushort[])"/>
    internal static nint CreateCopy(
        SKVertexMode    vmode,
        Span<SKPoint>   positions,
        Span<SKPoint>   texs,
        Span<SKColor>   colors,
        Span<ushort>    indices)
    {
        var vertexCount = positions.Length;
        if (vertexCount != texs.Length || vertexCount != colors.Length) {
            throw new ArgumentException("invalid lengths");
        }
        fixed (SKPoint* positions1  = positions)
        fixed (SKPoint* texs1       = texs)
        fixed (SKColor* colors1     = colors)
        fixed(ushort*   indices1    = indices) {
            var handle = sk_vertices_make_copy(vmode, vertexCount, positions1, texs1, (uint*)colors1, indices.Length, indices1);
            return handle;
        }
    }
    
    /// Same behavior as <see cref="SKCanvas.DrawVertices(SKVertices, SKBlendMode, SKPaint)"/>
    internal static void DrawVertices(sk_canvas_t ccanvas, sk_vertices_t vertices, SKBlendMode mode, sk_paint_t paint) {
        sk_canvas_draw_vertices(ccanvas, vertices, mode, paint);
    }
    
    /// Same behavior as <see cref="SKVertices.UnreferenceNative"/>
    internal static void DisposeVertices(sk_vertices_t vertices) {
        sk_vertices_unref(vertices);
    }

    /*
    /// Same behavior as <see cref="SKVertices.GetObject"/>
    private static SKVertices GetObject(IntPtr handle) {
        return handle != IntPtr.Zero ? Create(handle, true) : null!; // return null 
    }
    

    /// <see cref="SKVertices"/>  internal SKVertices(IntPtr x, bool owns)
    private static readonly Func<IntPtr, bool, SKVertices> Create = CreateFactory();

    private static Func<IntPtr, bool, SKVertices> CreateFactory()
    {
        Type type = typeof(SKVertices);
        ConstructorInfo ctor = type.GetConstructor(
                                   BindingFlags.Instance | BindingFlags.NonPublic,
                                   binder: null,
                                   types: [typeof(IntPtr), typeof(bool)],
                                   modifiers: null)
                               ?? throw new MissingMemberException(nameof(SKVertices), ".ctor(IntPtr, bool)");

        return (handle, owns) => (SKVertices)ctor.Invoke([handle, owns]);
    } */
    
    
    static SkiaApiNative()
    {
        NativeLibrary.SetDllImportResolver(typeof(SkiaApiNative).Assembly, (libraryName, assembly, searchPath) =>
        {
            if (libraryName != SKIA)
                return IntPtr.Zero;

            if (OperatingSystem.IsMacCatalyst())
                return NativeLibrary.Load("@rpath/libSkiaSharp.framework/libSkiaSharp", assembly, searchPath);

            return NativeLibrary.Load("libSkiaSharp", assembly, searchPath);
        });
    }
    // --- Note:  DllImport required for WinUI release build
#if __IOS__ || __TVOS__
	private const string SKIA = "@rpath/libSkiaSharp.framework/libSkiaSharp";
#else
    private const string SKIA = "libSkiaSharp";
#endif
    
#if USE_LIBRARY_IMPORT
	[LibraryImport (SKIA)]
    private static partial sk_vertices_t sk_vertices_make_copy (SKVertexMode vmode, Int32 vertexCount, SKPoint* positions, SKPoint* texs, UInt32* colors, Int32 indexCount, UInt16* indices);
#else // !USE_LIBRARY_IMPORT
    [DllImport (SKIA, CallingConvention = CallingConvention.Cdecl)]
    private static extern sk_vertices_t sk_vertices_make_copy (SKVertexMode vmode, Int32 vertexCount, SKPoint* positions, SKPoint* texs, UInt32* colors, Int32 indexCount, UInt16* indices);
#endif
    
    
#if USE_LIBRARY_IMPORT
	[LibraryImport (SKIA)]
	private static partial void sk_canvas_draw_vertices (sk_canvas_t ccanvas, sk_vertices_t vertices, SKBlendMode mode, sk_paint_t paint);
#else // !USE_LIBRARY_IMPORT
    [DllImport (SKIA, CallingConvention = CallingConvention.Cdecl)]
    private static extern void sk_canvas_draw_vertices (sk_canvas_t ccanvas, sk_vertices_t vertices, SKBlendMode mode, sk_paint_t paint);
#endif
    
#if USE_LIBRARY_IMPORT
	[LibraryImport (SKIA)]
	private static partial void sk_vertices_unref (sk_vertices_t cvertices);
#else // !USE_LIBRARY_IMPORT
    [DllImport (SKIA, CallingConvention = CallingConvention.Cdecl)]
    private static extern void sk_vertices_unref (sk_vertices_t cvertices);
#endif
}