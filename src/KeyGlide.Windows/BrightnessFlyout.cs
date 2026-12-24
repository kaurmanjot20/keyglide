using System.Runtime.InteropServices;

namespace KeyGlide.Windows;

/// <summary>Asks the Windows shell to show its own brightness popup.
/// Undocumented: it can stop working with any Windows update, and then nothing is shown.
/// Found through https://gist.github.com/qwerty12/4b3f41eb61724cd9e8f2bb5cc15c33c2 (interface facts only).</summary>
internal static class BrightnessFlyout
{
    private const int Brightness = 3; // 0 is the volume popup
    private static readonly Guid ImmersiveShell = new("C2F03A33-21F5-47FA-B4BB-156362A2F239");

    public static void Show()
    {
        try
        {
            var shell = (IServiceProvider)Activator.CreateInstance(Type.GetTypeFromCLSID(ImmersiveShell, throwOnError: true)!)!;
            var id = new Guid("41f9d2fb-7834-4ab6-8b1b-73e74064b465");
            if (shell.QueryService(ref id, ref id, out var controller) != 0) return;
            try
            {
                // First method after the three of IUnknown.
                var method = Marshal.ReadIntPtr(Marshal.ReadIntPtr(controller), 3 * nint.Size);
                Marshal.GetDelegateForFunctionPointer<ShowFlyout>(method)(controller, Brightness, 0);
            }
            finally { Marshal.Release(controller); }
        }
        catch (Exception e) when (e is COMException or InvalidCastException) { }
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ShowFlyout(nint self, int kind, uint flags);

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IServiceProvider
    {
        [PreserveSig] int QueryService(ref Guid service, ref Guid id, out nint result);
    }
}
