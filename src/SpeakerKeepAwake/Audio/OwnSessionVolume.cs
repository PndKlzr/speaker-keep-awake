using System.Runtime.InteropServices;

namespace SpeakerKeepAwake.Audio;

/// <summary>
/// O Windows guarda um volume por canal para cada programa, que o Misturador não mostra.
/// Se o nosso ficar baixo, o sinal e o teste saem fracos sem o usuário ter como perceber.
/// Só a sessão deste processo é alterada; o volume do Misturador continua como o usuário deixou.
/// </summary>
internal static class OwnSessionVolume
{
    public static void Restore(string deviceId)
    {
        object? enumerator = null, device = null, manager = null, sessions = null;
        try
        {
            enumerator = new MMDeviceEnumeratorComObject();
            ((IMMDeviceEnumerator)enumerator).GetDevice(deviceId, out var found);
            device = found;
            var managerId = typeof(IAudioSessionManager2).GUID;
            found.Activate(ref managerId, 23 /* CLSCTX_ALL */, IntPtr.Zero, out manager);
            ((IAudioSessionManager2)manager).GetSessionEnumerator(out var list);
            sessions = list;
            list.GetCount(out var count);
            for (var index = 0; index < count; index++)
            {
                list.GetSession(index, out var session);
                try
                {
                    ((IAudioSessionControl2)session).GetProcessId(out var processId);
                    if (processId != Environment.ProcessId) continue;

                    var volume = (IChannelAudioVolume)session;
                    volume.GetChannelCount(out var channels);
                    for (uint channel = 0; channel < channels; channel++)
                    {
                        volume.SetChannelVolume(channel, 1f, IntPtr.Zero);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(session);
                }
            }
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException)
        {
            // É só uma garantia: se o Windows recusar, o sinal continua tocando como estava.
        }
        finally
        {
            foreach (var item in new[] { sessions, manager, device, enumerator })
            {
                if (item is not null) Marshal.ReleaseComObject(item);
            }
        }
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private sealed class MMDeviceEnumeratorComObject;

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(int flow, int states, out IntPtr collection);
        void GetDefaultAudioEndpoint(int flow, int role, out IntPtr device);
        void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        void Activate(ref Guid interfaceId, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        void GetAudioSessionControl(IntPtr sessionId, int flags, out IntPtr session);
        void GetSimpleAudioVolume(IntPtr sessionId, int flags, out IntPtr volume);
        void GetSessionEnumerator(out IAudioSessionEnumerator enumerator);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        void GetCount(out int count);
        void GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    // Os métodos antes de GetProcessId só ocupam suas posições na tabela da interface.
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        void GetState(out int state);
        void GetDisplayName(out IntPtr name);
        void SetDisplayName(IntPtr name, IntPtr context);
        void GetIconPath(out IntPtr path);
        void SetIconPath(IntPtr path, IntPtr context);
        void GetGroupingParam(out Guid group);
        void SetGroupingParam(IntPtr group, IntPtr context);
        void RegisterAudioSessionNotification(IntPtr events);
        void UnregisterAudioSessionNotification(IntPtr events);
        void GetSessionIdentifier(out IntPtr id);
        void GetSessionInstanceIdentifier(out IntPtr id);
        void GetProcessId(out uint processId);
    }

    [ComImport, Guid("1C158861-B533-4B30-B1CF-E853E51C59B8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IChannelAudioVolume
    {
        void GetChannelCount(out uint count);
        void SetChannelVolume(uint channel, float level, IntPtr context);
    }
}
