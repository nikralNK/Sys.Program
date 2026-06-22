using System.Runtime.InteropServices;
using System.Text;

namespace SystemProgrammingLab6.Worker;

// Это отдельный ведомый процесс. Он не открывает исходный файл по имени:
// вся связь с ведущим происходит через именованный объект File-mapping.
internal static class Program
{
    private const uint FileMapAllAccess = 0x000F001F;

    private static int Main(string[] args)
    {
        if (args.Length != 3 || args[0] != "--worker" || !int.TryParse(args[2], out var size) || size <= 0)
            return 10;

        // OpenFileMapping находит объект ядра, который заранее создал ведущий процесс.
        var mapping = OpenFileMapping(FileMapAllAccess, false, args[1]);
        if (mapping == IntPtr.Zero) return 11;
        IntPtr view = IntPtr.Zero;
        try
        {
            view = MapViewOfFile(mapping, FileMapAllAccess, 0, 0, (UIntPtr)(uint)size);
            if (view == IntPtr.Zero) return 12;
            var bytes = new byte[size];
            // Копирую общую память во временный массив, сортирую числа
            // и тем же способом возвращаю байты по базовому адресу отображения.
            Marshal.Copy(view, bytes, 0, size);
            var text = Encoding.UTF8.GetString(bytes);
            var numbers = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse)
                .OrderBy(value => value);
            var result = Encoding.UTF8.GetBytes(string.Join(" ", numbers));
            if (result.Length != size) return 13;
            Marshal.Copy(result, 0, view, result.Length);
            return FlushViewOfFile(view, (UIntPtr)(uint)size) ? 0 : 14;
        }
        catch
        {
            return 15;
        }
        finally
        {
            if (view != IntPtr.Zero) UnmapViewOfFile(view);
            CloseHandle(mapping);
        }
    }

    [DllImport("kernel32.dll", EntryPoint = "OpenFileMappingW", CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern IntPtr OpenFileMapping(uint access, bool inheritHandle, string name);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr MapViewOfFile(
        IntPtr mapping, uint access, uint offsetHigh, uint offsetLow, UIntPtr bytesToMap);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FlushViewOfFile(IntPtr address, UIntPtr bytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnmapViewOfFile(IntPtr address);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
