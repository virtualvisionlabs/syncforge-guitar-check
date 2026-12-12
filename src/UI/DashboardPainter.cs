using System;
using System.Drawing;
using GuitarCheck.Diagnostics;
using GuitarCheck.Input;
using static System.Drawing.StringAlignment;
using static GuitarCheck.UI.Palette;

namespace GuitarCheck.UI;

internal sealed class DashboardPainter(Language language)
{
    public const int Width = 936;
    public const int Height = 666;
    private string T(string fr, string en) => language.Pick(fr, en);

    public void Draw(Canvas c, Dashboard board, int page)
    {
        c.Logo();
        c.Text("Sync", 90, 38, 28, Accent, true);
        c.Text("Forge", 152, 38, 28, Primary, true);
        c.Rect(245, 26, 1, 28, Edge);
        c.Text("Guitar Check", 267, 39, 22, Primary);
        c.Rect(32, 77, 872, 1, Edge);
        DrawControls(c, board.Guitars[page], board.Mode);
        DrawSignal(c, board);
        DrawFooter(c, board, page);
    }

    public void DrawDevice(Canvas c, InstrumentView guitar, bool selected, bool hover)
    {
        var profile = guitar.Profile;
        bool hero = profile == GuitarProfile.Hero;
        bool ready = guitar.Connection == Connection.Ready;
        Color border = selected ? Accent : hover ? Muted : Edge;
        Color status = guitar.Quiet || guitar.Connection is Connection.Busy or Connection.Unsupported
            ? Amber : ready ? Accent : Muted;

        c.Round(1, 1, 427, 68, 12, selected ? Rgb(0x142632) : Card, border);
        DrawConnector(c, hero, selected ? Accent : Muted);
        c.Text(profile.Name, 60, 23, 19, Primary, true);
        c.Text(hero ? "PlayStation 3" : "Rock Band 4", 61, 47, 14, Muted);
        c.Dot(289, 35, 4, status);
        c.Text(language.Status(guitar), 302, 34, 14, status, true);
    }

    private static void DrawConnector(Canvas c, bool usb, Color color)
    {
        if (usb)
        {
            c.Line(color, 2, new(30, 47), new(30, 23));
            c.Line(color, 2, new(26, 27), new(30, 22), new(34, 27));
            c.Line(color, 2, new(30, 41), new(22, 36), new(22, 31));
            c.Line(color, 2, new(30, 37), new(38, 32), new(38, 28));
            c.Dot(22, 31, 2.4f, color);
            c.Dot(30, 47, 3.2f, color);
            c.Rect(35.5f, 25, 5, 5, color);
        }
        else
            c.Line(color, 2.3f, new(21, 27), new(39, 42), new(30, 49), new(30, 21),
                new(39, 28), new(21, 43));
    }

    private void DrawControls(Canvas c, InstrumentView guitar, Mode mode)
    {
        c.Text(T("Commandes", "Controls"), 32, 198, 20, Primary, true);
        c.Text($"{guitar.Tested} / 7", (language.French ? 166 : 131), 200, 15, guitar.Tested == 7 ? Accent : Muted, true);
        if (guitar.Profile == GuitarProfile.Hero)
        {
            c.Text("Whammy", 476, 200, 14, Muted);
            int value = mode == Mode.Results ? guitar.PeakWhammy : guitar.Whammy;
            c.Round(557, 197, 127, 6, 3, Edge);
            if (value > 0)
                c.Rect(557, 197, 127 * value / 100f, 6, Accent);
            if (guitar.PeakWhammy > 0)
                c.Rect(556 + 127 * guitar.PeakWhammy / 100f, 194, 2, 12, Accent);
            c.Rect(707, 191, 1, 18, Edge);
        }
        c.Text(T("Accord max.", "Max chord"), 844, 199, 15, Muted, false, Far);
        c.Text($"{guitar.LongestChord} / 5", 903, 199, 16, Primary, true, Far);

        for (int i = 0; i < 5; i++)
        {
            int x = 32 + i * 177;
            bool lit = guitar.Lit(i);
            Color key = Frets[i];
            int count = guitar.Counts[i];
            c.Round(x, 230, 164, 87, 12, Rgb(0x080a0d));
            c.Round(x, 226, 164, 86, 12, lit ? key : Card, lit ? key : Edge);
            c.Round(x + 14, 238, 136, 6, 3, lit ? Background : key);
            c.Text(language.Control(guitar.Profile, i), x + 16, 275, 18, lit ? Background : Primary, true);
            c.Text(count.ToString(), x + 148, 274, count > 999 ? 17 : 24,
                lit ? Background : count > 0 ? key : Muted, true, Far);
        }

        for (int i = 5; i < 9; i++)
        {
            int x = 32 + (i - 5) * 221;
            bool lit = guitar.Lit(i);
            Color ink = lit ? Background : Primary;
            c.Round(x, 328, 209, 48, 10, lit ? Accent : Card, lit ? Accent : Edge);
            if (i < 7)
            {
                int dy = i == 5 ? -1 : 1;
                c.Line(ink, 1.8f, new(x + 24, 352 - 7 * dy), new(x + 24, 352 + 7 * dy));
                c.Line(ink, 1.8f, new(x + 18, 352 + dy), new(x + 24, 352 + 7 * dy), new(x + 30, 352 + dy));
            }
            string label = (i < 7 ? "Strum " : "") + language.Control(guitar.Profile, i);
            c.Text(label, x + (i < 7 ? 41 : 17), 351, 16, ink, true);
            c.Text(guitar.Counts[i].ToString(), x + 191, 351, 18,
                lit ? Background : guitar.Counts[i] == 0 ? Muted : Primary, true, Far);
        }
    }

