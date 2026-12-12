using System;
using System.Drawing;
using System.Windows.Forms;
using GuitarCheck.Diagnostics;
using GuitarCheck.Input;
using static GuitarCheck.UI.Palette;

namespace GuitarCheck.UI;

internal sealed class MainWindow : Form
{
    private readonly Session session;
    private readonly Language language = new();
    private readonly FontCache fonts = new();
    private readonly DashboardPainter painter;
    private readonly Timer refresh = new() { Interval = 40 };
    private readonly ToolTip hints = new();
    private readonly PanelButton[] devices = new PanelButton[2];
    private readonly PanelButton french, english, help, reset, report, test;
    private Dashboard board;
    private int selected;
    private bool pinned;
    private double lastPaint;

    public MainWindow(Session session)
    {
        this.session = session;
        painter = new DashboardPainter(language);
        board = session.Snapshot();
        Text = "SyncForge Guitar Check";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        DoubleBuffered = true;
        BackColor = Background;
        KeyPreview = true;

        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        using var desktop = Graphics.FromHwnd(IntPtr.Zero);
        float fit = Math.Min((area.Width - 36f) / DashboardPainter.Width,
            (area.Height - 65f) / DashboardPainter.Height);
        float scale = Math.Min(desktop.DpiX / 96f, fit);
        ClientSize = new Size(ScalePixel(DashboardPainter.Width, scale), ScalePixel(DashboardPainter.Height, scale));

        for (int i = 0; i < devices.Length; i++)
        {
            int page = i;
            devices[i] = Add(32 + page * 443, 97, 429, 70,
                (c, hover) => painter.DrawDevice(c, board.Guitars[page], selected == page, hover),
                () => Choose(page));
        }
        reset = Add(481, 594, 46, 44, DrawReset, () => Restart(false));
        report = Add(538, 594, 148, 44, (c, hover) =>
            PanelButton.Face(c, 148, language.Pick("Bilan", "Report"), false, hover), () => Details(false));
        test = Add(697, 594, 207, 44, (c, hover) =>
            PanelButton.Face(c, 207, TestLabel, true, hover), ToggleTest);
        french = Add(751, 22, 46, 36, (c, hover) => DrawLanguage(c, hover, true), () => ChangeLanguage(true));
        english = Add(799, 22, 46, 36, (c, hover) => DrawLanguage(c, hover, false), () => ChangeLanguage(false));
        help = Add(868, 22, 36, 36, DrawHelp, () => Details(true));
        UpdateLabels();
        refresh.Tick += (_, _) => RefreshBoard(false);
        Shown += (_, _) => refresh.Start();
    }

    private static int ScalePixel(int value, float scale) => (int)Math.Round(value * scale);

    private PanelButton Add(int x, int y, int w, int h, Action<Canvas, bool> draw, Action click)
    {
        float sx = ClientSize.Width / (float)DashboardPainter.Width;
        float sy = ClientSize.Height / (float)DashboardPainter.Height;
        var button = new PanelButton(fonts, new Size(w, h), draw, click)
        {
            Bounds = new Rectangle(ScalePixel(x, sx), ScalePixel(y, sy), ScalePixel(w, sx), ScalePixel(h, sy)),
            TabIndex = Controls.Count
        };
        Controls.Add(button);
        return button;
    }

    private string TestLabel => board.Mode switch
    {
        Mode.Testing => language.Pick("Annuler", "Cancel"),
        Mode.Results => language.Pick("Refaire le test", "Test again"),
        _ => language.Pick("Tester 20 secondes", "Run 20 s test")
    };

    private void UpdateLabels()
    {
        french.AccessibleName = "Français";
        english.AccessibleName = "English";
        help.AccessibleName = "Guide";
        test.AccessibleName = TestLabel;
        report.AccessibleName = language.Pick("Afficher le bilan", "View report");
        reset.AccessibleName = board.Mode == Mode.Live
            ? language.Pick("Remettre à zéro", "Reset counters")
            : language.Pick("Retour au direct", "Return to live mode");
        hints.SetToolTip(reset, reset.AccessibleName + "  (R)");
        hints.SetToolTip(help, help.AccessibleName + "  (F1)");
        hints.SetToolTip(french, "Français  (L)");
        hints.SetToolTip(english, "English  (L)");
    }

