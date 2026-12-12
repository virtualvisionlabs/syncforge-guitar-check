using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace GuitarCheck.UI;

internal static class Palette
{
    public static Color Rgb(int rgb) => Color.FromArgb(unchecked((int)0xff000000) | rgb);
    public static readonly Color Background = Rgb(0x101216);
    public static readonly Color Card = Rgb(0x191c22);
    public static readonly Color Edge = Rgb(0x30343e);
    public static readonly Color Primary = Rgb(0xf1f3f6);
    public static readonly Color Muted = Rgb(0xa2abb9);
    public static readonly Color Accent = Rgb(0x59c6ff);
    public static readonly Color Amber = Rgb(0xffb85e);
    public static readonly Color[] Frets =
        [Rgb(0x4de399), Rgb(0xff6576), Rgb(0xf9d764), Rgb(0x68acff), Rgb(0xff9955)];
}

internal sealed class FontCache : IDisposable
{
    private readonly Dictionary<(int, bool), Font> fonts = new();

    public Font Get(int size, bool bold)
    {
        if (!fonts.TryGetValue((size, bold), out var font))
        {
            font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            fonts.Add((size, bold), font);
        }
        return font;
    }

    public void Dispose()
    {
        foreach (var font in fonts.Values)
            font.Dispose();
    }
}

internal sealed class Canvas
{
    private static readonly Bitmap Brand = LoadBrand();
    private readonly Graphics graphics;
    private readonly FontCache fonts;

    public Canvas(Graphics graphics, FontCache fonts, float scaleX, float scaleY)
    {
        this.graphics = graphics;
        this.fonts = fonts;
        graphics.ScaleTransform(scaleX, scaleY);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
    }

    public void Text(string text, float x, float y, int size, Color color,
        bool bold = false, StringAlignment align = StringAlignment.Near)
    {
        using var brush = new SolidBrush(color);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = align,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap
        };
        graphics.DrawString(text, fonts.Get(size, bold), brush, x, y, format);
    }

    public void Rect(float x, float y, float w, float h, Color color)
    {
        using var brush = new SolidBrush(color);
        graphics.FillRectangle(brush, x, y, w, h);
    }

    public void Round(float x, float y, float w, float h, float radius, Color fill, Color edge = default)
    {
        using var path = new GraphicsPath();
        float d = radius * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        using var brush = new SolidBrush(fill);
        graphics.FillPath(brush, path);
        if (!edge.IsEmpty)
        {
            using var pen = new Pen(edge, 1.25f);
            graphics.DrawPath(pen, path);
        }
    }

    public void Dot(float x, float y, float radius, Color color)
    {
        using var brush = new SolidBrush(color);
        graphics.FillEllipse(brush, x - radius, y - radius, radius * 2, radius * 2);
    }

    public void Line(Color color, float width, params PointF[] points)
    {
        using var pen = new Pen(color, width)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        graphics.DrawLines(pen, points);
    }

    private static Bitmap LoadBrand()
    {
        using var stream = typeof(Canvas).Assembly.GetManifestResourceStream("SyncForge.png");
        using var image = Image.FromStream(stream);
        return new Bitmap(image);
    }

    public void Logo()
    {
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(Brand, 26, 11, 56, 56);
    }

    public void ResetArrow(Color color)
    {
        using var pen = new Pen(color, 1.9f);
        graphics.DrawArc(pen, 15, 14, 16, 16, -135, 294);
        Line(color, 1.9f, new(17, 11), new(17, 17), new(23, 17));
    }
}
