using System;
using System.Windows.Forms;
using GuitarCheck.Diagnostics;
using GuitarCheck.Input;
using GuitarCheck.UI;

namespace GuitarCheck;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var session = new Session();
        using var hero = new HidReader(GuitarProfile.Hero,
            state => session.Connect(0, state), sample => session.Receive(0, sample));
        using var strat = new HidReader(GuitarProfile.Strat,
            state => session.Connect(1, state), sample => session.Receive(1, sample));
        using var window = new MainWindow(session);
        Application.Run(window);
    }
}
