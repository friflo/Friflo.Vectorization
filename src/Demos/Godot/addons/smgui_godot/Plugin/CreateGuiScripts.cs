#if TOOLS

using System;
using System.IO;
using Godot;

// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Godot.Plugin;


internal class CreateGuiScripts
{
	private ScriptCreateDialog? scriptCreateDialog;
	private Callable onScriptCreatedCallable;

	internal void EnterTree()
	{
		// Connect to ScriptCreateDialog to scaffold companion files when a script is created.
		onScriptCreatedCallable = Callable.From<Script>(OnScriptCreated);
		scriptCreateDialog = FindScriptCreateDialog(EditorInterface.Singleton.GetBaseControl());
		if (scriptCreateDialog != null && !scriptCreateDialog.IsConnected(ScriptCreateDialog.SignalName.ScriptCreated, onScriptCreatedCallable))
		{
			scriptCreateDialog.Connect(ScriptCreateDialog.SignalName.ScriptCreated, onScriptCreatedCallable);
		}
	}

	internal void ExitTree()
	{
		if (scriptCreateDialog != null && GodotObject.IsInstanceValid(scriptCreateDialog)
		                               && onScriptCreatedCallable.Target != null
		                               && scriptCreateDialog.IsConnected(ScriptCreateDialog.SignalName.ScriptCreated, onScriptCreatedCallable))
		{
			scriptCreateDialog.Disconnect(ScriptCreateDialog.SignalName.ScriptCreated, onScriptCreatedCallable);
		}
		scriptCreateDialog = null;
	}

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

		var targetDir = Path.Combine(scriptDir, name);
		Directory.CreateDirectory(targetDir);

		var app  = AppTemplate .Replace("_CLASS_", name);
		var view = ViewTemplate.Replace("_CLASS_", name);
		WriteTemplateFile(Path.Combine(targetDir, "App.cs"), app);
		WriteTemplateFile(Path.Combine(targetDir, "View.cs"), view);

		EditorInterface.Singleton.GetResourceFilesystem().Scan();
	}

	private static ScriptCreateDialog? FindScriptCreateDialog(Node? root)
	{
		if (root == null)
			return null;

		if (root is ScriptCreateDialog dialog)
			return dialog;

		foreach (var child in root.GetChildren())
		{
			var found = FindScriptCreateDialog(child);
			if (found != null)
				return found;
		}

		return null;
	}

	private static void WriteTemplateFile(string path, string comment)
	{
		if (!File.Exists(path))
		{
			File.WriteAllText(path, comment);
		}
	}
	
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

    public _CLASS_App(SmGuiBackend backend) : base(backend)
    {
        // assign view factory for remote sessions
        ViewFactory = session => new _CLASS_View(this, session);
        localView   = new _CLASS_View(this, SessionLoop.CreateLocalSession());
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
