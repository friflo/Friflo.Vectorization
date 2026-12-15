# Friflo.SmGui.Godot


SmGui backend for Godot:  https://github.com/godotengine/godot


Error in Godot Editor > Output  
`<EnableDynamicLoading>true</EnableDynamicLoading>` may fix this  
See: [.NET: Failed to unload assemblies. Please check for more information.
](https://github.com/godotengine/godot/issues/78513)

````
  ERROR: /root/godot/modules/mono/glue/GodotSharp/GodotSharp/Core/NativeInterop/ExceptionUtils.cs:113 - System.ArgumentException: An item with the same key has already been added. Key: Friflo.SmGui.Godot.SmGuiOffscreen2D
  ERROR:    at System.Collections.Generic.Dictionary`2.TryInsert(TKey key, TValue value, InsertionBehavior behavior)
  ERROR:    at System.Collections.Generic.Dictionary`2.Add(TKey key, TValue value)
  ERROR:    at Godot.Bridge.ScriptManagerBridge.ScriptTypeBiMap.Add(IntPtr scriptPtr, Type scriptType) in /root/godot/modules/mono/glue/GodotSharp/GodotSharp/Core/Bridge/ScriptManagerBridge.types.cs:line 30
  ERROR:    at Godot.Bridge.ScriptManagerBridge.TryReloadRegisteredScriptWithClass(IntPtr scriptPtr) in /root/godot/modules/mono/glue/GodotSharp/GodotSharp/Core/Bridge/ScriptManagerBridge.cs:line 695
  ERROR: modules/mono/mono_gd/gd_mono.cpp:811 - .NET: Failed to unload assemblies. Please check https://github.com/godotengine/godot/issues/78513 for more information.
````