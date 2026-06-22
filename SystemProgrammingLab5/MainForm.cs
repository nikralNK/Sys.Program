using System.ComponentModel;

namespace SystemProgrammingLab5;

// На форме я запускаю два опыта с одинаковыми параметрами:
// первый без защиты общего счёта, второй — с выбранным механизмом синхронизации.
public sealed class MainForm : Form
{
    private readonly NumericUpDown initialBalance = CreateNumber(1000, 100, 1_000_000, 100);
    private readonly NumericUpDown clientCount = CreateNumber(12, 2, 64, 1);
    private readonly NumericUpDown withdrawal = CreateNumber(150, 1, 100_000, 10);
    private readonly ComboBox synchronization = new();
    private readonly Button runButton = new();
    private readonly Button cancelButton = new();
    private readonly DataGridView resultGrid = CreateGrid();
    private readonly TextBox logOutput = new();
    private readonly Label status = new();
    private readonly BindingList<SimulationResultRow> results = new();
    private CancellationTokenSource? cancellation;

    public MainForm()
    {
        Text = "Лабораторная работа №5 — Синхронизация потоков";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 680);
        Size = new Size(1200, 800);
        Font = new Font("Segoe UI", 10F);

        synchronization.DropDownStyle = ComboBoxStyle.DropDownList;
        synchronization.Items.AddRange(["CRITICAL_SECTION", "Mutex", "Semaphore (3 места)"]);
        synchronization.SelectedIndex = 0;

