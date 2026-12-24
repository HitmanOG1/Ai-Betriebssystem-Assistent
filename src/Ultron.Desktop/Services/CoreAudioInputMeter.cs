using System.Runtime.InteropServices;

namespace Ultron.Desktop.Services;

public sealed class CoreAudioInputMeter : IDisposable
{
    private readonly IMMDeviceEnumerator _enumerator;
    private IMMDevice _device = null!;
    private IAudioMeterInformation _meter = null!;
    private string _deviceId = "";
    private bool _disposed;

    public CoreAudioInputMeter()
    {
        _enumerator = (IMMDeviceEnumerator)Activator.CreateInstance(typeof(MMDeviceEnumeratorComObject))!;
        try
        {
            IMMDevice? device = GetDefaultCaptureDevice(_enumerator);
            try
            {
                _deviceId = GetDeviceId(device);
                _meter = ActivateMeter(device);
                _device = device;
                device = null!;
            }
            finally
            {
                ReleaseComObject(device);
            }
        }
        catch
        {
            ReleaseComObject(_enumerator);
            throw;
        }
    }

    public float ReadPeak()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        IMMDevice? currentDefaultDevice = GetDefaultCaptureDevice(_enumerator);
        try
        {
            var currentDefaultId = GetDeviceId(currentDefaultDevice);
            if (!string.Equals(currentDefaultId, _deviceId, StringComparison.Ordinal))
            {
                var replacementMeter = ActivateMeter(currentDefaultDevice);
                ReleaseComObject(_meter);
                ReleaseComObject(_device);
                _meter = replacementMeter;
                _device = currentDefaultDevice;
                _deviceId = currentDefaultId;
                currentDefaultDevice = null!;
            }
        }
        finally
        {
            ReleaseComObject(currentDefaultDevice);
        }

        var result = _meter.GetPeakValue(out var peak);
        ThrowIfFailed(result);
        return Math.Clamp(peak, 0f, 1f);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ReleaseComObject(_meter);
        ReleaseComObject(_device);
        ReleaseComObject(_enumerator);
    }

    private static IMMDevice GetDefaultCaptureDevice(IMMDeviceEnumerator enumerator)
    {
        var result = enumerator.GetDefaultAudioEndpoint(
            DataFlow.Capture,
            Role.Multimedia,
            out var device);
        ThrowIfFailed(result);
        return device;
    }

    private static string GetDeviceId(IMMDevice device)
    {
        var result = device.GetId(out var id);
        ThrowIfFailed(result);
        return id;
    }

    private static IAudioMeterInformation ActivateMeter(IMMDevice device)
    {
        var interfaceId = typeof(IAudioMeterInformation).GUID;
        var result = device.Activate(
            ref interfaceId,
            ClsCtx.InProcessServer,
            IntPtr.Zero,
            out var instance);
        ThrowIfFailed(result);
        return (IAudioMeterInformation)instance;
    }

    private static void ThrowIfFailed(int result)
    {
        if (result < 0)
        {
            Marshal.ThrowExceptionForHR(result);
        }
    }

    private static void ReleaseComObject(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            Marshal.ReleaseComObject(value);
        }
    }

    private enum DataFlow
    {
        Capture = 1
    }

    private enum Role
    {
        Multimedia = 1
    }

    private enum ClsCtx
    {
        InProcessServer = 1
    }

    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private sealed class MMDeviceEnumeratorComObject
    {
    }

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(DataFlow dataFlow, uint stateMask, out IntPtr devices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(DataFlow dataFlow, Role role, out IMMDevice endpoint);

        [PreserveSig]
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string deviceId, out IMMDevice device);

        [PreserveSig]
        int RegisterEndpointNotificationCallback(IntPtr client);

        [PreserveSig]
        int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig]
        int Activate(
            ref Guid interfaceId,
            ClsCtx classContext,
            IntPtr activationParameters,
            [MarshalAs(UnmanagedType.IUnknown)] out object instance);

        [PreserveSig]
        int OpenPropertyStore(uint access, out IntPtr properties);

        [PreserveSig]
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string deviceId);

        [PreserveSig]
        int GetState(out uint state);
    }

    [ComImport]
    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioMeterInformation
    {
        // Preserve the native interface's vtable order; only the read-only peak API is used.
        [PreserveSig]
        int GetPeakValue(out float peak);

        [PreserveSig]
        int GetMeteringChannelCount(out uint channelCount);

        [PreserveSig]
        int GetChannelsPeakValues(uint channelCount, [Out, MarshalAs(UnmanagedType.LPArray)] float[] peaks);

        [PreserveSig]
        int QueryHardwareSupport(out uint hardwareSupportMask);
    }
}
