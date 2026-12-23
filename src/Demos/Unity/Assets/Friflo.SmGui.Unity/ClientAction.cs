// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using UnityEngine;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity;


public class UnityClientAction : ClientAction
{
    private readonly MonoBehaviour host;

    public UnityClientAction(MonoBehaviour host)
    {
        this.host = host;
    }

    public override void SetDisplayMode(SmDisplayMode mode)
    {
        switch (mode) {
            case SmDisplayMode.Fullscreen:
                if (Screen.fullScreenMode != FullScreenMode.FullScreenWindow) {
                    Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                    Screen.fullScreen = true;
                }
                break;
            case SmDisplayMode.Windowed:
                if (Screen.fullScreenMode != FullScreenMode.Windowed) {
                    Screen.fullScreenMode = FullScreenMode.Windowed;
                    Screen.fullScreen = false;
                }
                break;
        }
    }

    public override void SetWindowTitle(ReadOnlySpan<char> value)
    {
#if UNITY_STANDALONE
        // Standalone desktop builds expose runtime window titles via Screen.
        Screen.SetResolution(Screen.width, Screen.height, Screen.fullScreenMode);
#endif
        _ = host;
    }

    public override void CloseWindow()
    {
        Application.Quit();
    }
}