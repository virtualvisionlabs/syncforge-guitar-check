using System;
using System.Collections.Generic;

namespace GuitarCheck.Diagnostics;

internal sealed class SignalWindow
{
    public const int DurationMs = 20_000;
    public const int GapThresholdMs = 50;
    public const int BucketCount = 100;
    private const int BucketMs = DurationMs / BucketCount;

    private readonly Queue<double> times = new();
    private double? opened;

    public void Open(double now) => opened ??= now;

    public void Record(double now)
    {
        Open(now);
        Trim(now);
        times.Enqueue(now);
    }

    private void Trim(double now)
    {
        while (times.Count > 0 && times.Peek() < now - DurationMs)
            times.Dequeue();
    }

    public SignalStats Measure(double now)
    {
        Trim(now);
        var stats = new SignalStats();
        if (opened == null)
            return stats;

        double start = Math.Max(opened.Value, now - DurationMs);
        stats.Duration = now - start;
        stats.Reports = times.Count;

        // Anchor the chart to the right. A short run fills only its elapsed part.
        double previous = start;
        foreach (double time in times)
        {
            int index = (int)((time - now + DurationMs) / BucketMs);
            index = Math.Min(BucketCount - 1, index);
            stats.Buckets[index]++;
            stats.AddInterval(time - previous, index);
            previous = time;
        }

        // A stalled receiver may never deliver another packet to close this gap.
        stats.AddInterval(now - previous, BucketCount - 1);
        return stats;
    }
}

internal sealed class SignalStats
{
    public int[] Buckets { get; } = new int[SignalWindow.BucketCount];
    public bool[] Gaps { get; } = new bool[SignalWindow.BucketCount];
    public double Duration { get; set; }
    public int Reports { get; set; }
    public int GapCount { get; private set; }
    public double LongestGap { get; private set; }
    public double Rate => Duration > 0 ? 1000 * Reports / Duration : 0;

    public void AddInterval(double elapsed, int bucket)
    {
        LongestGap = Math.Max(LongestGap, elapsed);
        if (elapsed > SignalWindow.GapThresholdMs)
        {
            GapCount++;
            Gaps[bucket] = true;
        }
    }
}
