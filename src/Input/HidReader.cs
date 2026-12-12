using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace GuitarCheck.Input;

internal enum Connection { Offline, Ready, Busy, Unsupported }

internal sealed class HidReader : IDisposable
{
    private readonly GuitarProfile profile;
    private readonly Action<Connection> onConnection;
    private readonly Action<Sample> onReport;
    private readonly Thread thread;
    private readonly object sync = new();
    private SafeFileHandle? handle;
    private volatile bool stopping;

    public HidReader(GuitarProfile profile, Action<Connection> onConnection, Action<Sample> onReport)
    {
        this.profile = profile;
        this.onConnection = onConnection;
        this.onReport = onReport;
        thread = new Thread(Run) { IsBackground = true, Name = profile.Name };
        thread.Start();
    }

    private void Run()
    {
        while (!stopping)
        {
            try
            {
                string? path = FindInterface();
                if (path == null)
                    onConnection(Connection.Offline);
                else
                    Listen(path);
            }
            catch (IOException)
            {
                onConnection(Connection.Busy);
            }

            lock (sync)
            {
                if (!stopping)
                    Monitor.Wait(sync, 1000);
            }
        }
    }

    private void Listen(string path)
    {
        using var file = CreateFileW(path, GenericRead, FileShare.ReadWrite,
            IntPtr.Zero, FileMode.Open, 0, IntPtr.Zero);
        if (file.IsInvalid)
        {
            onConnection(Connection.Busy);
            return;
        }

        lock (sync)
        {
            if (stopping)
                return;
            handle = file;
        }

        try
        {
            onConnection(Connection.Ready);
            byte[] packet = new byte[512];
            while (!stopping && ReadFile(file, packet, packet.Length, out int length, IntPtr.Zero) && length > 0)
            {
                if (!profile.TryDecode(packet, length, out var sample))
                {
                    onConnection(Connection.Unsupported);
                    return;
                }
                onReport(sample);
            }
            onConnection(Connection.Offline);
        }
        finally
        {
            lock (sync)
                handle = null;
        }
    }

    private string? FindInterface()
    {
        Guid hidClass = new("4d1e55b2-f16f-11cf-88cb-001111000030");
        if (CM_Get_Device_Interface_List_SizeW(out uint size, ref hidClass, IntPtr.Zero, 0) != 0)
            throw new IOException();

        var names = new char[size];
        if (CM_Get_Device_Interface_ListW(ref hidClass, IntPtr.Zero, names, size, 0) != 0)
            throw new IOException();

        return new string(names).Split('\0').FirstOrDefault(profile.Matches);
    }

    public void Dispose()
    {
        lock (sync)
        {
            stopping = true;
            Monitor.Pulse(sync);
            if (handle != null)
                CancelIoEx(handle, IntPtr.Zero);
        }
        thread.Join(250);
    }

    private const uint GenericRead = 0x80000000;

    [DllImport("cfgmgr32.dll", ExactSpelling = true)]
    private static extern int CM_Get_Device_Interface_List_SizeW(
        out uint size, ref Guid deviceClass, IntPtr instance, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CM_Get_Device_Interface_ListW(
        ref Guid deviceClass, IntPtr instance, [Out] char[] list, uint size, uint flags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, FileShare share,
        IntPtr security, FileMode mode, uint flags, IntPtr template);

    [DllImport("kernel32.dll")]
    private static extern bool ReadFile(SafeFileHandle file, [Out] byte[] buffer, int size,
        out int read, IntPtr overlapped);

    [DllImport("kernel32.dll")]
    private static extern bool CancelIoEx(SafeFileHandle file, IntPtr overlapped);
}
