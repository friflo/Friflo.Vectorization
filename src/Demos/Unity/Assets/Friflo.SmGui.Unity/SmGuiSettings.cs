// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using UnityEngine;
// ReSharper disable InconsistentNaming

namespace Friflo.SmGui.Unity;


public sealed class SmGuiSettings
{
    public static readonly IGuiAssets DefaultGuiAssets = new DefaultGuiAssets();
    private static readonly Lazy<SmGuiSettings> Instance = new(Create);

    internal UnityGuiPipeline? GuiPipeline { get; set; }

    private SmGuiSettings() { }

    // Create lazily on first access and hook cleanup once.
    private static SmGuiSettings Create()
    {
        var settings = new SmGuiSettings();
        Application.quitting += settings.ShutdownBackend;
        return settings;
    }

    internal static UnityGuiPipeline GetPipeline()
    {
        var settings = Instance.Value;
        var shader = Shader.Find("Hidden/Friflo/SmGui")
                     ?? throw new InvalidOperationException("Shader 'Hidden/Friflo/SmGui' not found.");
        return settings.GuiPipeline ??= new UnityGuiPipeline(shader);
    }

    private void ShutdownBackend()
    {
        Application.quitting -= ShutdownBackend;
        GuiPipeline?.Dispose();
        GuiPipeline = null;
    }
}