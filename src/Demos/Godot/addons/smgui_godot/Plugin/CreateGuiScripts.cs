// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if TOOLS

using System;
using System.IO;
using Godot;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot.Plugin;


internal partial class CreateGuiScripts : GodotObject
{
	private void OnScriptCreated(Script script)
	{
		// ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
		if (script == null || string.IsNullOrEmpty(script.ResourcePath)) {
			return;
		}
		if (!script.ResourcePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
			return;

		var globalScriptPath = ProjectSettings.GlobalizePath(script.ResourcePath);
		var scriptDir = Path.GetDirectoryName(globalScriptPath);
		var name = Path.GetFileNameWithoutExtension(script.ResourcePath);
		if (string.IsNullOrEmpty(scriptDir) || string.IsNullOrEmpty(name))
			return;

		var baseClass = TryGetCSharpBaseClass(globalScriptPath);
		if (baseClass != nameof(SmGuiControl)) { // or match against your expected template base class
			return;
		}
		var targetDir = Path.Combine(scriptDir, name);
		Directory.CreateDirectory(targetDir);

		var scriptFile  = ScriptTemplate .Replace("_CLASS_", name);
		var appFile		= AppTemplate    .Replace("_CLASS_", name);
		var viewFile	= ViewTemplate   .Replace("_CLASS_", name);
		
		WriteTemplateFile(globalScriptPath,						scriptFile);
		WriteTemplateFile(Path.Combine(targetDir, "App.cs"),	appFile);
		WriteTemplateFile(Path.Combine(targetDir, "View.cs"),	viewFile);

		EditorInterface.Singleton.GetResourceFilesystem().Scan();
	}

	private static string? TryGetCSharpBaseClass(string filePath)
	{
		if (!File.Exists(filePath))
			return null;

		var content = File.ReadAllText(filePath);
		// Match the first base type after ':' in a class declaration.
		var match = System.Text.RegularExpressions.Regex.Match(
			content,
			@"\bclass\s+\w+\s*:\s*([A-Za-z_][\w.]*)"
		);
		return match.Success ? match.Groups[1].Value : null;
	}

	private static void WriteTemplateFile(string path, string comment)
	{
		File.WriteAllText(path, comment);
	}
	
	// language=csharp
	private const string ScriptTemplate =
		"""
		using Godot;
		using System;
		using Friflo.SmGui;
		using Friflo.SmGui.Godot;
		using Friflo.SmGui.WebRTC;
		using SmGui;
		
		
		[Tool] [Icon("res://addons/smgui_godot/icons/friflo.svg")]
		public partial class _CLASS_ : SmGuiControl
		{
			private SmSignalingClient? client;
				
			public _CLASS_()
			{
				var config = new AppConfig();
				client = IsPlayer ? SmSignalingClient.Connect(config, new Uri("https://smgui.runasp.net/?app=godot-app"), AppIdType.Auto) : null;
				App = new _CLASS_App(new GuiContext(Backend, localHost)).WithSessions(config);
			}
			
			protected override void Dispose(bool disposing)
			{
				if (disposing) {
					client?.Close();
					client = null;
				}
				base.Dispose(disposing);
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
