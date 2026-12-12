using System;
using System.Linq;
using GuitarCheck.Diagnostics;
using GuitarCheck.Input;
using GuitarCheck.UI;

namespace GuitarCheck.Tests;

internal static class Program
{
    private static int Main()
    {
        Action[] cases =
        [
            InterfaceSelection, PacketValidation, HeroButtons, StratButtons, StrumDirections,
            HeldChord, CountEachEdge, ResetWhileHeld, DisconnectAndResume, IdleClearsLights,
            ThresholdIsStrict, IncludeTrailingSilence, TrimRollingHistory, NoReports, LateArrival,
            FixedTestDeadline, DeviceIndependence, LocalizedReport
        ];

        int failed = 0;
        foreach (var test in cases)
        {
            try
            {
                test();
                Console.WriteLine("PASS  " + test.Method.Name);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL  " + test.Method.Name + "  " + ex.Message);
                failed++;
            }
        }
        Console.WriteLine($"{cases.Length - failed}/{cases.Length} passed.");
        return failed == 0 ? 0 : 1;
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!Equals(expected, actual))
            throw new InvalidOperationException($"Expected {expected}, got {actual}.");
    }

    private static void InterfaceSelection()
    {
        Equal(true, GuitarProfile.Hero.Matches(@"\\?\HID#VID_12BA&PID_0100#example"));
        Equal(false, GuitarProfile.Hero.Matches(@"\\?\HID#VID_12BA&PID_0101#example"));
        const string bluetooth = @"\\?\HID#example_VID&00020738_PID&8261&Col";
        Equal(true, GuitarProfile.Strat.Matches(bluetooth + "01#example"));
        Equal(false, GuitarProfile.Strat.Matches(bluetooth + "02#example"));
        Equal(false, GuitarProfile.Strat.Matches(bluetooth + "03#example"));
    }

    private static void PacketValidation()
    {
        Equal(false, GuitarProfile.Hero.TryDecode(new byte[7], 28, out _));
        Equal(false, GuitarProfile.Strat.TryDecode(new byte[78], 78, out _));
        Equal(false, GuitarProfile.Hero.TryDecode(new byte[28], 27, out _));
        Equal(false, GuitarProfile.Hero.TryDecode(Array.Empty<byte>(), 0, out _));
    }

    private static Sample Decode(GuitarProfile guitar, byte[] data)
    {
        Equal(true, guitar.TryDecode(data, data.Length, out var sample));
        return sample;
    }

    private static void HeroButtons()
    {
        var packet = new byte[28];
        packet[3] = 15;
        packet[6] = 128;
        Equal(Buttons.None, Decode(GuitarProfile.Hero, packet).Buttons);
        int[] masks = [2, 4, 1, 8, 16, 512, 256];
        for (int i = 0; i < masks.Length; i++)
        {
            packet[1] = (byte)masks[i];
            packet[2] = (byte)(masks[i] >> 8);
            Equal(Keys[i], Decode(GuitarProfile.Hero, packet).Buttons);
        }
        Equal(0, Decode(GuitarProfile.Hero, packet).Whammy);
        packet[6] = 255;
        Equal(100, Decode(GuitarProfile.Hero, packet).Whammy);
    }

    private static readonly Buttons[] Keys = [Buttons.Green, Buttons.Red, Buttons.Yellow,
        Buttons.Blue, Buttons.Orange, Buttons.Start, Buttons.Select];

    private static void StratButtons()
    {
        var packet = new byte[78];
        packet[0] = 1;
        packet[5] = 8;
        Equal(Buttons.None, Decode(GuitarProfile.Strat, packet).Buttons);
        int[] masks = [0x20, 0x40, 0x80, 0x10, 0x100, 0x2000, 0x1000];
        for (int i = 0; i < masks.Length; i++)
        {
            packet[5] = (byte)(8 | masks[i]);
            packet[6] = (byte)(masks[i] >> 8);
            Equal(Keys[i], Decode(GuitarProfile.Strat, packet).Buttons);
        }
    }

    private static void StrumDirections()
    {
        var packet = new byte[78];
        packet[0] = 1;
        foreach (int hat in Enumerable.Range(0, 9))
        {
            packet[5] = (byte)(hat | 0x20);
            var expected = hat is 7 or 0 or 1 ? Buttons.Up : hat is 3 or 4 or 5 ? Buttons.Down : Buttons.None;
            Equal(Buttons.Green | expected, Decode(GuitarProfile.Strat, packet).Buttons);
        }
    }

    private static void HeldChord()
    {
        var d = new Instrument(GuitarProfile.Hero);
        for (int i = 0; i < 200; i++)
            d.Accept(new Sample(Buttons.Green | Buttons.Red | Buttons.Up | Buttons.Start, 0), i);
        var view = d.Snapshot(200, false);
        Equal(2, view.LongestChord);
        Equal(3, view.Tested);
        Equal(1, view.Counts[0]);
        Equal(1, view.Counts[5]);
        Equal(1, view.Counts[7]);
    }

    private static void CountEachEdge()
    {
        var d = new Instrument(GuitarProfile.Strat);
        for (int i = 0; i < 10; i++)
            d.Accept(new Sample(i % 2 == 0 ? Buttons.Up : Buttons.Down, 0), 12 * i);
        var view = d.Snapshot(120, false);
        Equal(5, view.Counts[5]);
        Equal(5, view.Counts[6]);
    }

    private static void ResetWhileHeld()
    {
        var s = new Session();
        s.Connect(0, Connection.Ready);
        var green = new Sample(Buttons.Green, 0);
        s.Receive(0, green);
        s.Reset(true);
        s.Receive(0, green);
        Equal(0, s.Snapshot().Guitars[0].Counts[0]);
        s.Receive(0, default);
        s.Receive(0, green);
        Equal(1, s.Snapshot().Guitars[0].Counts[0]);
    }

    private static void DisconnectAndResume()
    {
        var d = new Instrument(GuitarProfile.Hero);
        d.Connect(Connection.Ready, 0);
        d.Accept(new Sample(Buttons.Green, 10), 5);
        d.Connect(Connection.Offline, 15);
        Equal(false, d.Snapshot(15, false).Lit(0));
        d.Connect(Connection.Ready, 290);
        d.Accept(new Sample(Buttons.Green, 0), 305);
        var view = d.Snapshot(310, false);
        Equal(2, view.Counts[0]);
        Equal(1, view.Disconnects);
        Equal(300d, view.Signal.LongestGap);
    }

    private static void IdleClearsLights()
    {
        var d = new Instrument(GuitarProfile.Hero);
        d.Connect(Connection.Ready, 0);
        d.Accept(new Sample(Buttons.Green, 90), 5);
        var view = d.Snapshot(2000, false);
        Equal(true, view.Quiet);
        Equal(false, view.Lit(0));
        Equal(0, view.Whammy);
        Equal(90, view.PeakWhammy);
    }

    private static void ThresholdIsStrict()
    {
        var w = new SignalWindow();
        w.Record(0);
        w.Record(50);
        Equal(0, w.Measure(100).GapCount);
        w.Record(100.1);
        Equal(1, w.Measure(110).GapCount);
    }

    private static void IncludeTrailingSilence()
    {
        var w = new SignalWindow();
        w.Open(0);
        w.Record(100);
        w.Record(110);
        var stats = w.Measure(1000);
        Equal(2, stats.GapCount);
        Equal(890d, stats.LongestGap);
        Equal(2d, stats.Rate);
    }

    private static void TrimRollingHistory()
    {
        var w = new SignalWindow();
        for (int i = 0; i < 3000; i++)
            w.Record(i * 10);
        var stats = w.Measure(30000);
        Equal(2000, stats.Reports);
        Equal(100d, stats.Rate);
        Equal(true, stats.Buckets.All(n => n == 20));
        Equal(0, stats.GapCount);
    }

    private static void NoReports()
    {
        var instrument = new Instrument(GuitarProfile.Hero);
        instrument.Connect(Connection.Ready, 0);
        var view = instrument.Snapshot(20_000, true);
        Equal(0, view.Signal.Reports);
        Equal(true, view.Quiet);
        Equal(false, view.Active);
    }

    private static void LateArrival()
    {
        double now = 0;
        var session = new Session(() => now);
        session.Reset(true);
        now = 19_000;
        session.Connect(1, Connection.Ready);
        session.Receive(1, default);
        now = 20_000;
        Equal(1000d, session.Snapshot().Guitars[1].Signal.Duration);
    }

    private static void FixedTestDeadline()
    {
        double now = 0;
        var session = new Session(() => now);
        session.Connect(0, Connection.Ready);
        session.Reset(true);
        now = 19_999;
        session.Receive(0, new Sample(Buttons.Up, 0));
        Equal(Mode.Testing, session.Snapshot().Mode);
        now = 20_000;
        session.Receive(0, new Sample(Buttons.Down, 0));
        session.Connect(0, Connection.Offline);
        now = 65_000;
        var board = session.Snapshot();
        Equal(Mode.Results, board.Mode);
        Equal(20_000d, board.Elapsed);
        Equal(1, board.Guitars[0].Counts[5]);
        Equal(0, board.Guitars[0].Counts[6]);
        Equal(Connection.Ready, board.Guitars[0].Connection);
        session.Reset(false);
        Equal(Connection.Offline, session.Snapshot().Guitars[0].Connection);
    }

    private static void DeviceIndependence()
    {
        var s = new Session();
        s.Connect(0, Connection.Ready);
        s.Connect(1, Connection.Ready);
        s.Receive(0, new Sample(Buttons.Green, 0));
        s.Receive(1, new Sample(Buttons.Blue, 0));
        var guitars = s.Snapshot().Guitars;
        Equal(0, guitars[0].Counts[3]);
        Equal(1, guitars[1].Counts[3]);
        Equal(0, guitars[1].Counts[0]);
    }

    private static void LocalizedReport()
    {
        double now = 0;
        var s = new Session(() => now);
        s.Connect(1, Connection.Ready);
        s.Receive(1, new Sample(Buttons.Frets | Buttons.Up, 0));
        now = 1500;
        var language = new Language { French = true };
        string fr = language.CopyText(s.Snapshot());
        Equal(true, fr.Contains("Vert 1") && fr.Contains("1,5 s"));
        language.French = false;
        string en = language.CopyText(s.Snapshot());
        Equal(true, en.Contains("Green 1") && en.Contains("1.5 s"));
        Equal(false, en.Contains(Environment.CurrentDirectory));
        Equal(false, fr.Contains(@"\\?\"));
    }
}
