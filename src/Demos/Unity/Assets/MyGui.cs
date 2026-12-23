using Friflo.SmGui.Unity;
using UnityEngine;

#nullable enable

public class MyGui : MonoBehaviour
{
    private SmGuiHost? host;
    
    private void Awake()
    {
        host = GetComponent<SmGuiHost>();
        host.App = new DefaultGuiApp(host.Backend);
    }
}
