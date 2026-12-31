using System.Runtime.InteropServices;

namespace SpeakerKeepAwake.Services;

/// <summary>Uma instância por sessão; abrir de novo pede à primeira que mostre a janela.</summary>
public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _activate;
    private RegisteredWaitHandle? _registration;

    private SingleInstance(Mutex mutex, EventWaitHandle activate)
    {
        _mutex = mutex;
        _activate = activate;
    }

    public static SingleInstance? Acquire(string name)
    {
        var mutex = new Mutex(initiallyOwned: true, name, out var isFirst);
        var activate = new EventWaitHandle(false, EventResetMode.AutoReset, name + "-show");
        if (isFirst) return new SingleInstance(mutex, activate);

        // Quem acabou de ser clicado é este processo; sem passar a vez, a janela abre atrás das outras.
        AllowSetForegroundWindow(AnyProcess);
        activate.Set();
        activate.Dispose();
        mutex.Dispose();
        return null;
    }

    private const int AnyProcess = -1;

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(int processId);

    public void OnActivationRequested(Action show) =>
        _registration = ThreadPool.RegisterWaitForSingleObject(
            _activate, (_, _) => show(), null, Timeout.Infinite, executeOnlyOnce: false);

    public void Dispose()
    {
        _registration?.Unregister(null);
        _activate.Dispose();
        _mutex.Dispose();
    }
}
