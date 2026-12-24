using System.ComponentModel;
using System.Runtime.InteropServices;
using KeyGlide.Core;

namespace KeyGlide.Windows;

/// <summary>Low-level keyboard and mouse hooks driving a <see cref="HoldController"/>.
/// The hooks run on their own thread so that UI work cannot delay them. Nothing is logged.</summary>
public sealed class HoldKeyHook : IDisposable
{
    private const int LeftWin = 0x5B, RightWin = 0x5C;

    private const int HoldDelayMs = 200;
    private const int VkL = 0x4C;

    private readonly object _gate = new();
    private readonly Native.HookProc _keyboardProc, _mouseProc; // fields keep the delegates alive
    private readonly Timer _delay;
    private readonly Thread _thread;
    private uint _threadId;
    private int _error;

    private HoldController _controller;
    private int _holdKey;
    private Native.KeyboardHook _holdEvent; // the real key-down, replayed as it arrived
    private bool _injectedHoldDown;
    private HoldState _reported;
    private bool _paused;

    /// <summary>Raised on a background thread.</summary>
    public event Action<HoldState>? StateChanged;

    public HoldKeyHook(int holdKey)
    {
        _holdKey = holdKey;
        _controller = new HoldController(holdKey);
        _keyboardProc = Keyboard;
        _mouseProc = Mouse;
        _delay = new Timer(_ => { lock (_gate) { _controller.OnDelayElapsed(); Publish(); } });

        using var ready = new ManualResetEventSlim();
        _thread = new Thread(() => Run(ready)) { IsBackground = true, Name = "KeyGlide hooks", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
        ready.Wait();
        if (_error != 0) throw new Win32Exception(_error);
    }

    public int HoldKey
    {
        get => _holdKey;
        set
        {
            lock (_gate)
            {
                Reset();
                _holdKey = value;
                _controller = new HoldController(value);
                _holdEvent = default;
            }
        }
    }

    /// <summary>While paused every key and mouse event passes through untouched.</summary>
    public bool Paused
    {
        get { lock (_gate) return _paused; }
        set
        {
            lock (_gate)
            {
                if (_paused == value) return;
                if (value) Reset();
                _paused = value;
            }
        }
    }

    private ShortcutRecorder? _recorder;
    private Action<string>? _recorded;

    /// <summary>Until a shortcut is complete, every key goes to the recorder and not to Windows.
    /// The callback runs on the hook thread. Pass null to stop.</summary>
    public void Record(Action<string>? recorded)
    {
        lock (_gate)
        {
            Reset();
            _recorded = recorded;
            _recorder = recorded is null ? null : new ShortcutRecorder();
        }
    }

    /// <summary>Screen area of the clickable on-screen pad in physical pixels, or null.</summary>
    public (int Left, int Top, int Right, int Bottom)? PadBounds
    {
        set { lock (_gate) _padBounds = value; }
    }

    private (int Left, int Top, int Right, int Bottom)? _padBounds;

    public bool PadOpen
    {
        get { lock (_gate) return _controller.State == HoldState.Open; }
    }

    public void Touch(int fingers)
    {
        lock (_gate)
        {
            _controller.OnTouch(fingers, Environment.TickCount64);
            Publish();
        }
    }

    /// <summary>Forget all state and release the hold key if we pressed it. For lock, sleep and session switch.</summary>
    public void Reset()
    {
        lock (_gate)
        {
            _controller.Reset();
            // Stays set until the real key-up is seen, so a release that fails on the
            // secure desktop is sent again by the reset on unlock.
            if (_injectedHoldDown) Send(HoldInput(up: true));
            Publish();
        }
    }

    public void Dispose()
    {
        Native.PostThreadMessage(_threadId, Native.WmQuit, 0, 0);
        _thread.Join();
        Reset();
        _delay.Dispose();
    }

    private void Run(ManualResetEventSlim ready)
    {
        _threadId = Native.GetCurrentThreadId();
        var module = Native.GetModuleHandle(null);
        var keyboard = Native.SetWindowsHookEx(Native.WhKeyboardLl, _keyboardProc, module, 0);
        var mouse = Native.SetWindowsHookEx(Native.WhMouseLl, _mouseProc, module, 0);
        if (keyboard == 0 || mouse == 0) _error = Marshal.GetLastWin32Error();
        ready.Set();

        if (_error == 0)
            while (Native.GetMessage(out _, 0, 0, 0) > 0) { }

        if (keyboard != 0) Native.UnhookWindowsHookEx(keyboard);
        if (mouse != 0) Native.UnhookWindowsHookEx(mouse);
    }

    private nint Keyboard(int code, nint message, nint data)
    {
        if (code >= 0)
        {
            var key = Marshal.PtrToStructure<Native.KeyboardHook>(data);
            if (key.ExtraInfo != Native.Tag && Handle(key)) return 1;
        }
        return Native.CallNextHookEx(0, code, message, data);
    }

    /// <summary>True to swallow the event.</summary>
    private bool Handle(Native.KeyboardHook key)
    {
        lock (_gate)
        {
            var down = (key.Flags & Native.LlkhfUp) == 0;
            if (_recorder is { } recorder)
            {
                var (swallow, result) = recorder.Key((int)key.VirtualKey, down);
                if (result is not null)
                {
                    var done = _recorded;
                    (_recorder, _recorded) = (null, null);
                    done?.Invoke(result);
                }
                return swallow;
            }
            if (_paused) return false;
            var isHold = key.VirtualKey == _holdKey;
            if (isHold && down) _holdEvent = key;
            if (isHold && !down) _injectedHoldDown = false;

            var verdict = _controller.OnKey((int)key.VirtualKey, down);
            switch (verdict)
            {
                case KeyVerdict.ReplayTap:
                    Send(HoldInput(up: false), HoldInput(up: true));
                    break;
                // Windows ignores an injected Win+L, so lock directly.
                case KeyVerdict.SendHoldThenThis when key.VirtualKey == VkL && _holdKey is LeftWin or RightWin:
                    Native.LockWorkStation();
                    break;
                case KeyVerdict.SendHoldThenThis:
                    _injectedHoldDown = true;
                    Send(HoldInput(up: false), KeyInput(key, up: false));
                    break;
            }
            Publish();
            return verdict != KeyVerdict.Pass;
        }
    }

    private nint Mouse(int code, nint message, nint data)
    {
        if (code >= 0)
        {
            var mouse = Marshal.PtrToStructure<Native.MouseHook>(data);
            if (mouse.ExtraInfo != Native.Tag && Handle((int)message, mouse)) return 1;
        }
        return Native.CallNextHookEx(0, code, message, data);
    }

    private bool Handle(int message, Native.MouseHook mouse)
    {
        var high = (short)(mouse.MouseData >> 16); // wheel delta or X button number
        var (kind, button, flags) = message switch
        {
            0x0200 => (MouseEvent.Move, 0, 0u),
            0x0201 => (MouseEvent.ButtonDown, 1, 0x0002u),
            0x0202 => (MouseEvent.ButtonUp, 1, 0x0004u),
            0x0204 => (MouseEvent.ButtonDown, 2, 0x0008u),
            0x0205 => (MouseEvent.ButtonUp, 2, 0x0010u),
            0x0207 => (MouseEvent.ButtonDown, 3, 0x0020u),
            0x0208 => (MouseEvent.ButtonUp, 3, 0x0040u),
            0x020B => (MouseEvent.ButtonDown, 3 + high, 0x0080u),
            0x020C => (MouseEvent.ButtonUp, 3 + high, 0x0100u),
            0x020A => (MouseEvent.Wheel, 0, 0x0800u),
            0x020E => (MouseEvent.Wheel, 0, 0x1000u),
            _ => (MouseEvent.Move, 0, 0u),
        };

        lock (_gate)
        {
            if (_paused) return false;
            var onPad = _padBounds is { } b && mouse.X >= b.Left && mouse.X < b.Right && mouse.Y >= b.Top && mouse.Y < b.Bottom;
            var verdict = _controller.OnMouse(kind, button, Environment.TickCount64, onPad);
            if (verdict == KeyVerdict.SendHoldThenThis)
            {
                _injectedHoldDown = true;
                Send(HoldInput(up: false),
                    new Native.Input { Type = Native.InputMouse, MouseData = high, MouseFlags = flags, MouseExtraInfo = Native.Tag });
            }
            Publish();
            return verdict != KeyVerdict.Pass;
        }
    }

    private void Publish()
    {
        var state = _controller.State;
        if (state == _reported) return;
        _reported = state;
        if (state == HoldState.Pending) _delay.Change(HoldDelayMs, Timeout.Infinite);
        StateChanged?.Invoke(state);
    }

    private Native.Input HoldInput(bool up)
    {
        var key = _holdEvent;
        key.VirtualKey = (uint)_holdKey;
        return KeyInput(key, up);
    }

    private static Native.Input KeyInput(Native.KeyboardHook key, bool up) => new()
    {
        Type = Native.InputKeyboard,
        VirtualKey = (ushort)key.VirtualKey,
        ScanCode = (ushort)key.ScanCode,
        // Right Ctrl and the Windows keys are extended keys, as is bit 0 of the hook flags.
        KeyFlags = (key.Flags & Native.LlkhfExtended) | (up ? Native.KeyeventfKeyUp : 0),
        KeyExtraInfo = Native.Tag,
    };

    private static void Send(params Native.Input[] inputs) =>
        Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.Input>());
}
