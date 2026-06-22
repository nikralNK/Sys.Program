using System.Diagnostics;

// Седьмую лабораторную я сделала как автономное HTML/CSS/JS-приложение.
// Этот небольшой launcher только проверяет наличие файлов и открывает index.html
// в системном браузере, поэтому для демонстрации не требуется веб-сервер.
var htmlPath = Path.Combine(AppContext.BaseDirectory, "wwwroot", "index.html");
var requiredFiles = new[]
{
    htmlPath,
    Path.Combine(AppContext.BaseDirectory, "wwwroot", "styles.css"),
    Path.Combine(AppContext.BaseDirectory, "wwwroot", "app.js")
};

// Режим self-test позволяет проверить, что все три части веб-приложения попали в сборку.
if (args.Contains("--self-test"))
    return requiredFiles.All(File.Exists) ? 0 : 1;

if (!File.Exists(htmlPath))
{
    MessageBox.Show($"Не найден файл интерфейса:\r\n{htmlPath}",
        "Лабораторная работа №7", MessageBoxButtons.OK, MessageBoxIcon.Error);
    return 1;
}

Process.Start(new ProcessStartInfo(htmlPath) { UseShellExecute = true });
return 0;
