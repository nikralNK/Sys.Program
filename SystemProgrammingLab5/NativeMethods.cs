using System.Runtime.InteropServices;

namespace SystemProgrammingLab5;

// Эти функции Win32 создают и обслуживают реальные объекты синхронизации Windows.
// В отличие от обычного lock, Mutex и Semaphore являются объектами ядра.
internal static class NativeMethods
{
    internal const uint Infinite = 0xFFFFFFFF;
    internal const uint WaitObject0 = 0;

    // Критическая секция хранится в выделенном блоке памяти и работает внутри одного процесса.
    [DllImport("kernel32.dll")]
    internal static extern uint GetCurrentThreadId();

    [DllImport("kernel32.dll")]
    internal static extern void InitializeCriticalSection(IntPtr criticalSection);

    [DllImport("kernel32.dll")]
    internal static extern void EnterCriticalSection(IntPtr criticalSection);

    [DllImport("kernel32.dll")]
    internal static extern void LeaveCriticalSection(IntPtr criticalSection);

    [DllImport("kernel32.dll")]
    internal static extern void DeleteCriticalSection(IntPtr criticalSection);

    // Mutex пропускает только один поток, а Semaphore — заданное количество потоков.
    [DllImport("kernel32.dll", EntryPoint = "CreateMutexW", CharSet = CharSet.Unicode,
        SetLastError = true)]
    internal static extern IntPtr CreateMutex(IntPtr attributes, bool initialOwner, string? name);

    [DllImport("kernel32.dll", EntryPoint = "CreateSemaphoreW", CharSet = CharSet.Unicode,
        SetLastError = true)]
    internal static extern IntPtr CreateSemaphore(
        IntPtr attributes, int initialCount, int maximumCount, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ReleaseMutex(IntPtr mutex);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ReleaseSemaphore(
        IntPtr semaphore, int releaseCount, out int previousCount);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CloseHandle(IntPtr handle);
}