    private void DrawSignal(Canvas c, Dashboard board)
    {
        c.Round(32, 401, 872, 169, 14, Rgb(0x16191e), Edge);
        c.Text("Signal", 52, 430, 19, Primary, true);
        c.Text(board.Mode == Mode.Live ? T("20 dernières secondes", "Last 20 seconds") : T("Test de 20 s", "20 s test"),
            189, 431, 14, Muted);
        c.Text(T("Msg/s", "Reports/s"), 658, 431, 14, Muted, false, Far);
        c.Text(T("Écart max.", "Max gap"), 791, 431, 14, Muted, false, Far);
        c.Text("> 50 ms", 882, 431, 14, Muted, false, Far);
        c.Rect(52, 454, 832, 1, Edge);

        for (int row = 0; row < 2; row++)
        {
            var device = board.Guitars[row];
            var stats = device.Signal;
            int y = 483 + row * 52;
            bool data = stats.Reports > 0;
            c.Text(device.Profile.Name, 52, y, 15, data ? Primary : Muted, true);
            for (int i = 0; i < stats.Buckets.Length; i++)
            {
                int x = 190 + i * 4;
                int h = Math.Min(32, stats.Buckets[i] * 3 / 2);
                Color color = stats.Gaps[i] && data ? Amber : h > 0 ? Rgb(0x66bce9) : Rgb(0x363d47);
                h = Math.Max(h, 2);
                c.Rect(x, y + 15 - h, 2.7f, h, color);
            }

            string rate = data && stats.Duration > 250 ? language.Decimal(stats.Rate) : "–";
            string gap = stats.LongestGap >= 1000
                ? language.Decimal(stats.LongestGap / 1000) + " s"
                : language.Decimal(stats.LongestGap) + " ms";
            Color warning = data && stats.GapCount > 0 ? Amber : Primary;
            c.Text(rate, 658, y, 17, data ? Primary : Muted, true, Far);
            c.Text(data ? gap : "–", 791, y, 17, data ? warning : Muted, true, Far);
            c.Text(data ? stats.GapCount.ToString() : "–", 882, y, 17, data ? warning : Muted, true, Far);
        }
    }

    private void DrawFooter(Canvas c, Dashboard board, int page)
    {
        string mode = board.Mode switch
        {
            Mode.Live => T("En direct", "Live"),
            Mode.Testing => T("Test en cours", "Testing") + "   " + (int)(board.Elapsed / 1000) + " / 20 s",
            _ => T("Test terminé", "Test complete")
        };

        c.Dot(38, 604, 4.5f, Accent);
        c.Text(mode, 53, 603, 16, Primary, true);
        c.Text(language.Hint(board.Guitars[page], board.Mode), 33, 630, 15, Muted);
        if (board.Mode == Mode.Testing)
            c.Rect(0, Height - 4, (float)(Width * board.Elapsed / SignalWindow.DurationMs), 4, Accent);
    }
}
