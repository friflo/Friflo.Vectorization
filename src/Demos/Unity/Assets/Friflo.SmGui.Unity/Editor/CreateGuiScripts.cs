// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if UNITY_EDITOR

using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

#nullable enable

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Unity.Editor;

[InitializeOnLoad]
internal static class CreateGuiScripts
{
	private const string TargetKey = "SmGui.PendingTarget";
	private const string TypeKey   = "SmGui.PendingType";

	static CreateGuiScripts() => EditorApplication.delayCall += Attach;

	internal static void Queue(GameObject go, string typeName) {
		SessionState.SetString(TargetKey, GlobalObjectId.GetGlobalObjectIdSlow(go).ToString());
		SessionState.SetString(TypeKey, typeName);
	}

	private static void Attach() {
		var id = SessionState.GetString(TargetKey, "");
		var name = SessionState.GetString(TypeKey, "");
		if (id == "" || name == "" || EditorApplication.isCompiling) { return; }

		SessionState.EraseString(TargetKey);
		SessionState.EraseString(TypeKey);

		if (!GlobalObjectId.TryParse(id, out var gid)) { return; }
		if (GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) is not GameObject go) { return; }

		// Resolve the compiled component type after domain reload.
		var type = AppDomain.CurrentDomain.GetAssemblies()
			.SelectMany(a => a.GetTypes())
			.FirstOrDefault(t => typeof(Component).IsAssignableFrom(t) && t.Name == name);
		
		
		if (type != null && !go.GetComponent(type))
		{
			var added = Undo.AddComponent(go, type);
			var host = go.GetComponent<SmGuiHost>();
			if (added && host) {
				// Move the new component right below SmGuiHost.
				var comps = go.GetComponents<Component>();
				int src = Array.IndexOf(comps, added);
				int dst = Array.IndexOf(comps, host) + 1;
				while (src > dst && UnityEditorInternal.ComponentUtility.MoveComponentUp(added)) {
					src--;
				}
				while (src < dst && UnityEditorInternal.ComponentUtility.MoveComponentDown(added)) {
					src++;
				}
			}
		}
	}
	
	/// <summary>
	/// creates 3 files: (scriptName: MyGui)<br/>
	///		MyGui.cs		<br/>
	/// 	MyGui/App.cs	<br/>
	/// 	MyGui/View.cs	<br/>
	/// </summary>
	internal static void Create(string scriptName, string targetFolder = "Assets")
	{
		// Resolve the target directory and create the subfolder for App.cs and View.cs.
		var baseDir   = Path.GetFullPath(targetFolder);
		var scriptDir = Path.Combine(baseDir, scriptName);
		Directory.CreateDirectory(scriptDir);

		var scriptFile = ScriptTemplate.Replace("_CLASS_", scriptName);
		var appFile    = AppTemplate   .Replace("_CLASS_", scriptName);
		var viewFile   = ViewTemplate  .Replace("_CLASS_", scriptName);

		var scriptPath = Path.Combine(baseDir,   $"{scriptName}.cs");
		var appPath    = Path.Combine(scriptDir, "App.cs");
		var viewPath   = Path.Combine(scriptDir, "View.cs");

		WriteIfMissing(scriptPath, scriptFile);
		WriteIfMissing(appPath,    appFile);
		WriteIfMissing(viewPath,   viewFile);

		// Refresh the AssetDatabase so Unity imports the new scripts.
		AssetDatabase.Refresh();
	}

	private static void WriteIfMissing(string fullPath, string content) {
		if (File.Exists(fullPath)) {
			Debug.LogWarning($"Skipped existing file: {fullPath}");
			return;
		}
		File.WriteAllText(fullPath, content, new UTF8Encoding(false));
	}

    
	// language=csharp
	private const string ScriptTemplate =
"""
using System;
using Friflo.SmGui;
using Friflo.SmGui.Unity;
using Friflo.SmGui.WebRTC;
using UnityEngine;
using SmGui;

#nullable enable

[ExecuteAlways]
public class _CLASS_ : MonoBehaviour
{
	private SmGuiHost? host;
	private SmSignalingClient? client;
	
	private void Awake()
	{
		host = GetComponent<SmGuiHost>();
		var config = new AppConfig();
		client = host.IsPlayer ? SmSignalingClient.Connect(config, new Uri(SignalingServer.Url), AppIdType.Auto) : null;
		host.App = new _CLASS_App(new GuiContext(host.Backend, host.LocalHost)).WithSessions(config);
	}
	
	private void OnDestroy() {
		client?.Close();
		client = null;
	}
}
""";
	
	// language=csharp
	private const string AppTemplate =
"""
using Friflo.SmGui;

namespace SmGui;

public sealed class _CLASS_App : SmGuiApp
{
    private  readonly   _CLASS_View    localView;
    /// shared by all sessions - plain field, no lock: all sessions run on the loop thread.
    internal            float           sharedSlider = 50;

    public _CLASS_App(GuiContext context) : base(context)
    {
        // assign view factory for remote sessions
        ViewFactory = session => new _CLASS_View(this, session);
        localView   = new _CLASS_View(this, CreateLocalSession());
    }
    
    public override void RenderApp(SmBatch batch,  int width, int height)
    {
        SessionLoop.IterateSessions();
        localView.RenderView(batch, width, height);
    }
}
""";
	
	// language=csharp
	private const string ViewTemplate =
"""
using Friflo.SmGui;

namespace SmGui;

public sealed class _CLASS_View : GuiView
{
    private             float sessionSlider = 80;
    private readonly    _CLASS_App app;
    private readonly    FramePerf perf;
    
    public _CLASS_View(_CLASS_App app, ViewSession session) : base(session) {
        this.app = app;
        perf = new FramePerf(true);
    }
    
    public override void RenderView(SmBatch batch, int width, int height)
    {
        var gui = batch.BeginGui(width, height);
        using (gui.BeginWindow("Hello World", new(50, 50), new(600, 450)))
        {
            gui.Label("Drag sliders in two sessions", Color32.Teal);
            gui.Spacer();
            using (gui.BeginHorizontal()) {
                gui.SetNextDefaultFocus();
                if (gui.Slider("Shared",  ref app.sharedSlider, 0, 100)) Session.SetAppDirty();
                gui.Label("shared state");
            }
            using (gui.BeginHorizontal()) {
                gui.Slider("Session",     ref sessionSlider,    0, 100);
                gui.Label("session state");
            }
            gui.Spacer();
            using (gui.BeginHorizontal()) {
                gui.Label("Remote");
                if (gui.Button("WebRTC")) gui.Action.OpenUrl(Session.Config.WebRtcApp.Url);
            }
        }
        
        using (gui.BeginWindow("Performance", new(700, 50), new(400, 600))) {
            perf.Render(gui);
        }
    }
}                            
""";
}

#endif
