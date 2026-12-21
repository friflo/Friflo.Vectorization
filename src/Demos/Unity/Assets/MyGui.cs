using Friflo.SmGui.Godot;
using Friflo.SmGui.Unity;
using UnityEngine;

#nullable enable

public class MyGui : MonoBehaviour
{
    private SmGuiControl? control;
    
    private void Awake()
    {
        control = GetComponent<SmGuiControl>();
        control.App = new DefaultGuiApp(control.Backend);
    }
}
