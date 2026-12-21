// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#nullable enable

using UnityEngine;

// ReSharper disable InconsistentNaming
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public sealed class SmGuiSettings
{
    public  static readonly IGuiAssets          DefaultGuiAssets = new DefaultGuiAssets();
    private static          SmGuiSettings?      Instance = new();
    private                 UnityGuiPipeline?   guiPipeline;

    private SmGuiSettings()
    {
        Debug.Log("SmGuiSettings - Create");
        // Hook shutdown once when the singleton is constructed.
        Application.quitting += Shutdown;
    }

    internal static UnityGuiPipeline GetPipeline()
    {
        var settings = Instance ??= new SmGuiSettings();
        if (settings.guiPipeline != null) {
            return settings.guiPipeline;
        }
        settings.guiPipeline = new UnityGuiPipeline();
        return settings.guiPipeline;
    }

    private void Shutdown()
    {
        Debug.Log("SmGuiSettings - Shutdown");
        Application.quitting -= Shutdown;
        guiPipeline?.Dispose();
        guiPipeline = null;
        Instance = null;
    }
}