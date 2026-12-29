// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Numerics;
using Friflo.SmGui.Session;
using Friflo.SmGui.TUI;
using Hide = System.Diagnostics.DebuggerHiddenAttribute;

// ReSharper disable UnusedMember.Global
// ReSharper disable InconsistentNaming
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;

public static class HorizontalAlignment  // move const values to UI class
{
    /// <summary> <i>Note:</i> Avoid using <see cref="Left"/> use usual <see cref="Gui.BeginHorizontal"/> instead. </summary>
    public const float Left     = 0f;
    public const float Center   = 0.5f;
    public const float Right    = 1f;
}

/// <summary>
/// Immediate-mode GUI API providing widgets (buttons, labels, checkboxes, sliders),
/// containers and scrolling, layout groups and spacing, focus handling, styling,
/// and custom draw areas.
/// </summary>
/// <remarks>
/// Executes allocation-free. Provides labels and formatted numbers, window/child/scroll scopes,
/// horizontal and vertical layout groups, style pushing/popping, custom draw regions (<see cref="BeginSpace"/>),
/// and direct access to colors, sizes, input, drawing, batching, session timing, and TUI cell-grid helpers.
/// </remarks>
public readonly ref struct Gui
{
    public readonly     GuiWidget       widget;     // 32 bytes
    
    public ref readonly GuiColors       Colors              { [Hide] get => ref widget.Colors;                      }
    public ref readonly GuiSizes        Sizes               { [Hide] get => ref widget.Sizes;                       }
    public              GuiInput        Input               { [Hide] get => widget.input;                           }
    public              SmDraw          Draw                { [Hide] get => widget.draw;                            }
    public              float           LineHeight          { [Hide] get => widget.draw.Font.lineHeight;            }
    public              Vector2         TerminalPixelSize   { [Hide] get => widget.draw.batch.terminalPixelSize;    }
    public              SmBatch         Batch               { [Hide] get => widget.draw.batch;                      }
    public              ClientAction    Action              { [Hide] get => widget.draw.batch.Action;               }
    public              SessionTimer    Timer               { [Hide] get => widget.draw.batch.sessionTimer;         }
    public              UiType          UiType              { [Hide] get => widget.draw.batch.UiType;               }
    public              SessionId       SessionId           { [Hide] get => widget.draw.batch.SessionId;            }
    

    /// <summary>
    /// TUI - Expands the given pixel size to fully cover discrete terminal cell boundaries. <br/>
    /// GUI - Returned size remains unchanged. <br/>
    /// </summary>
    public  Vector2 ExpandToCellGrid(Vector2 size) {
        return widget.draw.Tui?.ExpandToCellGrid(size) ?? size;
    }

    public override string ToString() {
        var recorder = widget.Recorder;
        if (recorder != null) {
            recorder.Replay();
            return $"Step-rendering: {recorder.recordsSendCount}"; // ({recorder})";
        }
        return Draw.batch.ToString();
    }

    internal Gui(SmDraw draw, SmBatch batch) {
        widget = new GuiWidget(draw, batch);
    }
    
    public WindowScope  BeginWindow(string title, Vector2? pos = null, Vector2? size = null, SmTrait traits = SmTrait.Border, in TuiBorder tuiBorder = default)
                                                            => widget.BeginWindow(title, pos, size, traits, tuiBorder);
    public void         EndWindow(in WindowScope scope)     => widget.EndWindow(scope);
    
    /// <summary>Begins a clipped, isolated child area within the current window.</summary>
    /// <param name="size">Target size. Use &gt; 0 for fixed dimensions or 0 for dynamic auto-fit/remaining space.</param>
    public ChildScope   BeginChild(WidgetID id, Dim size)   => widget.BeginChild(id, size);
    public void         EndChild(in ChildScope scope)       => widget.EndChild(scope);
    
    // --- labels
    public void Label(ReadOnlySpan<char> name, in TextColor textColor = default)
        => widget.Label(name, textColor);
    
    /// <remarks> format (E, F, G, N) default <c>"F3"</c> <br/> See: <a href="https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-numeric-format-strings#fixed-point-format-specifier-f">Standard numeric format strings</a> </remarks>
    public void LabelFloat (ReadOnlySpan<char> name, float value,  ReadOnlySpan<char> format = default, in TextColor textColor = default)
        => widget.Label(widget.draw.batch.FloatSpan(name, value, format), textColor);
    
    /// <remarks> format (E, F, G, N) default <c>"F3"</c> <br/> See: <a href="https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-numeric-format-strings#fixed-point-format-specifier-f">Standard numeric format strings</a> </remarks>
    public void LabelDouble(ReadOnlySpan<char> name, double value, ReadOnlySpan<char> format = default, in TextColor textColor = default)
        => widget.Label(widget.draw.batch.DoubleSpan(name, value, format), textColor);
    
    /// <remarks> format (D, N, X, G, B - E, F, P, C) default <c>"D"</c> <br/> See: <a href="https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-numeric-format-strings#decimal-format-specifier-d">Standard numeric format strings</a> </remarks>
    public void LabelInt   (ReadOnlySpan<char> name, int value,    ReadOnlySpan<char> format = default, in TextColor textColor = default)
        => widget.Label(widget.draw.batch.IntSpan(name, value, format), textColor);

    /// <remarks> format (D, N, X, G, B - E, F, P, C) default <c>"D"</c> <br/> See: <a href="https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-numeric-format-strings#decimal-format-specifier-d">Standard numeric format strings</a> </remarks>
    public void LabelLong  (ReadOnlySpan<char> name, long value,   ReadOnlySpan<char> format = default, in TextColor textColor = default)
        => widget.Label(widget.draw.batch.LongSpan(name, value, format), textColor);

    
    // --- interactive widgets
    public bool Button(ReadOnlySpan<char> name, Dim size = default, GuiStyle? style = null, WidgetID id = default, in TextColor color = default)
        => widget.Button(name, size, style, id, color);
    
    public bool Checkbox(ReadOnlySpan<char> name, ref bool value, GuiStyle? style = null, WidgetID id = default)
        => widget.Checkbox(name, ref value, style, id);
    
    public bool CheckboxIO(ReadOnlySpan<char> name, bool inVal, out bool val, GuiStyle? style = null, WidgetID id = default) {
        var result = widget.Checkbox(name, ref inVal, style, id);
        val = inVal;
        return result;
    }
    
    public bool Slider(ReadOnlySpan<char> name, ref float value, float min, float max, float width = 300, ReadOnlySpan<char> format = default, GuiStyle? style = null, WidgetID id = default)
        => widget.Slider(name, ref value, min, max, width, format, style, id);
    
    
    /// <summary> Reserves space for custom drawing. Must provide an <paramref name="id"/> if interactive. </summary>
    public SpaceScope       BeginSpace(Vector2 size, WidgetID id = default) => widget.BeginSpace(size, id);
    public void             EndSpace(SpaceScope space)                      => widget.EndSpace(space);
    
    public StyleScope       PushStyle(GuiStyle style)   => widget.PushStyle(style);
    public void             PopStyle()                  { if (widget.IsSet) widget.PopStyle(); }

    public void             Spacer(float size = 20f)            => widget.Spacer(size);
    public VerticalScope    BeginVertical(Dim size = default)   => widget.BeginVertical(size);
    public void             EndVertical()                       => widget.EndVertical();
    
    public HorizontalScope  BeginHorizontal(Dim size = default) => widget.BeginHorizontal(size);
    public void             EndHorizontal()                     => widget.EndHorizontal();
    
    /// <summary>Begins a horizontal layout group with flexible alignment.</summary>
    /// <param name="align">Alignment position. <br/>Use predefined values like <see cref="HorizontalAlignment.Center"/> (0.5f) or <see cref="HorizontalAlignment.Right"/> (1.0f), or custom floats between 0.0f and 1.0f.</param>
    public HorizontalCenterScope    BeginHorizontalAligned(int id, float align, Dim size = default) => widget.BeginHorizontalAligned(id, align, size);
    public void                     EndHorizontalAligned(in HorizontalCenterScope scope) => widget.EndHorizontalAligned(scope);
    
    public ScrollAreaScope  BeginScrollArea(int childId, Dim size)  => widget.BeginScrollArea(childId, size);
    public void             EndScrollArea(in ScrollAreaScope scope) => widget.EndScrollArea(scope);
    
    
    public void             SetNextDefaultFocus() => widget.SetNextDefaultFocus();
}
