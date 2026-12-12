using System;

namespace GuitarCheck.Input;

[Flags]
internal enum Buttons
{
    None = 0,
    Green = 1 << 0,
    Red = 1 << 1,
    Yellow = 1 << 2,
    Blue = 1 << 3,
    Orange = 1 << 4,
    Up = 1 << 5,
    Down = 1 << 6,
    Start = 1 << 7,
    Select = 1 << 8,
    Frets = Green | Red | Yellow | Blue | Orange
}

internal readonly struct Sample(Buttons buttons, int whammy)
{
    public Buttons Buttons { get; } = buttons;
    public int Whammy { get; } = whammy;
}

internal sealed class GuitarProfile
{
    public static readonly GuitarProfile Hero = new(
        "Guitar Hero", "PS3", "12BA:0100", "#vid_12ba&pid_0100#", 28, 0);

    public static readonly GuitarProfile Strat = new(
        "Stratocaster", "Rock Band 4", "0738:8261", "_vid&00020738_pid&8261&col01#", 78, 1);

    public string Name { get; }
    public string Model { get; }
    public string HardwareId { get; }
    public int ReportSize { get; }

    private readonly string interfaceId;
    private readonly byte reportId;

    private GuitarProfile(string name, string model, string id, string interfaceId, int size, byte reportId)
    {
        Name = name;
        Model = model;
        HardwareId = id;
        ReportSize = size;
        this.interfaceId = interfaceId;
        this.reportId = reportId;
    }

    // The Bluetooth device also exposes two non-gamepad collections.
    public bool Matches(string path) =>
        path.IndexOf(interfaceId, StringComparison.OrdinalIgnoreCase) >= 0;

    public bool TryDecode(byte[] data, int length, out Sample sample)
    {
        sample = default;
        if (length != ReportSize || data.Length < length || data[0] != reportId)
            return false;

        sample = this == Hero ? DecodeHero(data) : DecodeStrat(data);
        return true;
    }

    private static Sample DecodeHero(byte[] data)
    {
        int keys = data[1] | (data[2] << 8);
        Buttons buttons = Strum(data[3]);
        if ((keys & 0x002) != 0) buttons |= Buttons.Green;
        if ((keys & 0x004) != 0) buttons |= Buttons.Red;
        if ((keys & 0x001) != 0) buttons |= Buttons.Yellow;
        if ((keys & 0x008) != 0) buttons |= Buttons.Blue;
        if ((keys & 0x010) != 0) buttons |= Buttons.Orange;
        if ((keys & 0x200) != 0) buttons |= Buttons.Start;
        if ((keys & 0x100) != 0) buttons |= Buttons.Select;
        return new Sample(buttons, Math.Max(0, data[6] - 128) * 100 / 127);
    }

    private static Sample DecodeStrat(byte[] data)
    {
        Buttons buttons = Strum(data[5]);
        if ((data[5] & 0x20) != 0) buttons |= Buttons.Green;
        if ((data[5] & 0x40) != 0) buttons |= Buttons.Red;
        if ((data[5] & 0x80) != 0) buttons |= Buttons.Yellow;
        if ((data[5] & 0x10) != 0) buttons |= Buttons.Blue;
        if ((data[6] & 0x01) != 0) buttons |= Buttons.Orange;
        if ((data[6] & 0x20) != 0) buttons |= Buttons.Start;
        if ((data[6] & 0x10) != 0) buttons |= Buttons.Select;
        return new Sample(buttons, 0);
    }

    private static Buttons Strum(int hat) => (hat & 15) switch
    {
        7 or 0 or 1 => Buttons.Up,
        3 or 4 or 5 => Buttons.Down,
        _ => Buttons.None
    };
}
