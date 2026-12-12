using System;
using System.Drawing;
using System.Windows.Forms;
using static GuitarCheck.UI.Palette;

namespace GuitarCheck.UI;

// A native button keeps tab navigation, shortcuts and its accessible name.
internal sealed class PanelButton : Button
{
    private readonly FontCache fonts;
    private readonly Action<Canvas, bool> draw;
    private readonly Size logicalSize;
    private bool hover;

    public PanelButton(FontCache fonts, Size size, Action<Canvas, bool> draw, Action action)
    {
        this.fonts = fonts;
        this.draw = draw;
        logicalSize = size;
        Cursor = Cursors.Hand;
        BackColor = Background;
        DoubleBuffered = true;
        Click += (_, _) => action();
        MouseEnter += (_, _) => { hover = true; Invalidate(); };
        MouseLeave += (_, _) => { hover = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        var c = new Canvas(e.Graphics, fonts, Width / (float)logicalSize.Width, Height / (float)logicalSize.Height);
        draw(c, hover && Enabled);
        if (Focused && ShowFocusCues)
            c.Round(3, 3, logicalSize.Width - 6, logicalSize.Height - 6, 8, Color.Transparent, Primary);
    }

    public static void Face(Canvas c, float width, string text, bool primary, bool hover)
    {
        Color fill = primary ? (hover ? Rgb(0xd5ff93) : Accent) : (hover ? Edge : Card);
        c.Round(1, 1, width - 2, 42, 10, fill, primary ? fill : Edge);
        c.Text(text, width / 2, 21, 16, primary ? Background : Primary, true, StringAlignment.Center);
    }
}