        var header = CreateHeader();
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 260,
            FixedPanel = FixedPanel.Panel1
        };
        resultGrid.DataSource = results;
        split.Panel1.Padding = new Padding(12, 0, 12, 10);
        split.Panel1.Controls.Add(resultGrid);
        logOutput.Dock = DockStyle.Fill;
        logOutput.Multiline = true;
        logOutput.ReadOnly = true;
        logOutput.ScrollBars = ScrollBars.Both;
        logOutput.WordWrap = false;
        logOutput.Font = new Font("Consolas", 10F);
        logOutput.BackColor = Color.White;
        split.Panel2.Padding = new Padding(12, 10, 12, 12);
        split.Panel2.Controls.Add(logOutput);
        Controls.Add(split);
        Controls.Add(header);

        Shown += (_, _) => ConfigureColumns();
        FormClosing += (_, _) => cancellation?.Cancel();
    }

    private Control CreateHeader()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 142,
            ColumnCount = 9,
            Padding = new Padding(14, 12, 14, 10)
        };
        for (var i = 0; i < 8; i++) panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var title = new Label
        {
            Text = "Общий банковский счёт",
            Font = new Font("Segoe UI", 17F, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        };
        panel.Controls.Add(title, 0, 0);
        panel.SetColumnSpan(title, 9);

        AddSetting(panel, "Начальный баланс", initialBalance, 0);
        AddSetting(panel, "Клиенты", clientCount, 2);
        AddSetting(panel, "Сумма снятия", withdrawal, 4);
        AddSetting(panel, "Метод", synchronization, 6);
        runButton.Text = "Сравнить";
        runButton.AutoSize = true;
        runButton.Height = 36;
        runButton.Click += RunComparison;
        panel.Controls.Add(runButton, 8, 1);
        cancelButton.Text = "Остановить";
        cancelButton.AutoSize = true;
        cancelButton.Enabled = false;
        cancelButton.Click += (_, _) => cancellation?.Cancel();
        panel.Controls.Add(cancelButton, 8, 2);
        status.AutoSize = true;
        status.Margin = new Padding(0, 8, 0, 0);
        panel.Controls.Add(status, 0, 2);
        panel.SetColumnSpan(status, 8);
        return panel;
    }

    private async void RunComparison(object? sender, EventArgs e)
    {
        // Симуляции выполняются асинхронно, поэтому окно не зависает,
        // а пользователь при необходимости может отменить эксперимент.
        cancellation?.Dispose();
        cancellation = new CancellationTokenSource();
        runButton.Enabled = false;
        cancelButton.Enabled = true;
        results.Clear();
        logOutput.Clear();
        status.Text = "Выполняется сравнение...";

        var configuration = new SimulationConfiguration(
            (int)initialBalance.Value, (int)clientCount.Value, (int)withdrawal.Value);
        var selectedMode = synchronization.SelectedIndex switch
        {
            0 => SynchronizationMode.CriticalSection,
            1 => SynchronizationMode.Mutex,
            _ => SynchronizationMode.Semaphore
        };

        try
        {
            var unsafeResult = await BankSimulation.RunAsync(
                configuration, SynchronizationMode.None, cancellation.Token);
            AddResult(unsafeResult);
            var synchronizedResult = await BankSimulation.RunAsync(
                configuration, selectedMode, cancellation.Token);
            AddResult(synchronizedResult);
            ShowLogs(unsafeResult, synchronizedResult);
            status.Text = synchronizedResult.InvariantViolations == 0
                ? "Синхронизация сохранила целостность общего счёта."
                : "Обнаружено нарушение целостности — проверьте параметры запуска.";
        }
        catch (OperationCanceledException)
        {
            status.Text = "Выполнение остановлено.";
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Ошибка",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            status.Text = "Выполнение завершилось ошибкой.";
        }
        finally
        {
            runButton.Enabled = true;
            cancelButton.Enabled = false;
        }
    }

    private void AddResult(SimulationResult result) => results.Add(new SimulationResultRow(
        result.Mode,
        result.InitialBalance,
        result.TotalWithdrawn,
        result.FinalBalance,
        result.Operations,
        result.InvariantViolations,
        result.MaximumConcurrentClients,
        result.ElapsedMilliseconds));

    private void ShowLogs(params SimulationResult[] simulationResults)
    {
        var lines = new List<string>();
        foreach (var result in simulationResults)
        {
            lines.Add(new string('=', 78));
            lines.Add(result.Mode);
            lines.Add(new string('=', 78));
            lines.AddRange(result.Log);
            lines.Add($"Итог: снято {result.TotalWithdrawn}, баланс {result.FinalBalance}, " +
                $"нарушений {result.InvariantViolations}");
            lines.Add("");
        }
        logOutput.Lines = lines.ToArray();
    }

    private void ConfigureColumns()
    {
        SetHeader(nameof(SimulationResultRow.Mode), "Режим");
        SetHeader(nameof(SimulationResultRow.InitialBalance), "Начальный баланс");
        SetHeader(nameof(SimulationResultRow.TotalWithdrawn), "Снято");
        SetHeader(nameof(SimulationResultRow.FinalBalance), "Итоговый баланс");
        SetHeader(nameof(SimulationResultRow.Operations), "Операции");
        SetHeader(nameof(SimulationResultRow.InvariantViolations), "Нарушения");
        SetHeader(nameof(SimulationResultRow.MaximumConcurrentClients), "Одновременно");
        SetHeader(nameof(SimulationResultRow.ElapsedMilliseconds), "Время, мс");
    }

    private void SetHeader(string name, string header)
    {
        if (resultGrid.Columns[name] is { } column) column.HeaderText = header;
    }

    private static void AddSetting(TableLayoutPanel panel, string label, Control control, int column)
    {
        panel.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 7, 8, 0)
        }, column, 1);
        control.Width = 120;
        control.Margin = new Padding(0, 2, 18, 0);
        panel.Controls.Add(control, column + 1, 1);
    }

    private static NumericUpDown CreateNumber(decimal value, decimal minimum, decimal maximum, decimal increment) => new()
    {
        Minimum = minimum,
        Maximum = maximum,
        Increment = increment,
        Value = value,
        ThousandsSeparator = true
    };

    private static DataGridView CreateGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoGenerateColumns = true,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
        MultiSelect = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
}

internal sealed record SimulationResultRow(
    string Mode,
    int InitialBalance,
    int TotalWithdrawn,
    int FinalBalance,
    int Operations,
    int InvariantViolations,
    int MaximumConcurrentClients,
    long ElapsedMilliseconds);
