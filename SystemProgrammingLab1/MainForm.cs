using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace SystemProgrammingLab1;

// Главная форма объединяет демонстрацию из видео и полное выполнение задания.
// Я оставила выбор всех вариантов, поэтому одну программу можно показать независимо от номера варианта.
public sealed class MainForm : Form
{
    private readonly ComboBox variantBox = new();
    private readonly TextBox output = new();
    private readonly FlowLayoutPanel colorPanel = new();
    private readonly Label variantFunctions = new();
    private readonly Dictionary<int, uint> originalColors = new();

    public MainForm()
    {
        Text = "Лабораторная работа №1 — Win32 API";
        MinimumSize = new Size(900, 640);
        Size = new Size(1080, 760);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(12, 10, 12, 8),
            ColumnCount = 5
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        variantBox.DropDownStyle = ComboBoxStyle.DropDownList;
        variantBox.Dock = DockStyle.Fill;
        variantBox.Items.AddRange(Enumerable.Range(1, 15).Cast<object>().ToArray());
        variantBox.SelectedIndex = 0;
        variantBox.SelectedIndexChanged += (_, _) => LoadVariant();

        var refreshButton = MakeButton("Получить информацию", (_, _) => RefreshInformation());
        var saveButton = MakeButton("Сохранить отчёт", (_, _) => SaveReport());
        header.Controls.Add(new Label { Text = "Вариант:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        header.Controls.Add(variantBox, 1, 0);
        header.Controls.Add(refreshButton, 2, 0);
        header.Controls.Add(saveButton, 3, 0);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var demoPage = new TabPage("Как в видео");
        var infoPage = new TabPage("Системная информация");
        var colorPage = new TabPage("Системные цвета");
        var variantPage = new TabPage("Функции варианта");

        output.Dock = DockStyle.Fill;
        output.Multiline = true;
        output.ScrollBars = ScrollBars.Both;
        output.ReadOnly = true;
        output.WordWrap = false;
        output.Font = new Font("Consolas", 10F);
        infoPage.Controls.Add(output);

        colorPanel.Dock = DockStyle.Fill;
        colorPanel.FlowDirection = FlowDirection.TopDown;
        colorPanel.WrapContents = false;
        colorPanel.AutoScroll = true;
        colorPanel.Padding = new Padding(18);
        colorPage.Controls.Add(colorPanel);

        variantFunctions.Dock = DockStyle.Fill;
        variantFunctions.Padding = new Padding(22);
        variantFunctions.Font = new Font("Consolas", 11F);
        variantFunctions.AutoSize = false;
        variantPage.Controls.Add(variantFunctions);

        demoPage.Controls.Add(CreateVideoDemo());
        tabs.TabPages.AddRange([demoPage, infoPage, colorPage, variantPage]);
        Controls.Add(tabs);
        Controls.Add(header);

        FormClosing += RestoreColorsOnClose;
        LoadVariant();
        RefreshInformation();
    }

    private static Button MakeButton(string text, EventHandler handler)
    {
        var button = new Button { Text = text, AutoSize = true, Margin = new Padding(8, 0, 0, 0) };
        button.Click += handler;
        return button;
    }

    private Control CreateVideoDemo()
    {
        var host = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        var content = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Padding = new Padding(32, 24, 32, 24),
            Dock = DockStyle.Top
        };
        var title = new Label
        {
            Text = "Знакомство с WINAPI",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 22)
        };
        var results = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 11F),
            Text = "Нажмите «Определить», чтобы получить системную информацию.",
            Margin = new Padding(0, 0, 0, 20)
        };
        var determine = MakeButton("Определить", (_, _) => results.Text = GetVideoStyleResults());
        determine.AutoSize = false;
        determine.Size = new Size(140, 40);
        determine.Margin = new Padding(0);
        content.Controls.Add(title);
        content.Controls.Add(results);
        content.Controls.Add(determine);
        host.Controls.Add(content);
        return host;
    }

    private static string GetVideoStyleResults()
    {
        var computer = new StringBuilder(256);
        uint computerLength = (uint)computer.Capacity;
        NativeMethods.GetComputerName(computer, ref computerLength);

        var user = new StringBuilder(256);
        uint userLength = (uint)user.Capacity;
        NativeMethods.GetUserName(user, ref userLength);

        var systemDirectory = new StringBuilder(260);
        NativeMethods.GetSystemDirectory(systemDirectory, (uint)systemDirectory.Capacity);

        var version = new NativeMethods.OsVersionInfo
        {
            Size = (uint)Marshal.SizeOf<NativeMethods.OsVersionInfo>()
        };
        NativeMethods.GetVersionEx(ref version);

        var wallpaperPointer = Marshal.AllocHGlobal(520 * sizeof(char));
        var contrastPointer = Marshal.AllocHGlobal(sizeof(int));
        try
        {
            Marshal.Copy(new byte[520 * sizeof(char)], 0, wallpaperPointer, 520 * sizeof(char));
            NativeMethods.SystemParametersInfo(
                NativeMethods.SPI_GETDESKWALLPAPER, 520, wallpaperPointer, 0);
            NativeMethods.SystemParametersInfo(
                NativeMethods.SPI_GETFONTSMOOTHINGCONTRAST, 0, contrastPointer, 0);

            var wallpaper = Marshal.PtrToStringUni(wallpaperPointer) ?? "не задан";
            var contrast = Marshal.ReadInt32(contrastPointer);
            var desktopColor = ColorRefToColor(NativeMethods.GetSysColor(1));
            NativeMethods.GetSystemTime(out var systemTime);

            return $"""
                   Имя ПК: {computer}

                   Имя пользователя: {user}

                   Системная директория: {systemDirectory}

                   Версия ОС: {version.MajorVersion}.{version.MinorVersion}, сборка {version.BuildNumber}

                   Тип загрузки: {GetBootMode(NativeMethods.GetSystemMetrics(67))}

                   Разрешение монитора: {NativeMethods.GetSystemMetrics(0)} × {NativeMethods.GetSystemMetrics(1)}

                   Путь к картинке для рабочего стола: {wallpaper}

                   Контрастность сглаживания шрифтов: {contrast}

                   Цвет рабочего стола: [R = {desktopColor.R}, G = {desktopColor.G}, B = {desktopColor.B}]

                   Дата (UTC): {systemTime.Day:00}.{systemTime.Month:00}.{systemTime.Year:0000}
                   """;
        }
        finally
        {
            Marshal.FreeHGlobal(wallpaperPointer);
            Marshal.FreeHGlobal(contrastPointer);
        }
    }

    private static string GetBootMode(int mode) => mode switch
    {
        0 => "Обычная загрузка (Normal boot)",
        1 => "Безопасный режим (Safe mode)",
        2 => "Безопасный режим с сетью",
        _ => $"Неизвестный режим ({mode})"
    };

    private VariantInfo CurrentVariant => VariantData.All[variantBox.SelectedIndex];

    private void RefreshInformation()
    {
        // Для строк Win32 API я заранее создаю изменяемые буферы StringBuilder.
        // После вызова системная функция записывает результат прямо в выделенный буфер.
        var computerBuffer = new StringBuilder(256);
        uint computerSize = (uint)computerBuffer.Capacity;
        NativeMethods.GetComputerName(computerBuffer, ref computerSize);

        var userBuffer = new StringBuilder(256);
        uint userSize = (uint)userBuffer.Capacity;
        NativeMethods.GetUserName(userBuffer, ref userSize);

        var windowsPath = new StringBuilder(260);
        var systemPath = new StringBuilder(260);
        var tempPath = new StringBuilder(260);
        NativeMethods.GetWindowsDirectory(windowsPath, (uint)windowsPath.Capacity);
        NativeMethods.GetSystemDirectory(systemPath, (uint)systemPath.Capacity);
        NativeMethods.GetTempPath((uint)tempPath.Capacity, tempPath);
        NativeMethods.GetSystemInfo(out var systemInfo);

        NativeMethods.GetSystemTime(out var utc);
        NativeMethods.GetLocalTime(out var local);
        NativeMethods.GetTimeZoneInformation(out var timeZone);

        // SPI_GETMOUSE возвращает сразу три целых числа. Поэтому я выделяю неуправляемую память,
        // передаю её адрес Windows, а затем читаю значения через Marshal.
        var mouse = Marshal.AllocHGlobal(sizeof(int) * 3);
        try
        {
            NativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMOUSE, 0, mouse, 0);
            var mouseThreshold1 = Marshal.ReadInt32(mouse);
            var mouseThreshold2 = Marshal.ReadInt32(mouse, sizeof(int));
            var mouseAcceleration = Marshal.ReadInt32(mouse, sizeof(int) * 2);

            var keyboardSpeedPointer = Marshal.AllocHGlobal(sizeof(int));
            var beepPointer = Marshal.AllocHGlobal(sizeof(int));
            try
            {
                NativeMethods.SystemParametersInfo(NativeMethods.SPI_GETKEYBOARDSPEED, 0, keyboardSpeedPointer, 0);
                NativeMethods.SystemParametersInfo(NativeMethods.SPI_GETBEEP, 0, beepPointer, 0);

                var report = new StringBuilder();
                report.AppendLine("ЛАБОРАТОРНАЯ РАБОТА № 1");
                report.AppendLine("Функции получения системной информации (Win32 API)");
                report.AppendLine(new string('=', 68));
                report.AppendLine($"Вариант:                 {variantBox.SelectedIndex + 1}");
                report.AppendLine($"Имя компьютера:          {computerBuffer}");
                report.AppendLine($"Имя пользователя:        {userBuffer}");
                report.AppendLine();
                report.AppendLine("СИСТЕМНЫЕ КАТАЛОГИ");
                report.AppendLine($"Каталог Windows:         {windowsPath}");
                report.AppendLine($"Системный каталог:       {systemPath}");
                report.AppendLine($"Временный каталог:       {tempPath}");
                report.AppendLine();
                report.AppendLine("ОПЕРАЦИОННАЯ СИСТЕМА И ОБОРУДОВАНИЕ");
                report.AppendLine($"Версия ОС:               {Environment.OSVersion.VersionString}");
                report.AppendLine($"Разрядность ОС:           {(Environment.Is64BitOperatingSystem ? "64 бит" : "32 бита")}");
                report.AppendLine($"Архитектура процессора:  {GetArchitectureName(systemInfo.ProcessorArchitecture)}");
                report.AppendLine($"Количество процессоров:  {systemInfo.NumberOfProcessors}");
                report.AppendLine($"Размер страницы памяти:  {systemInfo.PageSize} байт");
                report.AppendLine();
                report.AppendLine("ТРИ СИСТЕМНЫЕ МЕТРИКИ (GetSystemMetrics)");
                report.AppendLine($"Ширина экрана:            {NativeMethods.GetSystemMetrics(0)} px");
                report.AppendLine($"Высота экрана:            {NativeMethods.GetSystemMetrics(1)} px");
                report.AppendLine($"Количество кнопок мыши:  {NativeMethods.GetSystemMetrics(43)}");
                report.AppendLine();
                report.AppendLine("ТРИ СИСТЕМНЫХ ПАРАМЕТРА (SystemParametersInfo)");
                report.AppendLine($"Скорость клавиатуры:     {Marshal.ReadInt32(keyboardSpeedPointer)} (0–31)");
                report.AppendLine($"Системный звуковой сигнал: {(Marshal.ReadInt32(beepPointer) != 0 ? "включён" : "выключен")}");
                report.AppendLine($"Мышь: пороги {mouseThreshold1}/{mouseThreshold2}, ускорение {mouseAcceleration}");
                report.AppendLine();
                report.AppendLine("ФУНКЦИИ ВРЕМЕНИ");
                report.AppendLine($"Системное время (UTC):   {utc}");
                report.AppendLine($"Локальное время:         {local}");
                report.AppendLine($"Часовой пояс:            {timeZone.StandardName}, смещение {timeZone.Bias} мин.");
                report.AppendLine($"Время работы системы:    {TimeSpan.FromMilliseconds(NativeMethods.GetTickCount64()):g}");
                report.AppendLine();
                report.AppendLine(BuildAdditionalApiResults());
                output.Text = report.ToString();
            }
            finally
            {
                Marshal.FreeHGlobal(keyboardSpeedPointer);
                Marshal.FreeHGlobal(beepPointer);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(mouse);
        }
    }

    private string BuildAdditionalApiResults()
    {
        NativeMethods.GetCursorPos(out var cursor);
        var layout = NativeMethods.GetKeyboardLayout(0).ToInt64();
        var commandLine = Marshal.PtrToStringUni(NativeMethods.GetCommandLine()) ?? "";
        var capsLock = (NativeMethods.GetKeyState(0x14) & 1) != 0;

        return $"""
               ДОПОЛНИТЕЛЬНЫЕ WIN32 API
               ANSI-кодовая страница:   {NativeMethods.GetACP()}
               OEM-кодовая страница:    {NativeMethods.GetOEMCP()}
               Системный LangID:         0x{NativeMethods.GetSystemDefaultLangID():X4}
               Пользовательский LangID:  0x{NativeMethods.GetUserDefaultLangID():X4}
               Системный LCID:           0x{NativeMethods.GetSystemDefaultLCID():X4}
               Пользовательский LCID:    0x{NativeMethods.GetUserDefaultLCID():X4}
               Двойной щелчок:           {NativeMethods.GetDoubleClickTime()} мс
               Мигание каретки:          {NativeMethods.GetCaretBlinkTime()} мс
               Тип клавиатуры:           {NativeMethods.GetKeyboardType(0)}
               Позиция курсора:          X={cursor.X}, Y={cursor.Y}
               Раскладка клавиатуры:     0x{layout:X}
               Caps Lock:                {(capsLock ? "включён" : "выключен")}
               Командная строка:         {commandLine}
               """;
    }

    private void LoadVariant()
    {
        if (variantBox.SelectedIndex < 0)
            return;

        // Перед сменой варианта я обязательно возвращаю исходные цвета Windows.
        // Так эксперимент в лабораторной не изменяет оформление системы навсегда.
        RestoreTrackedColors();
        colorPanel.Controls.Clear();
        originalColors.Clear();

        foreach (var item in CurrentVariant.Colors)
        {
            var current = NativeMethods.GetSysColor(item.Index);
            originalColors[item.Index] = current;
            colorPanel.Controls.Add(CreateColorRow(item, ColorRefToColor(current)));
        }

        variantFunctions.Text =
            $"ВАРИАНТ {variantBox.SelectedIndex + 1}\r\n\r\n" +
            "Функции времени:\r\n  • " + string.Join("\r\n  • ", CurrentVariant.TimeFunctions) +
            "\r\n\r\nДополнительные API-функции:\r\n  • " +
            string.Join("\r\n  • ", CurrentVariant.AdditionalFunctions) +
            "\r\n\r\nПримечание: функции, изменяющие время, параметры Windows или " +
            "завершающие сеанс, перечислены согласно заданию, но автоматически не вызываются.";

        if (output.IsHandleCreated)
            RefreshInformation();
    }

    private Control CreateColorRow(ColorItem item, Color initialColor)
    {
        // Для каждой системной константы я создаю строку с образцом цвета,
        // кнопкой выбора нового цвета и отдельной кнопкой восстановления.
        var row = new TableLayoutPanel
        {
            Width = 760,
            Height = 72,
            ColumnCount = 4,
            Margin = new Padding(0, 0, 0, 10)
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var swatch = new Panel
        {
            BackColor = initialColor,
            Width = 64,
            Height = 36,
            BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Left
        };
        var name = new Label
        {
            Text = $"{item.Name}\r\nIndex = {item.Index}",
            AutoSize = true,
            Anchor = AnchorStyles.Left
        };
        var change = MakeButton("Изменить…", (_, _) =>
        {
            using var dialog = new ColorDialog { Color = swatch.BackColor, FullOpen = true };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            var colorRef = ColorToColorRef(dialog.Color);
            if (NativeMethods.SetSysColors(1, [item.Index], [colorRef]))
                swatch.BackColor = dialog.Color;
            else
                ShowWin32Error("Не удалось изменить системный цвет.");
        });
        var restore = MakeButton("Восстановить", (_, _) =>
        {
            if (!originalColors.TryGetValue(item.Index, out var original))
                return;
            if (NativeMethods.SetSysColors(1, [item.Index], [original]))
                swatch.BackColor = ColorRefToColor(original);
        });

        row.Controls.Add(name, 0, 0);
        row.Controls.Add(swatch, 1, 0);
        row.Controls.Add(change, 2, 0);
        row.Controls.Add(restore, 3, 0);
        return row;
    }

    private void SaveReport()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "Текстовый отчёт (*.txt)|*.txt",
            FileName = $"Лабораторная_1_вариант_{variantBox.SelectedIndex + 1}.txt"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            File.WriteAllText(dialog.FileName, output.Text, Encoding.UTF8);
    }

    private void RestoreColorsOnClose(object? sender, CancelEventArgs e)
    {
        RestoreTrackedColors();
    }

    private void RestoreTrackedColors()
    {
        if (originalColors.Count > 0)
        {
            NativeMethods.SetSysColors(
                originalColors.Count,
                originalColors.Keys.ToArray(),
                originalColors.Values.ToArray());
        }
    }

    private static string GetArchitectureName(ushort architecture) => architecture switch
    {
        0 => "x86",
        5 => "ARM",
        9 => "x64",
        12 => "ARM64",
        _ => $"код {architecture}"
    };

    private static uint ColorToColorRef(Color color) =>
        (uint)(color.R | color.G << 8 | color.B << 16);

    private static Color ColorRefToColor(uint color) =>
        Color.FromArgb((int)(color & 0xFF), (int)((color >> 8) & 0xFF), (int)((color >> 16) & 0xFF));

    private void ShowWin32Error(string message)
    {
        var error = new Win32Exception(Marshal.GetLastWin32Error());
        MessageBox.Show(this, $"{message}\r\n{error.Message}", "Ошибка Win32 API",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
