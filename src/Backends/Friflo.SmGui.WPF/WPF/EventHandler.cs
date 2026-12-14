using System.Windows.Threading;
using Friflo.SmGui.Runtime;

// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.WPF;


internal sealed class WpfEventHandler : SmRuntimeEventHandler
{
    private readonly Dispatcher dispatcher;
    
    internal WpfEventHandler() {
        dispatcher = Dispatcher.CurrentDispatcher;
    }
        
    protected override void OnNotifyEventReady() {
        dispatcher.BeginInvoke(ProcessEvents);
    }
}