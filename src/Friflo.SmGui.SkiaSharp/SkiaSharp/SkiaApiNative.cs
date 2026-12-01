// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using SkiaSharp;
using sk_vertices_t = System.IntPtr;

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
    internal static SKVertices CreateCopy(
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
            return GetObject(handle);
        }
    }

    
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
                                   types: new[] { typeof(IntPtr), typeof(bool) },
                                   modifiers: null)
                               ?? throw new MissingMemberException(nameof(SKVertices), ".ctor(IntPtr, bool)");

        ParameterExpression handleParam = Expression.Parameter(typeof(IntPtr), "x");
        ParameterExpression ownsParam   = Expression.Parameter(typeof(bool), "owns");
        NewExpression       newExpr     = Expression.New(ctor, handleParam, ownsParam);

        return Expression.Lambda<Func<IntPtr, bool, SKVertices>>(newExpr, handleParam, ownsParam).Compile();
    }
    
    
    // --- Note:  DllImport required for WinUI release build
#if __IOS__ || __TVOS__
	private const string SKIA = "@rpath/libSkiaSharp.framework/libSkiaSharp";
#else
    private const string SKIA = "libSkiaSharp";
#endif
    [DllImport (SKIA, CallingConvention = CallingConvention.Cdecl)]
    private static extern sk_vertices_t sk_vertices_make_copy (SKVertexMode vmode, Int32 vertexCount, SKPoint* positions, SKPoint* texs, UInt32* colors, Int32 indexCount, UInt16* indices);
}