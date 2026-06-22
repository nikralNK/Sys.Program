namespace SystemProgrammingLab4;

// В четвёртой лабораторной я исследую процессы, потоки и загруженные модули.
// Главная форма запускает последовательность Win32-вызовов и отображает их результаты.
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
