// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.


using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Utils;

internal static class OpenUrlUtils
{
    internal static bool OpenUrl(ReadOnlySpan<char> url)
    {
        if (url.StartsWith("error:")) {
            Console.Error.WriteLine(url);
            return true;
        }
        if (url.StartsWith("log:")) {
            Console.Out.WriteLine(url);
            return true;
        }
        var urlStr = url.ToString();
        // Validate that it is a valid absolute URI and uses safe protocols (http or https)
        if (Uri.TryCreate(urlStr, UriKind.Absolute, out Uri? uriResult) &&
            (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps))
        {
            // Run off the UI thread via Task.Run to avoid WPF/MAUI/Uno/WinUI Dispatcher re-entrancy exceptions
            // ("Dispatcher processing has been suspended") during ShellExecute.
            _ = Task.Run(() => OpenUrlPlatform(uriResult.AbsoluteUri));
            return true;
        }
        return false;
    }
    
    private static void OpenUrlPlatform(string safeUrl)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                Process.Start(new ProcessStartInfo { FileName = safeUrl, UseShellExecute = true });
            }
            else if (OperatingSystem.IsMacOS())
            {
                Process.Start(new ProcessStartInfo { FileName = "open", Arguments = safeUrl, UseShellExecute = false });
            }
            else if (OperatingSystem.IsLinux())
            {
                OpenUrlLinux(safeUrl);
            }
        }
        catch (Exception e) {
            Console.Error.WriteLine($"OpenUrl failed: {e.Message}");
        }
    }
    
    private static bool OpenUrlLinux(string safeUrl)
    {
        bool isWsl = File.Exists("/proc/version") && 
                     File.ReadAllText("/proc/version").Contains("microsoft", StringComparison.OrdinalIgnoreCase);

        if (isWsl)
        {
            Process.Start(new ProcessStartInfo { FileName = "cmd.exe", Arguments = $"/c start {safeUrl.Replace("&", "^&")}", UseShellExecute = false, CreateNoWindow = true });
        }
        else
        {
            string[] openers = { "xdg-open", "gio", "gnome-open", "kde-open" };
            bool opened = false;
            foreach (var opener in openers)
            {
                try {
                    Process.Start(new ProcessStartInfo { FileName = opener, Arguments = safeUrl, UseShellExecute = false });
                    opened = true;
                    break;
                } catch {}
            }
            if (!opened) return false;
        }
        return true;
    }
}