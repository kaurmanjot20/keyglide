using System.Runtime.InteropServices;

namespace KeyGlide.Windows;

/// <summary>Raw Input listener for precision touchpads. Feed it the window messages of the registered window.</summary>
public sealed class TouchpadInput
{
    private const ushort DigitizerPage = 0x0D, TouchpadUsage = 0x05;

    // Null value: a touchpad whose descriptor we cannot use.
    private readonly Dictionary<nint, TouchpadDevice?> _devices = [];

    public event Action<TouchpadDevice, byte[]>? Report;
    public event Action? DevicesChanged;

    public TouchpadDevice? FirstDevice => _devices.Values.FirstOrDefault(d => d is not null);

    /// <summary>Returns false if Windows refused the registration.</summary>
    public bool Register(nint window)
    {
        Native.RawInputDeviceRegistration[] registration =
        [
            new()
            {
                UsagePage = DigitizerPage,
                Usage = TouchpadUsage,
                Flags = Native.RidevInputSink | Native.RidevDevNotify,
                Target = window,
            },
        ];
        if (!Native.RegisterRawInputDevices(registration, 1, (uint)Marshal.SizeOf<Native.RawInputDeviceRegistration>()))
            return false;

        AddConnected();
        return true;
    }

    public void ProcessMessage(int message, nint wParam, nint lParam)
    {
        if (message == Native.WmInput) Read(lParam);
        else if (message == Native.WmInputDeviceChange)
        {
            if (wParam == Native.GidcArrival) Device(lParam);
            else if (wParam == Native.GidcRemoval) _devices.Remove(lParam);
            DevicesChanged?.Invoke();
        }
    }

    private void AddConnected()
    {
        var entrySize = (uint)Marshal.SizeOf<Native.RawInputDeviceListEntry>();
        uint count = 0;
        Native.GetRawInputDeviceList(null, ref count, entrySize);
        var list = new Native.RawInputDeviceListEntry[count];
        var read = Native.GetRawInputDeviceList(list, ref count, entrySize);
        if (read == uint.MaxValue) return;

        foreach (var entry in list.Take((int)read).Where(e => e.Type == Native.RimTypeHid))
        {
            var info = new Native.DeviceInfo { Size = 32 };
            uint size = 32;
            if (Native.GetRawInputDeviceInfo(entry.Device, Native.RidiDeviceInfo, ref info, ref size) != uint.MaxValue
                && info is { UsagePage: DigitizerPage, Usage: TouchpadUsage })
                Device(entry.Device);
        }
    }

    private TouchpadDevice? Device(nint handle)
    {
        if (_devices.TryGetValue(handle, out var known)) return known;

        uint size = 0;
        Native.GetRawInputDeviceInfo(handle, Native.RidiPreparsedData, (byte[]?)null, ref size);
        var preparsed = new byte[size];
        if (size == 0 || Native.GetRawInputDeviceInfo(handle, Native.RidiPreparsedData, preparsed, ref size) == uint.MaxValue)
            return null;

        return _devices[handle] = TouchpadDevice.Create(preparsed);
    }

    private void Read(nint rawInput)
    {
        var headerSize = Marshal.SizeOf<Native.RawInputHeader>();
        uint size = 0;
        Native.GetRawInputData(rawInput, Native.RidInput, null, ref size, (uint)headerSize);
        if (size < headerSize + 8) return;
        var data = new byte[size];
        if (Native.GetRawInputData(rawInput, Native.RidInput, data, ref size, (uint)headerSize) == uint.MaxValue) return;

        var type = BitConverter.ToUInt32(data, 0);
        var handle = (nint)BitConverter.ToInt64(data, 8);
        if (type != Native.RimTypeHid || Device(handle) is not { } device) return;

        // RAWHID: dwSizeHid, dwCount, then dwCount reports of dwSizeHid bytes each.
        var reportSize = BitConverter.ToInt32(data, headerSize);
        var reportCount = BitConverter.ToInt32(data, headerSize + 4);
        for (var i = 0; i < reportCount; i++)
        {
            var start = headerSize + 8 + i * reportSize;
            if (start + reportSize > data.Length) break;
            Report?.Invoke(device, data[start..(start + reportSize)]);
        }
    }
}
