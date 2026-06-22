namespace SystemProgrammingLab6.Master;

// Форма ведущего процесса показывает исходные числа, результат ведомого
// и подробный журнал CreateFileMapping, CreateProcess и WaitForSingleObject.
public sealed class MainForm : Form
{
    private readonly TextBox filePath = new();
    private readonly TextBox input = CreateDataBox();
    private readonly TextBox output = CreateDataBox();
    private readonly TextBox log = CreateDataBox();
    private readonly NumericUpDown count = new() { Minimum = 5, Maximum = 500, Value = 30 };
    private readonly Button runButton = new();

    public MainForm()
    {
        Text = "Лабораторная работа №6 — Межпроцессное взаимодействие";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 680);
        Size = new Size(1200, 800);
        Font = new Font("Segoe UI", 10F);

        var header = CreateHeader();
        var data = new SplitContainer
        {
            Dock = DockStyle.Top,
            Height = 230,
            SplitterDistance = 575,
            Padding = new Padding(12, 0, 12, 10)
        };
        data.Panel1.Controls.Add(CreateLabeledPanel("Исходные целые числа", input));
        data.Panel2.Controls.Add(CreateLabeledPanel("Результат ведомого процесса", output));
        var logPanel = CreateLabeledPanel("Этапы Win32 IPC", log);
        logPanel.Dock = DockStyle.Fill;
        Controls.Add(logPanel);
        Controls.Add(data);
        Controls.Add(header);

        Shown += (_, _) => GenerateNumbers();
    }

    private Control CreateHeader()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 132,
            ColumnCount = 7,
            Padding = new Padding(14, 12, 14, 10)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 2; i < 7; i++) panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var title = new Label
        {
            Text = "Блочная сортировка в отдельном процессе",
            Font = new Font("Segoe UI", 17F, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        };
        panel.Controls.Add(title, 0, 0);
        panel.SetColumnSpan(title, 7);
        panel.Controls.Add(new Label { Text = "Файл:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        filePath.Text = Path.Combine(AppContext.BaseDirectory, "numbers.txt");
        filePath.Dock = DockStyle.Fill;
        panel.Controls.Add(filePath, 1, 1);
        panel.Controls.Add(MakeButton("Обзор...", (_, _) => BrowseFile()), 2, 1);
        panel.Controls.Add(new Label { Text = "Количество:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(14, 0, 6, 0) }, 3, 1);
        count.Width = 76;
        panel.Controls.Add(count, 4, 1);
        panel.Controls.Add(MakeButton("Сгенерировать", (_, _) => GenerateNumbers()), 5, 1);
        runButton.Text = "Запустить IPC";
        runButton.AutoSize = true;
        runButton.Height = 36;
        runButton.Click += RunIpc;
        panel.Controls.Add(runButton, 6, 1);
        return panel;
    }

    private async void RunIpc(object? sender, EventArgs e)
    {
        // Низкоуровневое ожидание выполняю в Task.Run, чтобы интерфейс оставался отзывчивым.
        runButton.Enabled = false;
        output.Clear();
        log.Clear();
        try
        {
            var path = Path.GetFullPath(filePath.Text.Trim().Trim('"'));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var normalized = IpcRunner.NormalizeNumbers(input.Text);
            File.WriteAllText(path, normalized, new System.Text.UTF8Encoding(false));
            var result = await Task.Run(() => IpcRunner.Run(path, Program.GetWorkerPath()));
            output.Text = result.Output;
            log.Lines = result.Stages.Concat([
                $"Ведомый PID: {result.WorkerProcessId}",
                "Результат сохранён в исходном файле.",
                "Все дескрипторы закрыты."
            ]).ToArray();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Ошибка IPC",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            log.Text = exception.ToString();
        }
        finally { runButton.Enabled = true; }
    }

    private void GenerateNumbers()
    {
        var random = new Random();
        input.Text = string.Join(" ", Enumerable.Range(0, (int)count.Value)
            .Select(_ => random.Next(-999, 1000)));
        output.Clear();
        log.Text = "Данные подготовлены. Нажмите «Запустить IPC».";
    }

    private void BrowseFile()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
            CheckFileExists = false,
            FileName = Path.GetFileName(filePath.Text)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        filePath.Text = dialog.FileName;
        if (File.Exists(dialog.FileName)) input.Text = File.ReadAllText(dialog.FileName);
    }

    private static Panel CreateLabeledPanel(string title, Control content)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 28, 0, 0) };
        var label = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        };
        content.Dock = DockStyle.Fill;
        panel.Controls.Add(content);
        panel.Controls.Add(label);
        return panel;
    }

    private static TextBox CreateDataBox() => new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = true,
        Font = new Font("Consolas", 10F),
        BackColor = Color.White
    };

    private static Button MakeButton(string text, EventHandler click)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 34, Margin = new Padding(8, 0, 0, 0) };
        button.Click += click;
        return button;
    }
}
