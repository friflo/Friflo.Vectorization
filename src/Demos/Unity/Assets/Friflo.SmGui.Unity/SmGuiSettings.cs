// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using JetBrains.Annotations;
using UnityEngine;
// ReSharper disable InconsistentNaming

namespace Friflo.SmGui.Unity;


public sealed class SmGuiSettings
{
    public static readonly IGuiAssets DefaultGuiAssets = new DefaultGuiAssets();
    [CanBeNull] public static SmGuiSettings Instance = new();

    internal UnityGuiPipeline? GuiPipeline { get; private set; }

    private SmGuiSettings()
    {
        Debug.Log("SmGuiSettings - Create");
        // Hook shutdown once when the singleton is constructed.
        Application.quitting += Shutdown;
    }

    internal static UnityGuiPipeline GetPipeline()
    {
        var settings = Instance ??= new SmGuiSettings();
        if (settings.GuiPipeline != null) {
            return settings.GuiPipeline;
        }
        var shader = Shader.Find("Hidden/Friflo/SmGui")
                     ?? throw new InvalidOperationException("Shader 'Hidden/Friflo/SmGui' not found.");
        settings.GuiPipeline = new UnityGuiPipeline(shader);
        return settings.GuiPipeline;
    }

    private void Shutdown()
    {
        Debug.Log("SmGuiSettings - Shutdown");
        Application.quitting -= Shutdown;
        GuiPipeline?.Dispose();
        GuiPipeline = null;
        Instance = null;
    }
}