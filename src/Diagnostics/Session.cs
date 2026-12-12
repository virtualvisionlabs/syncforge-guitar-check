using System;
using System.Diagnostics;
using GuitarCheck.Input;

namespace GuitarCheck.Diagnostics;

internal enum Mode { Live, Testing, Results }

internal sealed class Dashboard(Mode mode, double elapsed, InstrumentView hero, InstrumentView strat)
{
    public Mode Mode { get; } = mode;
    public double Elapsed { get; } = elapsed;
    public InstrumentView[] Guitars { get; } = [hero, strat];
}

internal sealed class Session
{
    private readonly object sync = new();
    private readonly Func<double> clock;
    private readonly Connection[] connections = new Connection[2];
    private readonly Buttons[] held = new Buttons[2];
    private readonly Instrument[] instruments = new Instrument[2];
    private double started;
    private bool timed;

    public Session(Func<double>? clock = null)
    {
        this.clock = clock ?? (() => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency);
        Reset(false);
    }

    public void Reset(bool timed)
    {
        lock (sync)
        {
            started = clock();
            this.timed = timed;
            instruments[0] = new Instrument(GuitarProfile.Hero);
            instruments[1] = new Instrument(GuitarProfile.Strat);
            for (int i = 0; i < instruments.Length; i++)
                instruments[i].Connect(connections[i], 0, held[i]);
        }
    }

    private bool Complete(double elapsed) => timed && elapsed >= SignalWindow.DurationMs;

    public void Connect(int index, Connection state)
    {
        lock (sync)
        {
            if (connections[index] == state)
                return;

            connections[index] = state;
            held[index] = Buttons.None;
            double elapsed = clock() - started;
            if (!Complete(elapsed))
                instruments[index].Connect(state, elapsed);
        }
    }

    public void Receive(int index, Sample sample)
    {
        lock (sync)
        {
            // Keep the physical state current even while displaying a completed run.
            held[index] = sample.Buttons;
            double elapsed = clock() - started;
            if (!Complete(elapsed))
                instruments[index].Accept(sample, elapsed);
        }
    }

    public Dashboard Snapshot()
    {
        lock (sync)
        {
            double elapsed = clock() - started;
            bool done = Complete(elapsed);
            if (done)
                elapsed = SignalWindow.DurationMs;
            Mode mode = done ? Mode.Results : timed ? Mode.Testing : Mode.Live;
            return new Dashboard(mode, elapsed,
                instruments[0].Snapshot(elapsed, done), instruments[1].Snapshot(elapsed, done));
        }
    }
}