    private void RefreshBoard(bool force = true)
    {
        if (WindowState == FormWindowState.Minimized)
            return;

        Dashboard previous = board;
        board = session.Snapshot();
        if (previous.Mode != board.Mode)
        {
            UpdateLabels();
            force = true;
        }

        var other = board.Guitars[1 - selected];
        var current = board.Guitars[selected];
        if (!pinned && !current.Active && (other.Active ||
            (current.Connection != Connection.Ready && other.Connection == Connection.Ready)))
        {
            selected = 1 - selected;
            force = true;
        }

        for (int i = 0; i < devices.Length; i++)
        {
            var guitar = board.Guitars[i];
            string label = guitar.Profile.Name + " · " + language.Status(guitar);
            if (devices[i].AccessibleName != label)
            {
                devices[i].AccessibleName = label;
                devices[i].Invalidate();
            }
        }

        // Idle controllers can send hundreds of reports while the display is unchanged.
        if (force || board.Elapsed - lastPaint >= 200 ||
            board.Guitars[selected].ControlsChanged(previous.Guitars[selected]))
        {
            lastPaint = board.Elapsed;
            Invalidate(force);
        }

        if (board.Mode == Mode.Results)
            refresh.Stop();
    }

    private void Choose(int page)
    {
        pinned = true;
        selected = page;
        RefreshBoard();
    }

    private void ChangeLanguage(bool useFrench)
    {
        language.French = useFrench;
        UpdateLabels();
        RefreshBoard();
    }

    private void Restart(bool timed)
    {
        session.Reset(timed);
        refresh.Start();
        RefreshBoard();
    }

    private void ToggleTest() => Restart(board.Mode != Mode.Testing);

    private void Details(bool guide)
    {
        refresh.Stop();
        using var dialog = new DetailsWindow(language, guide, session.Snapshot(), ClientSize.Width / (float)DashboardPainter.Width);
        dialog.ShowDialog(this);
        refresh.Start();
        RefreshBoard();
    }

    private void DrawLanguage(Canvas c, bool hover, bool isFrench)
    {
        bool selected = language.French == isFrench;
        c.Round(1, 1, 44, 34, 8, selected ? Edge : hover ? Card : Background);
        c.Text(isFrench ? "FR" : "EN", 23, 17, 13, selected ? Primary : Muted, true, StringAlignment.Center);
    }

    private static void DrawReset(Canvas c, bool hover)
    {
        c.Round(1, 1, 44, 42, 10, hover ? Edge : Card, Edge);
        c.ResetArrow(Primary);
    }

    private static void DrawHelp(Canvas c, bool hover)
    {
        c.Round(1, 1, 34, 34, 17, hover ? Edge : Background, Edge);
        c.Text("?", 18, 17, 17, Primary, true, StringAlignment.Center);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var c = new Canvas(e.Graphics, fonts, ClientSize.Width / (float)DashboardPainter.Width,
            ClientSize.Height / (float)DashboardPainter.Height);
        painter.Draw(c, board, selected);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.D1: Choose(0); break;
            case Keys.D2: Choose(1); break;
            case Keys.L: ChangeLanguage(!language.French); break;
            case Keys.R: Restart(false); break;
            case Keys.T: ToggleTest(); break;
            case Keys.F1: Details(true); break;
            case Keys.B: Details(false); break;
            case Keys.Escape when board.Mode != Mode.Live: Restart(false); break;
            default: base.OnKeyDown(e); return;
        }
        e.SuppressKeyPress = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            refresh.Dispose();
            hints.Dispose();
            fonts.Dispose();
        }
        base.Dispose(disposing);
    }
}
