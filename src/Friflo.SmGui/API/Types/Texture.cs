// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System.Numerics;
using System.Runtime.CompilerServices;
using System;
using System.ComponentModel;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;


[EditorBrowsable(EditorBrowsableState.Never)] // Should not be used by apps. SmTexture should be used instead
public abstract class NativeTexture : IDisposable
{
    public      readonly    string  name;
    public      readonly    int     width;
    public      readonly    int     height;
    internal    readonly    byte[]  pixels;
    
    public     ReadOnlySpan<byte>   Pixels => pixels;
    
    public override string  ToString() => $"'{name}' {width} x {height}";
    
    protected NativeTexture(string name, byte[] pixels, int width, int height) {
        this.name   = name;
        this.pixels = pixels;
        this.width  = width;
        this.height = height;
    }
    
    public abstract bool    IsDisposed { get; }
    public abstract void    Dispose();
    
    [MethodImpl(MethodImplOptions.NoInlining)]
    protected ObjectDisposedException TextureDisposedException() {
        return new ObjectDisposedException($"{GetType().Name}: {ToString()}");
    }
}


/// <summary>
/// A struct containing a reference or an opaque handle to a backend-specific texture.<br/>
/// In case of the WGPU backend, both are used to reuse a texture view once created.
/// </summary>
public readonly struct SmTexture : IEquatable<SmTexture>, IDisposable
{
    public readonly NativeTexture   native;         // 8 byte
    public readonly nint            handle;         // 8 byte
    public readonly Vector2         whiteUv;        // 8 byte
    public readonly bool            hasWhitePixel;  // 1 byte
    
    public          bool            IsNull      => native == null;
    public          string          Name        => native.name;
    public          int             Width       => native.width;
    public          int             Height      => native.height;

    public override string          ToString()  => native != null ? $"{native.GetType().Name} - {native}" : "null";

    public SmTexture(NativeTexture native, nint handle, Vector2 whiteUv)
    {
        this.native     = native;
        this.handle     = handle;
        this.whiteUv    = whiteUv;
        hasWhitePixel   = true;
    }
    
    public SmTexture(in SmTexture texture, Vector2 whiteUv)
    {
        native          = texture.native;
        handle          = texture.handle;
        this.whiteUv    = whiteUv;
        hasWhitePixel   = true;
    }
    
    public SmTexture(NativeTexture native, nint handle)
    {
        this.native = native;
        this.handle = handle;
    }

    public void Dispose()
    {
        native.Dispose();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(SmTexture other) {
        return ReferenceEquals(native, other.native) && handle == other.handle;
    }

    public override bool Equals(object? obj) {
        return obj is SmTexture other && Equals(other);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode()
    {
        int objHash = native != null ? RuntimeHelpers.GetHashCode(native) : 0;
        return HashCode.Combine(objHash, handle);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(in SmTexture left, in SmTexture right) => left.Equals(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(in SmTexture left, in SmTexture right) => !left.Equals(right);
}
