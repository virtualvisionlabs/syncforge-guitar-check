using System;
using System.Linq;
using GuitarCheck.Input;

namespace GuitarCheck.Diagnostics;

internal sealed class Instrument(GuitarProfile profile)
{
    private const int ControlCount = 9;
    private const int HighlightMs = 105;
    private const int IdleMs = 1500;
    private readonly int[] counts = new int[ControlCount];
    private readonly double[] highlights = new double[ControlCount];
    private readonly SignalWindow window = new();
    private Connection connection;
    private Buttons held;
    private double? lastReport;
    private double? opened;
    private int longestChord;
    private int whammy;
    private int peakWhammy;
    private int disconnects;

    public void Connect(Connection value, double now, Buttons initial = Buttons.None)
    {
        if (connection == Connection.Ready && value != Connection.Ready)
            disconnects++;
        connection = value;
        held = initial;
        whammy = 0;
        lastReport = null;
        opened = null;
        Array.Clear(highlights, 0, highlights.Length);
        if (value == Connection.Ready)
        {
            opened = now;
            window.Open(now);
        }
    }

    public void Accept(Sample sample, double now)
    {
        window.Record(now);
        lastReport = now;
        whammy = sample.Whammy;
        peakWhammy = Math.Max(peakWhammy, whammy);
        Buttons pressed = sample.Buttons & ~held;
        held = sample.Buttons;

        for (int i = 0; i < ControlCount; i++)
        {
            if (((int)pressed & (1 << i)) != 0)
            {
                counts[i]++;
                highlights[i] = now + HighlightMs;
            }
        }

        int chord = 0;
        for (int frets = (int)(held & Buttons.Frets); frets != 0; frets &= frets - 1)
            chord++;
        longestChord = Math.Max(chord, longestChord);
    }

    public InstrumentView Snapshot(double now, bool frozen)
    {
        bool quiet = opened.HasValue && now - (lastReport ?? opened.Value) >= IdleMs;
        var lit = Buttons.None;
        if (!frozen && !quiet)
        {
            lit = held;
            for (int i = 0; i < highlights.Length; i++)
                if (highlights[i] > now)
                    lit |= (Buttons)(1 << i);
        }

        return new InstrumentView(profile, connection, quiet, lit, (int[])counts.Clone(),
            longestChord, frozen || quiet ? 0 : whammy, peakWhammy, disconnects, window.Measure(now));
    }
}

internal sealed class InstrumentView(GuitarProfile profile, Connection connection, bool quiet,
    Buttons lit, int[] counts, int chord, int whammy, int peakWhammy, int disconnects, SignalStats signal)
{
    public GuitarProfile Profile { get; } = profile;
    public Connection Connection { get; } = connection;
    public bool Quiet { get; } = quiet;
    public int[] Counts { get; } = counts;
    public int LongestChord { get; } = chord;
    public int Whammy { get; } = whammy;
    public int PeakWhammy { get; } = peakWhammy;
    public int Disconnects { get; } = disconnects;
    public SignalStats Signal { get; } = signal;
    public int Tested => Counts.Take(7).Count(c => c > 0);
    public bool Active => Counts.Any(c => c > 0) || PeakWhammy > 0;
    private Buttons Highlighted { get; } = lit;
    public bool Lit(int index) => ((int)Highlighted & (1 << index)) != 0;

    public bool ControlsChanged(InstrumentView prior) =>
        Highlighted != prior.Highlighted || Whammy != prior.Whammy || !Counts.SequenceEqual(prior.Counts);
}
