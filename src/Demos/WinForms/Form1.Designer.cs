namespace WinFormsApp;

partial class Form1
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing) {
        if (disposing && (components != null)) {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent() {
        guiControl = new Friflo.SmGui.WinForms.SkiaGuiControl();
        tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
        label1 = new System.Windows.Forms.Label();
        tableLayoutPanel1.SuspendLayout();
        SuspendLayout();
        // 
        // guiControl
        // 
        guiControl.API = OpenTK.Windowing.Common.ContextAPI.OpenGL;
        guiControl.APIVersion = new System.Version(3, 3, 0, 0);
        guiControl.BackColor = System.Drawing.Color.DarkGray;
        guiControl.Dock = System.Windows.Forms.DockStyle.Fill;
        guiControl.Flags = OpenTK.Windowing.Common.ContextFlags.Default;
        guiControl.IsEventDriven = true;
        guiControl.Location = new System.Drawing.Point(0, 50);
        guiControl.Margin = new System.Windows.Forms.Padding(0);
        guiControl.Name = "guiControl";
        guiControl.Profile = OpenTK.Windowing.Common.ContextProfile.Core;
        guiControl.SharedContext = null;
        guiControl.Size = new System.Drawing.Size(1111, 1005);
        guiControl.TabIndex = 0;
        // 
        // tableLayoutPanel1
        // 
        tableLayoutPanel1.ColumnCount = 1;
        tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        tableLayoutPanel1.Controls.Add(label1, 0, 0);
        tableLayoutPanel1.Controls.Add(guiControl, 0, 1);
        tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
        tableLayoutPanel1.Location = new System.Drawing.Point(0, 0);
        tableLayoutPanel1.Name = "tableLayoutPanel1";
        tableLayoutPanel1.RowCount = 2;
        tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 50F));
        tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle());
        tableLayoutPanel1.Size = new System.Drawing.Size(1111, 1055);
        tableLayoutPanel1.TabIndex = 1;
        // 
        // label1
        // 
        label1.AutoSize = true;
        label1.Dock = System.Windows.Forms.DockStyle.Fill;
        label1.Location = new System.Drawing.Point(3, 0);
        label1.Name = "label1";
        label1.Size = new System.Drawing.Size(1105, 50);
        label1.TabIndex = 1;
        label1.Text = "SkiaGuiElement";
        label1.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
        // 
        // Form1
        // 
        AutoScaleDimensions = new System.Drawing.SizeF(15F, 37F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        BackColor = System.Drawing.Color.White;
        ClientSize = new System.Drawing.Size(1111, 1055);
        Controls.Add(tableLayoutPanel1);
        Text = "Form1";
        tableLayoutPanel1.ResumeLayout(false);
        tableLayoutPanel1.PerformLayout();
        ResumeLayout(false);
    }

    private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
    private System.Windows.Forms.Label label1;

    private Friflo.SmGui.WinForms.SkiaGuiControl guiControl;

    #endregion
}