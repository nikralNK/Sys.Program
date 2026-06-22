using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace SystemProgrammingLab6.Master;

// Этот класс содержит полный сценарий ведущего процесса.
// Список Stages я возвращаю форме, чтобы каждый этап IPC был виден пользователю.
internal sealed record IpcRunResult(
    string Input,
    string Output,
    uint WorkerProcessId,
    uint WorkerExitCode,
    IReadOnlyList<string> Stages);

internal static class IpcRunner
{
    private static readonly Encoding Utf8 = new UTF8Encoding(false);

    internal static IpcRunResult Run(string filePath, string workerPath)
    {
        if (!File.Exists(workerPath))
            throw new FileNotFoundException("Не найден ведомый процесс.", workerPath);

        // Перед отображением я нормализую пробелы. После сортировки набор цифр и знаков
        // остаётся тем же, поэтому результат гарантированно помещается в исходный размер файла.
        var input = NormalizeNumbers(File.ReadAllText(filePath));
        File.WriteAllText(filePath, input, Utf8);
        var stages = new List<string> { $"Подготовлен файл: {filePath}", $"Исходные данные: {input}" };
        var mappingName = $"Local\\SystemProgrammingLab6_{Guid.NewGuid():N}";

        var file = NativeMethods.CreateFile(
            filePath,
            NativeMethods.GenericRead | NativeMethods.GenericWrite,
            NativeMethods.FileShareRead | NativeMethods.FileShareWrite,
            IntPtr.Zero,
            NativeMethods.OpenExisting,
            NativeMethods.FileAttributeNormal,
            IntPtr.Zero);
        if (file == NativeMethods.InvalidHandleValue)
            ThrowLastError("CreateFile не смог открыть файл");
        stages.Add($"CreateFile: дескриптор {FormatHandle(file)}");

        IntPtr mapping = IntPtr.Zero;
        IntPtr view = IntPtr.Zero;
        NativeMethods.ProcessInformation processInfo = default;
        try
        {
            if (!NativeMethods.GetFileSizeEx(file, out var fileSize))
                ThrowLastError("GetFileSizeEx завершилась ошибкой");
            if (fileSize <= 0 || fileSize > int.MaxValue)
                throw new InvalidOperationException("Некорректный размер файла.");
            stages.Add($"GetFileSizeEx: {fileSize} байт");

            // Имя mapping содержит GUID, поэтому параллельные запуски лабораторной не конфликтуют.
            mapping = NativeMethods.CreateFileMapping(
                file, IntPtr.Zero, NativeMethods.PageReadWrite, 0, 0, mappingName);
            if (mapping == IntPtr.Zero)
                ThrowLastError("CreateFileMapping завершилась ошибкой");
            stages.Add($"CreateFileMapping: {FormatHandle(mapping)}, имя {mappingName}");

            view = NativeMethods.MapViewOfFile(
                mapping, NativeMethods.FileMapAllAccess, 0, 0, (UIntPtr)(ulong)fileSize);
            if (view == IntPtr.Zero)
                ThrowLastError("MapViewOfFile завершилась ошибкой");
            stages.Add($"MapViewOfFile: базовый адрес {FormatHandle(view)}");

            var startupInfo = new NativeMethods.StartupInfo
            {
                Size = (uint)Marshal.SizeOf<NativeMethods.StartupInfo>()
            };
            var commandLine = new StringBuilder(
                $"\"{workerPath}\" --worker \"{mappingName}\" {fileSize}");
            // Имя объекта и его размер передаю ведомому через аргументы командной строки.
            if (!NativeMethods.CreateProcess(
                workerPath, commandLine, IntPtr.Zero, IntPtr.Zero, false, 0,
                IntPtr.Zero, Path.GetDirectoryName(workerPath), ref startupInfo, out processInfo))
                ThrowLastError("CreateProcess не смог запустить ведомый процесс");
            stages.Add($"CreateProcess: PID {processInfo.ProcessId}, дескриптор {FormatHandle(processInfo.Process)}");
            stages.Add("WaitForSingleObject: ожидание завершения ведомого процесса...");

            // Ведущий ждёт завершения ведомого, иначе он мог бы прочитать ещё не отсортированные данные.
            NativeMethods.WaitForSingleObject(processInfo.Process, NativeMethods.Infinite);
            if (!NativeMethods.GetExitCodeProcess(processInfo.Process, out var exitCode))
                ThrowLastError("GetExitCodeProcess завершилась ошибкой");
            stages.Add($"Ведомый процесс завершён с кодом {exitCode}");
            if (exitCode != 0)
                throw new InvalidOperationException($"Ведомый процесс сообщил об ошибке {exitCode}.");

            var bytes = new byte[(int)fileSize];
            Marshal.Copy(view, bytes, 0, bytes.Length);
            var output = Utf8.GetString(bytes);
            NativeMethods.FlushViewOfFile(view, (UIntPtr)(ulong)fileSize);
            stages.Add($"CopyMemory: ведущий прочитал результат: {output}");
            return new IpcRunResult(input, output, processInfo.ProcessId, exitCode, stages);
        }
        finally
        {
            if (processInfo.Thread != IntPtr.Zero)
            {
                NativeMethods.CloseHandle(processInfo.Thread);
                stages.Add("CloseHandle: закрыт дескриптор первичного потока.");
            }
            if (processInfo.Process != IntPtr.Zero)
            {
                NativeMethods.CloseHandle(processInfo.Process);
                stages.Add("CloseHandle: закрыт дескриптор ведомого процесса.");
            }
            if (view != IntPtr.Zero)
            {
                NativeMethods.UnmapViewOfFile(view);
                stages.Add("UnmapViewOfFile: представление освобождено.");
            }
            if (mapping != IntPtr.Zero)
            {
                NativeMethods.CloseHandle(mapping);
                stages.Add("CloseHandle: объект File-mapping закрыт.");
            }
            NativeMethods.CloseHandle(file);
            stages.Add("CloseHandle: файл закрыт.");
        }
    }

    internal static string NormalizeNumbers(string text)
    {
        var parts = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            throw new InvalidOperationException("Введите хотя бы одно целое число.");
        var numbers = parts.Select(part => int.TryParse(part, out var value)
            ? value
            : throw new FormatException($"«{part}» не является целым числом."));
        return string.Join(" ", numbers);
    }

    private static string FormatHandle(IntPtr handle) => $"0x{handle.ToInt64():X}";
    private static void ThrowLastError(string message) =>
        throw new Win32Exception(Marshal.GetLastWin32Error(), message);
}
