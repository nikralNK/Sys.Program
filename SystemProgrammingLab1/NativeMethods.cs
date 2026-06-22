using System.Runtime.InteropServices;
using System.Text;

namespace SystemProgrammingLab1;

// Здесь я собрала объявления Win32 API, которые использую в первой лабораторной.
// DllImport позволяет вызвать функции системных DLL так, как если бы это были методы C#.
// Для строковых функций я явно выбираю Unicode-вариант, чтобы русские пути читались без искажений.
internal static class NativeMethods
{
    internal const int SPI_GETBEEP = 0x0001;
    internal const int SPI_GETMOUSE = 0x0003;
    internal const int SPI_GETKEYBOARDSPEED = 0x000A;
    internal const int SPI_GETDESKWALLPAPER = 0x0073;
    internal const int SPI_GETFONTSMOOTHINGCONTRAST = 0x200C;

    // Получаю имя компьютера из kernel32.dll. Размер буфера передаётся по ссылке.
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetComputerName(StringBuilder buffer, ref uint size);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetUserName(StringBuilder buffer, ref uint size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    internal static extern uint GetWindowsDirectory(StringBuilder buffer, uint size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    internal static extern uint GetSystemDirectory(StringBuilder buffer, uint size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    internal static extern uint GetTempPath(uint length, StringBuilder buffer);

    [DllImport("kernel32.dll")]
    internal static extern void GetSystemInfo(out SystemInfo systemInfo);

    [DllImport("user32.dll")]
    internal static extern int GetSystemMetrics(int index);

    // Через SystemParametersInfo я читаю настройки мыши, клавиатуры, звука и путь к обоям.
    // Суффикс W принципиален: это Unicode-версия функции.
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW",
        CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SystemParametersInfo(
        uint action, uint parameter, IntPtr value, uint update);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetVersionEx(ref OsVersionInfo versionInfo);

    // GetSysColor и SetSysColors дают возможность прочитать и временно изменить системные цвета.
    [DllImport("user32.dll")]
    internal static extern uint GetSysColor(int index);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetSysColors(
        int count, int[] elements, uint[] colors);

    [DllImport("kernel32.dll")]
    internal static extern void GetSystemTime(out SystemTime systemTime);

    [DllImport("kernel32.dll")]
    internal static extern void GetLocalTime(out SystemTime systemTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern uint GetTimeZoneInformation(out TimeZoneInformation info);

    [DllImport("kernel32.dll")]
    internal static extern ulong GetTickCount64();

    [DllImport("kernel32.dll")]
    internal static extern uint GetACP();

    [DllImport("kernel32.dll")]
    internal static extern uint GetOEMCP();

    [DllImport("kernel32.dll")]
    internal static extern ushort GetSystemDefaultLangID();

    [DllImport("kernel32.dll")]
    internal static extern uint GetSystemDefaultLCID();

    [DllImport("kernel32.dll")]
    internal static extern ushort GetUserDefaultLangID();

    [DllImport("kernel32.dll")]
    internal static extern uint GetUserDefaultLCID();

    [DllImport("user32.dll")]
    internal static extern uint GetDoubleClickTime();

    [DllImport("user32.dll")]
    internal static extern int GetKeyboardType(int typeFlag);

    [DllImport("user32.dll")]
    internal static extern uint GetCaretBlinkTime();

    [DllImport("user32.dll")]
    internal static extern short GetKeyState(int virtualKey);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    internal static extern IntPtr GetKeyboardLayout(uint threadId);

    [DllImport("kernel32.dll")]
    internal static extern IntPtr GetCommandLine();

    [StructLayout(LayoutKind.Sequential)]
    internal struct SystemInfo
    {
        internal ushort ProcessorArchitecture;
        internal ushort Reserved;
        internal uint PageSize;
        internal IntPtr MinimumApplicationAddress;
        internal IntPtr MaximumApplicationAddress;
        internal UIntPtr ActiveProcessorMask;
        internal uint NumberOfProcessors;
        internal uint ProcessorType;
        internal uint AllocationGranularity;
        internal ushort ProcessorLevel;
        internal ushort ProcessorRevision;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct SystemTime
    {
        internal ushort Year;
        internal ushort Month;
        internal ushort DayOfWeek;
        internal ushort Day;
        internal ushort Hour;
        internal ushort Minute;
        internal ushort Second;
        internal ushort Milliseconds;

        public override readonly string ToString() =>
            $"{Day:00}.{Month:00}.{Year:0000} {Hour:00}:{Minute:00}:{Second:00}.{Milliseconds:000}";
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct TimeZoneInformation
    {
        internal int Bias;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        internal string StandardName;
        internal SystemTime StandardDate;
        internal int StandardBias;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        internal string DaylightName;
        internal SystemTime DaylightDate;
        internal int DaylightBias;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Point
    {
        internal int X;
        internal int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct OsVersionInfo
    {
        internal uint Size;
        internal uint MajorVersion;
        internal uint MinorVersion;
        internal uint BuildNumber;
        internal uint PlatformId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        internal string ServicePack;
    }
}
