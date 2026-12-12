using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GuitarCheck.Diagnostics;
using static GuitarCheck.UI.Palette;

namespace GuitarCheck.UI;

internal sealed class DetailsWindow : Form
{
    private readonly FontCache fonts = new();

    public DetailsWindow(Language language, bool guide, Dashboard board, float scale)
    {
        int Px(int value) => (int)Math.Round(value * scale);
        string T(string fr, string en) => language.Pick(fr, en);
        Text = "SyncForge Guitar Check";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ShowInTaskbar = false;
        ShowIcon = false;
        MinimizeBox = MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Background;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(Px(650), Px(628));
        DoubleBuffered = true;

        var title = new Label
        {
            Text = guide ? T("Guide de démarrage", "Quick guide") : language.Heading(board),
            ForeColor = Primary,
            Font = fonts.Get(Px(24), true),
            AutoSize = true,
            Location = new Point(Px(24), Px(19))
        };
        Controls.Add(title);

        int top = Px(69);
        var sections = guide ? language.Guide() : language.Report(board);
        foreach (var section in sections)
        {
            var heading = new Label
            {
                AutoSize = true,
                ForeColor = Accent,
                Font = fonts.Get(Px(17), true),
                Location = new Point(Px(26), top),
                Text = section.Title
            };
            var body = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(Px(596), 0),
                Font = fonts.Get(Px(15), false),
                ForeColor = Primary,
                Text = section.Body,
                Location = new Point(Px(26), top + Px(26))
            };
            Controls.Add(heading);
            Controls.Add(body);
            top = body.Bottom + Px(15);
        }

        int footer = Math.Max(Px(551), top + Px(4));
        ClientSize = new Size(Px(650), footer + Px(68));

        var close = new PanelButton(fonts, new Size(130, 44),
            (c, hover) => PanelButton.Face(c, 130, T("Fermer", "Close"), guide, hover), Close)
        {
            Bounds = new Rectangle(Px(493), footer, Px(130), Px(44)),
            AccessibleName = T("Fermer", "Close")
        };
        Controls.Add(close);
        CancelButton = close;

        if (guide)
        {
            Controls.Add(new Label
            {
                Text = "VirtualVision Labs   ·   " + Language.Version,
                ForeColor = Muted,
                Font = fonts.Get(Px(14), false),
                AutoSize = true,
                Location = new Point(Px(24), footer + Px(12))
            });
            return;
        }

        string label = T("Copier le bilan", "Copy report");
        void Copy()
        {
            try
            {
                Clipboard.SetText(language.CopyText(board));
                label = T("Bilan copié", "Copied");
            }
            catch (ExternalException)
            {
                label = T("Réessayer", "Retry");
            }
            Invalidate(true);
        }
        Controls.Add(new PanelButton(fonts, new Size(195, 44),
            (c, hover) => PanelButton.Face(c, 195, label, true, hover), Copy)
        {
            Bounds = new Rectangle(Px(284), footer, Px(195), Px(44)),
            AccessibleName = label
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            fonts.Dispose();
    }
}
