using System.Runtime.InteropServices;
using KeyGlide.Core;

namespace KeyGlide.Windows;

/// <summary>One precision touchpad: its report descriptor, ranges and frame assembly.</summary>
public sealed class TouchpadDevice
{
    private const ushort GenericDesktop = 0x01, Digitizer = 0x0D;
    private const ushort UsageX = 0x30, UsageY = 0x31;
    private const ushort TipSwitch = 0x42, Confidence = 0x47, ContactId = 0x51, ContactCount = 0x54;

    private readonly ushort[] _fingers;
    private readonly bool _hasConfidence;
    private readonly FrameAssembler _assembler;

    /// <summary>The HidP descriptor. Recorded with the reports so they can be parsed again later.</summary>
    public byte[] Preparsed { get; }

    /// <summary>Width divided by height of the physical surface.</summary>
    public double AspectRatio { get; }

    private TouchpadDevice(byte[] preparsed, ushort[] fingers, bool hasConfidence, AxisRange x, AxisRange y, double aspect)
    {
        Preparsed = preparsed;
        _fingers = fingers;
        _hasConfidence = hasConfidence;
        _assembler = new FrameAssembler(x, y);
        AspectRatio = aspect;
    }

    /// <summary>Returns null if the descriptor is not a usable multi-touch touchpad.</summary>
    public static TouchpadDevice? Create(byte[] preparsed)
    {
        if (Native.HidP_GetCaps(preparsed, out var caps) != Native.HidpStatusSuccess) return null;

        var values = new Native.ValueCaps[caps.NumberInputValueCaps];
        ushort valueCount = caps.NumberInputValueCaps;
        if (Native.HidP_GetValueCaps(0, values, ref valueCount, preparsed) != Native.HidpStatusSuccess) return null;
        values = values[..valueCount];

        var buttons = new byte[caps.NumberInputButtonCaps * Native.ButtonCapsSize];
        ushort buttonCount = caps.NumberInputButtonCaps;
        if (buttonCount > 0 && Native.HidP_GetButtonCaps(0, buttons, ref buttonCount, preparsed) != Native.HidpStatusSuccess) return null;
        var hasConfidence = Enumerable.Range(0, buttonCount).Any(i =>
        {
            var cap = buttons.AsSpan(i * Native.ButtonCapsSize);
            var page = BitConverter.ToUInt16(cap);
            var first = BitConverter.ToUInt16(cap[56..]);
            var last = cap[12] != 0 ? BitConverter.ToUInt16(cap[58..]) : first;
            return page == Digitizer && first <= Confidence && Confidence <= last;
        });

        var xs = values.Where(v => v.UsagePage == GenericDesktop && v.Usage == UsageX).ToArray();
        var ys = values.Where(v => v.UsagePage == GenericDesktop && v.Usage == UsageY).ToArray();
        if (xs.Length == 0 || ys.Length == 0) return null;

        var fingers = xs.Select(v => v.LinkCollection).Distinct().Order().ToArray();
        var (x, y) = (xs[0], ys[0]);

        double width = x.PhysicalMax - x.PhysicalMin, height = y.PhysicalMax - y.PhysicalMin;
        var aspect = width > 0 && height > 0 ? width / height : 1.6;

        return new TouchpadDevice(preparsed, fingers, hasConfidence, x.LogicalRange, y.LogicalRange, aspect);
    }

    /// <summary>Feeds one input report. Returns the touches when a frame is complete, otherwise null.</summary>
    public IReadOnlyList<Contact>? Add(byte[] report)
    {
        // A device can send other report types (e.g. mouse). Those have no contact count.
        if (!TryValue(report, Digitizer, 0, ContactCount, out var count)) return null;

        var contacts = new RawContact[_fingers.Length];
        for (var i = 0; i < _fingers.Length; i++)
        {
            var finger = _fingers[i];
            TryValue(report, Digitizer, finger, ContactId, out var id);
            TryValue(report, GenericDesktop, finger, UsageX, out var x);
            TryValue(report, GenericDesktop, finger, UsageY, out var y);

            var usages = new ushort[16];
            uint length = (uint)usages.Length;
            var ok = Native.HidP_GetUsages(0, Digitizer, finger, usages, ref length, Preparsed, report, (uint)report.Length)
                     == Native.HidpStatusSuccess;
            var set = ok ? usages.AsSpan(0, (int)length) : default;

            contacts[i] = new RawContact(id, x, y, set.Contains(TipSwitch), !_hasConfidence || set.Contains(Confidence));
        }

        return _assembler.Add(new RawReport(count, contacts));
    }

    private bool TryValue(byte[] report, ushort page, ushort collection, ushort usage, out int value)
    {
        var status = Native.HidP_GetUsageValue(0, page, collection, usage, out var raw, Preparsed, report, (uint)report.Length);
        value = (int)raw;
        return status == Native.HidpStatusSuccess;
    }
}
