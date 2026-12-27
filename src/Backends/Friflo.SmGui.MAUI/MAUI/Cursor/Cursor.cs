// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using Microsoft.Maui.Controls;


// ReSharper disable CheckNamespace
namespace Friflo.SmGui.MAUI;

[Public]
public static partial class MauiCursor
{
     [Public]
     public static void SetMouseCursor(GuiHost? host, View targetView) {
          if (host != null) {
               SetCursor(host, targetView);
          }
     }

#if IOS
     // iOS does not expose custom system mouse cursors like AppKit NSCursor.
     private static void SetCursor(GuiHost host, View targetView) { }
#endif
}

