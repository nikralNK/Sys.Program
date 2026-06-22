using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SystemProgrammingLab5;

// Общий интерфейс позволяет симуляции одинаково входить и выходить
// из критической секции независимо от выбранного механизма.
internal interface ISynchronizationGate : IDisposable
{
    void Enter();
    void Exit();
}

internal sealed class CriticalSectionGate : ISynchronizationGate
{
    // Структура CRITICAL_SECTION непрозрачна для C#, поэтому я выделяю
    // выровненный блок неуправляемой памяти и передаю Windows его адрес.
    private readonly IntPtr section = Marshal.AllocHGlobal(64);
    private bool disposed;

    internal CriticalSectionGate() => NativeMethods.InitializeCriticalSection(section);
    public void Enter() => NativeMethods.EnterCriticalSection(section);
    public void Exit() => NativeMethods.LeaveCriticalSection(section);

    public void Dispose()
    {
        if (disposed) return;
        NativeMethods.DeleteCriticalSection(section);
        Marshal.FreeHGlobal(section);
        disposed = true;
    }
}

internal sealed class MutexGate : ISynchronizationGate
{
    // WaitForSingleObject блокирует поток, пока Mutex не перейдёт в свободное состояние.
    private readonly IntPtr mutex = NativeMethods.CreateMutex(IntPtr.Zero, false, null);

    internal MutexGate()
    {
        if (mutex == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public void Enter()
    {
        if (NativeMethods.WaitForSingleObject(mutex, NativeMethods.Infinite) != NativeMethods.WaitObject0)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public void Exit() => NativeMethods.ReleaseMutex(mutex);
    public void Dispose() => NativeMethods.CloseHandle(mutex);
}

internal sealed class SemaphoreGate : ISynchronizationGate
{
    // Счётчик семафора имитирует кабинку с ограниченным количеством мест.
    private readonly IntPtr semaphore;

    internal SemaphoreGate(int capacity)
    {
        semaphore = NativeMethods.CreateSemaphore(IntPtr.Zero, capacity, capacity, null);
        if (semaphore == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public void Enter()
    {
        if (NativeMethods.WaitForSingleObject(semaphore, NativeMethods.Infinite) != NativeMethods.WaitObject0)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public void Exit() => NativeMethods.ReleaseSemaphore(semaphore, 1, out _);
    public void Dispose() => NativeMethods.CloseHandle(semaphore);
}
