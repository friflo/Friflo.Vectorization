// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Friflo.SmGui.Headless;


// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Session;


public readonly struct AssetResources
{
    private  readonly   CpuBackend                                  cpuBackend;
    private  readonly   Dictionary<NativeTexture, int>              texture2Id      = new();
    private  readonly   ConcurrentDictionary<string, ImageResource> stringToImage   = new();
    internal readonly   List<ImageResource?>                        images          = [null];
    
    public const string AssetsPath = "/assets";
    
    /// <summary> Thread-safe access to access get the <see cref="ImageResource"/>. </summary>
    public bool TryGetImageResource(string fileName, [MaybeNullWhen(false)] out ImageResource imageResource) {
        return stringToImage.TryGetValue(fileName, out imageResource);
    }
    
    private int AddTexture(SmTexture texture)
    {
        var textureId = images.Count;
        var nativeTex   = texture.native;
        texture2Id.Add(nativeTex, textureId);
        var name        = nativeTex.name;
        var sessionGuid = default(SessionGuid);
        if (name.StartsWith(GuiBackend.Sid)) {
            var len     = GuiBackend.Sid.Length;
            var end     = name.IndexOf('/', len);
            sessionGuid = SessionGuid.FromSpan(name.AsSpan(len, end - len));
        }
        var image = new ImageResource(sessionGuid) { textureId = textureId, texture = texture, assets = cpuBackend.Assets };
        images.Add(image);
        stringToImage.TryAdd(name, image);
        return textureId;
    }
    
    internal AssetResources(CpuBackend cpuBackend)
    {
        this.cpuBackend = cpuBackend;
    }

    internal int GetTexture(SmTexture texture)
    {
        var native = texture.native;
        if (native == null) {
            return 0;
        }
        if (texture2Id.TryGetValue(native, out int id)) {
            return id;
        }
        return AddTexture(texture);
    }

    internal void RemoveSessionResources(SessionGuid sessionGuid)
    {
        for (int n = 1; n < images.Count; n++) {
            var image = images[n];
            if (image != null && image.sessionGuid.guid == sessionGuid.guid) {
                images[n] = null;
                stringToImage.TryRemove(image.texture.Name, out _);
                texture2Id.Remove(image.texture.native);
            }
        }
    }
}

public sealed class ImageResource
{
    public   required   int             textureId;
    public   required   SmTexture       texture;
    public   required   IGuiAssets      assets;
    internal readonly   SessionGuid     sessionGuid;
    private             byte[]?         pngArray;
    public              string          Etag { get; private set; } = "";

    public override string ToString() => $"{texture.Name} - {texture}";
    
    internal ImageResource(SessionGuid  sessionGuid)
    {
        this.sessionGuid = sessionGuid;
    }
    
    public byte[] GetAsPng()
    {
        if (pngArray != null) {
            return pngArray;
        }
        var asset = new SmImageAsset {
            name    = texture.Name,
            width   = texture.Width,
            height  = texture.Height,
            data    = texture.native.pixels
        };

        using var stream = assets.CreatePng(asset);
        var buffer = new byte[stream.Length];

        stream.ReadExactly(buffer, 0, buffer.Length);
        
        Etag        = HashUtils.XxHash3(asset.data).ToString();
        pngArray    = buffer;

        return pngArray;
    }
}
