namespace SystemProgrammingLab1;

// В первой лабораторной я создаю обычное WinForms-приложение.
// Атрибут STAThread нужен элементам Windows, которые работают с диалогами и буфером обмена.
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Сначала я включаю стандартные настройки оформления .NET, затем открываю главную форму.
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
