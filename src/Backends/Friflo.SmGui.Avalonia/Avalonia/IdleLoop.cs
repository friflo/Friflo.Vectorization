// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Avalonia.Controls;
using Avalonia.Threading;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Avalonia;


internal sealed class AvaloniaIdleLoop : IDisposable
{
    private readonly    SkiaGuiControl  control;
    private readonly    DispatcherTimer timer;
    private             bool            isAttached;

    public AvaloniaIdleLoop(SkiaGuiControl control)
    {
        this.control = control;
        timer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(1),
            DispatcherPriority.ApplicationIdle,
            OnTick);
    }

    public void Attach()
    {
        if (isAttached) {
            return;
        }
        isAttached = true;
        timer.Start();
    }

    public void Detach()
    {
        if (!isAttached) {
            return;
        }
        isAttached = false;
        timer.Stop();
    }

    public void Dispose()
    {
        Detach();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        // Step only while attached to the visual tree, visible, and having non-zero bounds
        if (!isAttached || !control.IsLoaded || !control.IsVisible || control.Bounds.Width <= 0 || control.Bounds.Height <= 0) {
            return;
        }
        control.OnIdle();
    }
}