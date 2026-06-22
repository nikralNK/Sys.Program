namespace SystemProgrammingLab3;

// Третья лабораторная запускается как WinForms-приложение для наглядного вывода
// диаграмм памяти, процессов и карты виртуального адресного пространства.
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
