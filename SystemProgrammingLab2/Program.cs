using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace SystemProgrammingLab2;

// Во второй лабораторной я работаю с файлом через объект File-mapping.
// На экран вывожу каждый этап, чтобы были видны значения всех полученных дескрипторов.
internal static class Program
{
    private static readonly Encoding Utf8 = new UTF8Encoding(false);

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        Console.Title = "Лабораторная работа №2 — Файловое отображение";

        PrintHeader();
        var defaultFile = Path.Combine(AppContext.BaseDirectory, "file.txt");
        var filePath = args.Length > 0 ? args[0] : ReadFilePath(defaultFile);
        var variant = args.Length > 1 && int.TryParse(args[1], out var argumentVariant)
            ? argumentVariant
            : ReadVariant();

        try
        {
            ProcessFile(Path.GetFullPath(filePath), variant);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\nРабота успешно завершена. Все дескрипторы закрыты.");
            Console.ResetColor();
            return 0;
        }
        catch (Exception exception)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\nОшибка: {exception.Message}");
            Console.ResetColor();
            return 1;
        }
        finally
        {
            if (Environment.UserInteractive && args.Length == 0)
            {
                Console.WriteLine("\nНажмите Enter для выхода...");
                Console.ReadLine();
            }
        }
    }

    private static void ProcessFile(string filePath, int variant)
    {
        if (!File.Exists(filePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(filePath, "Hello, Мир! 9 3 15 1\r\nСистемное программирование", Utf8);
            Stage("Создан исходный текстовый файл", filePath);
        }

        Console.WriteLine($"\nВариант {variant}: {Transformations.Names[variant - 1]}");
        Console.WriteLine($"Файл: {filePath}\n");

        // CreateFile возвращает не содержимое файла, а системный дескриптор объекта File.
        // Его я затем передаю всем остальным функциям Win32 API.
        var fileHandle = NativeMethods.CreateFile(
            filePath,
            NativeMethods.GenericRead | NativeMethods.GenericWrite,
            NativeMethods.FileShareRead,
            IntPtr.Zero,
            NativeMethods.OpenExisting,
            NativeMethods.FileAttributeNormal,
            IntPtr.Zero);
        if (fileHandle == NativeMethods.InvalidHandleValue)
            ThrowWin32("CreateFile не смог открыть файл");

        Stage("CreateFile: создан объект File", FormatHandle(fileHandle));
        try
        {
            if (!NativeMethods.GetFileSizeEx(fileHandle, out var originalSize))
                ThrowWin32("GetFileSizeEx не смог определить размер файла");
            if (originalSize == 0)
                throw new InvalidOperationException("Исходный файл пуст. Добавьте в него текст.");
            if (originalSize > int.MaxValue)
                throw new InvalidOperationException("Файл слишком велик для учебного примера.");
            Stage("GetFileSizeEx: получен размер файла", $"{originalSize} байт");

            // Исходные байты я читаю именно из отображённой памяти, а не через File.ReadAllText.
            var originalBytes = ReadMapped(fileHandle, checked((int)originalSize));
            var originalText = Utf8.GetString(originalBytes).TrimStart('\uFEFF');
            Stage("CopyMemory: данные скопированы из отображения", originalText);

            var resultText = Transformations.Apply(variant, originalText);
            var resultBytes = Utf8.GetBytes(resultText);
            Stage("Выполнена обработка по варианту", resultText);

            // Некоторые варианты увеличивают текст. Перед повторным отображением
            // я изменяю физический размер файла под точное количество байтов результата.
            ResizeFile(fileHandle, resultBytes.Length);
            WriteMapped(fileHandle, resultBytes);
            Stage("CopyMemory: результат записан в отображённую память", $"{resultBytes.Length} байт");
        }
        finally
        {
            NativeMethods.CloseHandle(fileHandle);
            Stage("CloseHandle: дескриптор файла закрыт", FormatHandle(fileHandle));
        }
    }

    private static byte[] ReadMapped(IntPtr fileHandle, int size)
    {
        // Сначала создаю объект файлового отображения, затем внедряю его представление
        // в адресное пространство процесса функцией MapViewOfFile.
        var mapping = CreateMapping(fileHandle, "чтение");
        try
        {
            var view = NativeMethods.MapViewOfFile(
                mapping, NativeMethods.FileMapAllAccess, 0, 0, (UIntPtr)(uint)size);
            if (view == IntPtr.Zero) ThrowWin32("MapViewOfFile не смог отобразить файл");
            Stage("MapViewOfFile: файл отображён в память", FormatHandle(view));
            try
            {
                var bytes = new byte[size];
                // Marshal.Copy выполняет роль CopyMemory: копирует данные по базовому адресу в массив C#.
                Marshal.Copy(view, bytes, 0, size);
                return bytes;
            }
            finally
            {
                NativeMethods.UnmapViewOfFile(view);
                Stage("UnmapViewOfFile: представление освобождено", FormatHandle(view));
            }
        }
        finally
        {
            NativeMethods.CloseHandle(mapping);
            Stage("CloseHandle: File-mapping закрыт", FormatHandle(mapping));
        }
    }

    private static void WriteMapped(IntPtr fileHandle, byte[] bytes)
    {
        // Для записи я создаю новое отображение уже после изменения размера файла.
        // FlushViewOfFile принудительно передаёт изменённые страницы операционной системе.
        var mapping = CreateMapping(fileHandle, "запись");
        try
        {
            var view = NativeMethods.MapViewOfFile(
                mapping, NativeMethods.FileMapAllAccess, 0, 0, (UIntPtr)(uint)bytes.Length);
            if (view == IntPtr.Zero) ThrowWin32("MapViewOfFile не смог отобразить файл для записи");
            Stage("MapViewOfFile: создано представление для записи", FormatHandle(view));
            try
            {
                Marshal.Copy(bytes, 0, view, bytes.Length);
                if (!NativeMethods.FlushViewOfFile(view, (UIntPtr)(uint)bytes.Length))
                    ThrowWin32("FlushViewOfFile не смог сохранить изменения");
            }
            finally
            {
                NativeMethods.UnmapViewOfFile(view);
                Stage("UnmapViewOfFile: представление освобождено", FormatHandle(view));
            }
        }
        finally
        {
            NativeMethods.CloseHandle(mapping);
            Stage("CloseHandle: File-mapping закрыт", FormatHandle(mapping));
        }
    }

    private static IntPtr CreateMapping(IntPtr fileHandle, string operation)
    {
        var mapping = NativeMethods.CreateFileMapping(
            fileHandle, IntPtr.Zero, NativeMethods.PageReadWrite, 0, 0, null);
        if (mapping == IntPtr.Zero) ThrowWin32("CreateFileMapping не смог создать отображение");
        Stage($"CreateFileMapping: создан объект File-mapping ({operation})", FormatHandle(mapping));
        return mapping;
    }

    private static void ResizeFile(IntPtr fileHandle, int size)
    {
        if (size == 0)
            throw new InvalidOperationException("Результат обработки не должен быть пустым.");
        if (!NativeMethods.SetFilePointerEx(fileHandle, size, out _, 0) ||
            !NativeMethods.SetEndOfFile(fileHandle))
            ThrowWin32("Не удалось изменить размер файла");
        Stage("SetFilePointerEx/SetEndOfFile: установлен новый размер", $"{size} байт");
    }

    private static string ReadFilePath(string defaultFile)
    {
        Console.Write($"Путь к файлу (Enter — {defaultFile}): ");
        var value = Console.ReadLine()?.Trim().Trim('"');
        return string.IsNullOrWhiteSpace(value) ? defaultFile : value;
    }

    private static int ReadVariant()
    {
        Console.WriteLine("\nВарианты задания:");
        for (var i = 0; i < Transformations.Names.Length; i++)
            Console.WriteLine($"{i + 1,2}. {Transformations.Names[i]}");
        while (true)
        {
            Console.Write("\nВведите номер варианта (1–15): ");
            if (int.TryParse(Console.ReadLine(), out var variant) && variant is >= 1 and <= 15)
                return variant;
            Console.WriteLine("Нужно ввести целое число от 1 до 15.");
        }
    }

    private static void Stage(string name, string value)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {name}");
        Console.ResetColor();
        Console.WriteLine($"    {value.Replace(Environment.NewLine, Environment.NewLine + "    ")}");
    }

    private static string FormatHandle(IntPtr handle) =>
        $"{handle.ToInt64()} (0x{handle.ToInt64():X})";

    private static void ThrowWin32(string message) =>
        throw new Win32Exception(Marshal.GetLastWin32Error(), message);

    private static void PrintHeader()
    {
        Console.WriteLine("============================================================");
        Console.WriteLine(" ЛАБОРАТОРНАЯ РАБОТА № 2. АРХИТЕКТУРА WINDOWS");
        Console.WriteLine(" Файловое отображение с использованием Win32 API");
        Console.WriteLine("============================================================\n");
    }
}
