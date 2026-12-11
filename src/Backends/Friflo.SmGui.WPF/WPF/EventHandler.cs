using System.Windows;
using Friflo.SmGui.Runtime;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WPF;


internal sealed class WpfEventHandler : SmRuntimeEventHandler
{
    private readonly Window? window;
    
    internal WpfEventHandler(SkiaGuiElement element) {
        window = Window.GetWindow(element);
    }
        
    protected override void OnNotifyEventReady() {
        window?.Dispatcher.BeginInvoke(ProcessEvents);
    }
}