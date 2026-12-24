using System.Runtime.InteropServices;
using PadKey.Core;

namespace PadKey.Windows;

internal static class Native
{
    public const int WmInput = 0x00FF, WmInputDeviceChange = 0x00FE;
    public const nint GidcArrival = 1, GidcRemoval = 2;
    public const uint RidInput = 0x10000003, RidiPreparsedData = 0x20000005, RidiDeviceInfo = 0x2000000b;
    public const uint RidevInputSink = 0x00000100, RidevDevNotify = 0x00002000;
    public const uint RimTypeHid = 2;
    public const int HidpStatusSuccess = 0x00110000;
    public const int ButtonCapsSize = 72;

    [StructLayout(LayoutKind.Sequential)]
    public struct RawInputDeviceRegistration
    {
        public ushort UsagePage, Usage;
        public uint Flags;
        public nint Target;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RawInputDeviceListEntry
    {
        public nint Device;
        public uint Type;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RawInputHeader
    {
        public uint Type, Size;
        public nint Device, WParam;
    }

    // RID_DEVICE_INFO, HID member of the union. The full struct is 32 bytes.
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    public struct DeviceInfo
    {
        [FieldOffset(0)] public uint Size;
        [FieldOffset(4)] public uint Type;
        [FieldOffset(20)] public ushort UsagePage;
        [FieldOffset(22)] public ushort Usage;
    }

    [StructLayout(LayoutKind.Explicit, Size = 64)]
    public struct Caps
    {
        [FieldOffset(46)] public ushort NumberInputButtonCaps;
        [FieldOffset(48)] public ushort NumberInputValueCaps;
    }

    [StructLayout(LayoutKind.Explicit, Size = 72)]
    public struct ValueCaps
    {
        [FieldOffset(0)] public ushort UsagePage;
        [FieldOffset(6)] public ushort LinkCollection;
        [FieldOffset(18)] public ushort BitSize;
        [FieldOffset(40)] public int LogicalMin;
        [FieldOffset(44)] public int LogicalMax;
        [FieldOffset(48)] public int PhysicalMin;
        [FieldOffset(52)] public int PhysicalMax;
        [FieldOffset(56)] public ushort Usage; // first usage if the cap is a range

        // Some descriptors give an unsigned maximum that reads back as negative.
        public readonly AxisRange LogicalRange => new(
            LogicalMin,
            LogicalMax > LogicalMin ? LogicalMax : (int)(LogicalMax & ((1L << BitSize) - 1)));
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterRawInputDevices(RawInputDeviceRegistration[] devices, uint count, uint size);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint GetRawInputData(nint rawInput, uint command, byte[]? data, ref uint size, uint headerSize);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint GetRawInputDeviceList([Out] RawInputDeviceListEntry[]? list, ref uint count, uint size);

    [DllImport("user32.dll", EntryPoint = "GetRawInputDeviceInfoW", SetLastError = true)]
    public static extern uint GetRawInputDeviceInfo(nint device, uint command, byte[]? data, ref uint size);

    [DllImport("user32.dll", EntryPoint = "GetRawInputDeviceInfoW", SetLastError = true)]
    public static extern uint GetRawInputDeviceInfo(nint device, uint command, ref DeviceInfo data, ref uint size);

    [DllImport("hid.dll")]
    public static extern int HidP_GetCaps(byte[] preparsed, out Caps caps);

    [DllImport("hid.dll")]
    public static extern int HidP_GetValueCaps(int reportType, [In, Out] ValueCaps[] caps, ref ushort length, byte[] preparsed);

    [DllImport("hid.dll")]
    public static extern int HidP_GetButtonCaps(int reportType, [In, Out] byte[] caps, ref ushort length, byte[] preparsed);

    [DllImport("hid.dll")]
    public static extern int HidP_GetUsageValue(int reportType, ushort usagePage, ushort linkCollection, ushort usage,
        out uint value, byte[] preparsed, byte[] report, uint reportLength);

    [DllImport("hid.dll")]
    public static extern int HidP_GetUsages(int reportType, ushort usagePage, ushort linkCollection,
        [In, Out] ushort[] usages, ref uint usageLength, byte[] preparsed, byte[] report, uint reportLength);

    public const int WhKeyboardLl = 13, WhMouseLl = 14;
    public const nint Tag = 0x5041444B; // marks our own injected input ("PADK")
    public const uint KeyeventfUnicode = 0x0004, MouseeventfHWheel = 0x1000, MouseeventfWheel = 0x0800;
    public const uint WmQuit = 0x0012;
    public const uint LlkhfExtended = 0x01, LlkhfUp = 0x80;
    public const uint InputMouse = 0, InputKeyboard = 1, KeyeventfKeyUp = 0x0002;

    public delegate nint HookProc(int code, nint message, nint data);

    [StructLayout(LayoutKind.Sequential)]
    public struct KeyboardHook
    {
        public uint VirtualKey, ScanCode, Flags, Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MouseHook
    {
        public int X, Y, MouseData;
        public uint Flags, Time;
        public nint ExtraInfo;
    }

    // INPUT on x64: the mouse and keyboard members overlap.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    public struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(16)] public int MouseData;
        [FieldOffset(20)] public uint MouseFlags;
        [FieldOffset(32)] public nint MouseExtraInfo;
        [FieldOffset(8)] public ushort VirtualKey;
        [FieldOffset(10)] public ushort ScanCode;
        [FieldOffset(12)] public uint KeyFlags;
        [FieldOffset(24)] public nint KeyExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Message
    {
        public nint Window;
        public uint Id;
        public nint WParam, LParam;
        public uint Time;
        public int X, Y;
    }

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    public static extern nint SetWindowsHookEx(int hook, HookProc proc, nint module, uint threadId);

    [DllImport("user32.dll")]
    public static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    public static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);

    [DllImport("user32.dll", EntryPoint = "GetMessageW")]
    public static extern int GetMessage(out Message message, nint window, uint min, uint max);

    [DllImport("user32.dll", EntryPoint = "PostThreadMessageW")]
    public static extern bool PostThreadMessage(uint threadId, uint message, nint wParam, nint lParam);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint SendInput(uint count, Input[] inputs, int size);

    [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)]
    public static extern int GetClassName(nint window, [Out] char[] name, int length);

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MonitorInfo
    {
        public uint Size;
        public Rect Monitor, Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    public static extern nint MonitorFromWindow(nint window, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    public static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [DllImport("shcore.dll")]
    public static extern int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    public static extern nint GetWindowLongPtr(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    public static extern nint SetWindowLongPtr(nint window, int index, nint value);

    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    [DllImport("shell32.dll")]
    public static extern int SHQueryUserNotificationState(out int state);

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll")]
    public static extern bool LockWorkStation();

    [DllImport("powrprof.dll")]
    public static extern bool SetSuspendState(bool hibernate, bool force, bool disableWakeEvents);

    [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
    public static extern uint MapVirtualKey(uint code, uint type);

    [DllImport("kernel32.dll")]
    public static extern uint GetCurrentThreadId();

    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
    public static extern nint GetModuleHandle(string? module);
}
