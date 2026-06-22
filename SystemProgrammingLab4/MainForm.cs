using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace SystemProgrammingLab4;

// Интерфейс повторяет этапы задания: сначала текущий процесс, затем идентификация
// модуля и отдельные таблицы процессов, потоков и DLL выбранного процесса.
public sealed class MainForm : Form
{
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TextBox processSteps = new();
    private readonly TextBox moduleInput = new();
    private readonly TextBox moduleResult = new();
    private readonly DataGridView processGrid = CreateGrid();
    private readonly DataGridView threadGrid = CreateGrid();
    private readonly DataGridView moduleGrid = CreateGrid();
    private readonly Label processStatus = new();
    private readonly Label threadStatus = new();
    private readonly Label moduleStatus = new();
    private readonly BindingList<ProcessRow> processes = new();
    private readonly BindingList<ThreadRow> threads = new();
    private readonly BindingList<ModuleRow> modules = new();

    public MainForm()
    {
        Text = "Лабораторная работа №4 — Процессы";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1050, 680);
        Size = new Size(1260, 800);
        Font = new Font("Segoe UI", 10F);

        processGrid.DataSource = processes;
        threadGrid.DataSource = threads;
        moduleGrid.DataSource = modules;
        tabs.TabPages.Add(CreateCurrentProcessPage());
        tabs.TabPages.Add(CreateModuleResolverPage());
        tabs.TabPages.Add(CreateProcessesPage());
        tabs.TabPages.Add(CreateThreadsPage());
        tabs.TabPages.Add(CreateModulesPage());
        Controls.Add(tabs);

        Load += (_, _) =>
        {
            RunCurrentProcessSteps();
            ResolveOwnModule();
            RefreshProcesses();
            ConfigureColumns();
            SelectCurrentProcess();
            if (processGrid.CurrentRow?.DataBoundItem is ProcessRow current)
            {
                RefreshThreads(current);
                RefreshModules(current);
            }
        };
    }

    private TabPage CreateCurrentProcessPage()
    {
        var page = new TabPage("Текущий процесс");
        var heading = CreateHeading("Идентификаторы и дескрипторы процесса");
        var run = MakeButton("Выполнить шаги", (_, _) => RunCurrentProcessSteps());
        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 78,
            Padding = new Padding(18, 16, 18, 8),
            WrapContents = false
        };
        top.Controls.Add(heading);
        top.Controls.Add(run);
        processSteps.Dock = DockStyle.Fill;
        processSteps.Multiline = true;
        processSteps.ReadOnly = true;
        processSteps.ScrollBars = ScrollBars.Both;
        processSteps.WordWrap = false;
        processSteps.Font = new Font("Consolas", 11F);
        processSteps.BackColor = Color.White;
        processSteps.Margin = new Padding(18);
        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 0, 18, 18) };
        host.Controls.Add(processSteps);
        page.Controls.Add(host);
        page.Controls.Add(top);
        return page;
    }

    private TabPage CreateModuleResolverPage()
    {
        var page = new TabPage("Идентификация модуля");
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(24)
        };
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(CreateHeading("Имя, путь и дескриптор модуля"));
        content.Controls.Add(new Label
        {
            Text = "Введите имя библиотеки, полный путь или дескриптор (например, kernel32.dll или 0x7FF...):",
            AutoSize = true,
            Margin = new Padding(0, 14, 0, 8)
        });
        moduleInput.Text = "kernel32.dll";
        moduleInput.Width = 620;
        moduleInput.Margin = new Padding(0, 0, 0, 10);
        content.Controls.Add(moduleInput);
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 12) };
        buttons.Controls.Add(MakeButton("Определить", (_, _) => ResolveModuleInput()));
        buttons.Controls.Add(MakeButton("Модуль своей программы", (_, _) => ResolveOwnModule()));
        content.Controls.Add(buttons);
        content.Controls.Add(new Label { Text = "Результат:", AutoSize = true, Margin = new Padding(0, 0, 0, 6) });
        moduleResult.Dock = DockStyle.Fill;
        moduleResult.Multiline = true;
        moduleResult.ReadOnly = true;
        moduleResult.Font = new Font("Consolas", 11F);
        moduleResult.BackColor = Color.White;
        content.Controls.Add(moduleResult);
        page.Controls.Add(content);
        return page;
    }

    private TabPage CreateProcessesPage()
    {
        var page = new TabPage("Процессы");
        var toolbar = CreateToolbar();
        toolbar.Controls.Add(MakeButton("Обновить", (_, _) => RefreshProcesses()));
        toolbar.Controls.Add(MakeButton("Потоки и модули", (_, _) => InspectSelectedProcess()));
        processStatus.AutoSize = true;
        processStatus.Margin = new Padding(12, 7, 0, 0);
        toolbar.Controls.Add(processStatus);
        processGrid.CellDoubleClick += (_, _) => InspectSelectedProcess();
        page.Controls.Add(processGrid);
        page.Controls.Add(toolbar);
        return page;
    }

    private TabPage CreateThreadsPage()
    {
        var page = new TabPage("Потоки процесса");
        threadStatus.Dock = DockStyle.Top;
        threadStatus.Height = 48;
        threadStatus.Padding = new Padding(12, 14, 12, 8);
        page.Controls.Add(threadGrid);
        page.Controls.Add(threadStatus);
        return page;
    }

    private TabPage CreateModulesPage()
    {
        var page = new TabPage("Модули процесса");
        moduleStatus.Dock = DockStyle.Top;
        moduleStatus.Height = 48;
        moduleStatus.Padding = new Padding(12, 14, 12, 8);
        page.Controls.Add(moduleGrid);
        page.Controls.Add(moduleStatus);
        return page;
    }

    private void RunCurrentProcessSteps()
    {
        // Здесь я намеренно выполняю функции по порядку из методички,
        // чтобы в отчёте было видно отличие идентификатора от двух видов дескрипторов.
        var report = new StringBuilder();
        var processId = NativeMethods.GetCurrentProcessId();
        var pseudoHandle = NativeMethods.GetCurrentProcess();
        report.AppendLine($"1. GetCurrentProcessId");
        report.AppendLine($"   ID текущего процесса: {processId}");
        report.AppendLine();
        report.AppendLine("2. GetCurrentProcess");
        report.AppendLine($"   Псевдодескриптор: {FormatHandle(pseudoHandle)}");
        report.AppendLine();

        IntPtr duplicatedHandle = IntPtr.Zero;
        IntPtr openedHandle = IntPtr.Zero;
        try
        {
            // Дублированный и открытый дескрипторы являются настоящими объектами,
            // поэтому в блоке finally я обязана закрыть оба через CloseHandle.
            if (!NativeMethods.DuplicateHandle(
                pseudoHandle, pseudoHandle, pseudoHandle, out duplicatedHandle,
                0, false, NativeMethods.DuplicateSameAccess))
                ThrowLastError("DuplicateHandle завершилась ошибкой");
            report.AppendLine("3. DuplicateHandle");
            report.AppendLine($"   Настоящий дескриптор: {FormatHandle(duplicatedHandle)}");
            report.AppendLine();

            openedHandle = NativeMethods.OpenProcess(
                NativeMethods.ProcessQueryInformation | NativeMethods.ProcessVmRead,
                false, processId);
            if (openedHandle == IntPtr.Zero)
                ThrowLastError("OpenProcess завершилась ошибкой");
            report.AppendLine("4. OpenProcess");
            report.AppendLine($"   Копия дескриптора: {FormatHandle(openedHandle)}");
            report.AppendLine();
        }
        catch (Exception exception)
        {
            report.AppendLine($"Ошибка: {exception.Message}");
        }
        finally
        {
            if (duplicatedHandle != IntPtr.Zero)
            {
                NativeMethods.CloseHandle(duplicatedHandle);
                report.AppendLine($"5. CloseHandle: закрыт дескриптор DuplicateHandle ({FormatHandle(duplicatedHandle)})");
            }
            if (openedHandle != IntPtr.Zero)
            {
                NativeMethods.CloseHandle(openedHandle);
                report.AppendLine($"6. CloseHandle: закрыт дескриптор OpenProcess ({FormatHandle(openedHandle)})");
            }
        }
        processSteps.Text = report.ToString();
    }

    private void ResolveOwnModule()
    {
        var handle = NativeMethods.GetModuleHandle(null);
        ShowModuleResult(handle, Path.GetFileName(Application.ExecutablePath));
    }

    private void ResolveModuleInput()
    {
        var input = moduleInput.Text.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(input)) return;

        IntPtr handle;
        string name;
        if (TryParseHandle(input, out handle))
        {
            name = "определено по дескриптору";
        }
        else
        {
            name = Path.GetFileName(input);
            handle = NativeMethods.GetModuleHandle(name);
            if (handle == IntPtr.Zero)
            {
                moduleResult.Text = "Модуль не загружен в текущий процесс.\r\n" +
                    $"GetLastError: {Marshal.GetLastWin32Error()}";
                return;
            }
        }
        ShowModuleResult(handle, name);
    }

    private void ShowModuleResult(IntPtr handle, string suppliedName)
    {
        var path = new StringBuilder(1024);
        var length = NativeMethods.GetModuleFileName(handle, path, path.Capacity);
        if (length == 0)
        {
            moduleResult.Text = $"Не удалось определить модуль. GetLastError: {Marshal.GetLastWin32Error()}";
            return;
        }
        moduleResult.Text = $"Передано:   {suppliedName}\r\n" +
            $"Имя модуля: {Path.GetFileName(path.ToString())}\r\n" +
            $"Полный путь: {path}\r\n" +
            $"Дескриптор: {FormatHandle(handle)}";
    }

    private void RefreshProcesses()
    {
        // Один системный снимок даёт базовые свойства процессов. Для памяти и полного пути
        // я дополнительно открываю каждый доступный процесс и сразу закрываю его дескриптор.
        processes.RaiseListChangedEvents = false;
        processes.Clear();
        var snapshot = NativeMethods.CreateToolhelp32Snapshot(NativeMethods.Th32csSnapProcess, 0);
        if (snapshot == NativeMethods.InvalidHandleValue)
        {
            ShowLastError("Не удалось получить снимок процессов.");
            processes.RaiseListChangedEvents = true;
            processes.ResetBindings();
            return;
        }

        try
        {
            var entry = NewProcessEntry();
            if (NativeMethods.Process32First(snapshot, ref entry))
            {
                do
                {
                    ulong workingSet = 0;
                    var fullPath = "нет доступа";
                    var process = NativeMethods.OpenProcess(
                        NativeMethods.ProcessQueryInformation | NativeMethods.ProcessVmRead,
                        false, entry.ProcessId);
                    if (process != IntPtr.Zero)
                    {
                        try
                        {
                            var counters = new NativeMethods.ProcessMemoryCounters
                            {
                                Size = (uint)Marshal.SizeOf<NativeMethods.ProcessMemoryCounters>()
                            };
                            if (NativeMethods.GetProcessMemoryInfo(process, ref counters, counters.Size))
                                workingSet = counters.WorkingSetSize.ToUInt64();
                            var path = new StringBuilder(1024);
                            uint pathSize = (uint)path.Capacity;
                            if (NativeMethods.QueryFullProcessImageName(process, 0, path, ref pathSize))
                                fullPath = path.ToString();
                        }
                        finally { NativeMethods.CloseHandle(process); }
                    }
                    processes.Add(new ProcessRow(
                        entry.ExecutableFile, entry.ProcessId, entry.ParentProcessId,
                        entry.ThreadCount, entry.PriorityClassBase,
                        workingSet == 0 ? "нет доступа" : FormatBytes(workingSet), fullPath));
                    entry = NewProcessEntry();
                } while (NativeMethods.Process32Next(snapshot, ref entry));
            }
        }
        finally
        {
            NativeMethods.CloseHandle(snapshot);
            processes.RaiseListChangedEvents = true;
            processes.ResetBindings();
        }
        processStatus.Text = $"Процессов: {processes.Count}";
        SelectCurrentProcess();
    }

    private void InspectSelectedProcess()
    {
        if (processGrid.CurrentRow?.DataBoundItem is not ProcessRow process)
        {
            MessageBox.Show(this, "Выберите процесс.", "Процессы",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        RefreshThreads(process);
        RefreshModules(process);
        tabs.SelectedIndex = 3;
    }

    private void RefreshThreads(ProcessRow process)
    {
        // Снимок потоков является общесистемным, поэтому я фильтрую записи
        // по OwnerProcessId выбранного пользователем процесса.
        threads.RaiseListChangedEvents = false;
        threads.Clear();
        var snapshot = NativeMethods.CreateToolhelp32Snapshot(NativeMethods.Th32csSnapThread, 0);
        if (snapshot != NativeMethods.InvalidHandleValue)
        {
            try
            {
                var entry = NewThreadEntry();
                if (NativeMethods.Thread32First(snapshot, ref entry))
                {
                    do
                    {
                        if (entry.OwnerProcessId == process.ProcessId)
                            threads.Add(new ThreadRow(entry.ThreadId, entry.OwnerProcessId,
                                entry.BasePriority, entry.PriorityDelta));
                        entry = NewThreadEntry();
                    } while (NativeMethods.Thread32Next(snapshot, ref entry));
                }
            }
            finally { NativeMethods.CloseHandle(snapshot); }
        }
        threads.RaiseListChangedEvents = true;
        threads.ResetBindings();
        threadStatus.Text = $"Процесс: {process.Name} (PID {process.ProcessId}). Потоков: {threads.Count}";
    }

    private void RefreshModules(ProcessRow process)
    {
        // Флаги SNAPMODULE и SNAPMODULE32 вместе позволяют увидеть модули
        // как своей, так и другой разрядности, если Windows предоставляет доступ.
        modules.RaiseListChangedEvents = false;
        modules.Clear();
        var snapshot = NativeMethods.CreateToolhelp32Snapshot(
            NativeMethods.Th32csSnapModule | NativeMethods.Th32csSnapModule32,
            process.ProcessId);
        if (snapshot != NativeMethods.InvalidHandleValue)
        {
            try
            {
                var entry = NewModuleEntry();
                if (NativeMethods.Module32First(snapshot, ref entry))
                {
                    do
                    {
                        modules.Add(new ModuleRow(
                            entry.ModuleName,
                            FormatHandle(entry.ModuleHandle),
                            FormatHandle(entry.BaseAddress),
                            FormatBytes(entry.BaseSize),
                            entry.ExecutablePath));
                        entry = NewModuleEntry();
                    } while (NativeMethods.Module32Next(snapshot, ref entry));
                }
            }
            finally { NativeMethods.CloseHandle(snapshot); }
        }
        modules.RaiseListChangedEvents = true;
        modules.ResetBindings();
        moduleStatus.Text = modules.Count == 0
            ? $"Процесс: {process.Name} (PID {process.ProcessId}). Нет доступа к списку модулей."
            : $"Процесс: {process.Name} (PID {process.ProcessId}). Модулей: {modules.Count}";
    }

    private void SelectCurrentProcess()
    {
        var currentId = NativeMethods.GetCurrentProcessId();
        foreach (DataGridViewRow row in processGrid.Rows)
        {
            if (row.DataBoundItem is ProcessRow process && process.ProcessId == currentId)
            {
                row.Selected = true;
                processGrid.CurrentCell = row.Cells[0];
                break;
            }
        }
    }

    private void ConfigureColumns()
    {
        SetHeader(processGrid, nameof(ProcessRow.Name), "Процесс");
        SetHeader(processGrid, nameof(ProcessRow.ProcessId), "PID");
        SetHeader(processGrid, nameof(ProcessRow.ParentProcessId), "Родительский PID");
        SetHeader(processGrid, nameof(ProcessRow.Threads), "Потоки");
        SetHeader(processGrid, nameof(ProcessRow.BasePriority), "Базовый приоритет");
        SetHeader(processGrid, nameof(ProcessRow.WorkingSet), "Рабочий набор");
        SetHeader(processGrid, nameof(ProcessRow.FullPath), "Полный путь");
        SetHeader(threadGrid, nameof(ThreadRow.ThreadId), "ID потока");
        SetHeader(threadGrid, nameof(ThreadRow.OwnerProcessId), "ID процесса");
        SetHeader(threadGrid, nameof(ThreadRow.BasePriority), "Базовый приоритет");
        SetHeader(threadGrid, nameof(ThreadRow.PriorityDelta), "Изменение приоритета");
        SetHeader(moduleGrid, nameof(ModuleRow.Name), "Модуль");
        SetHeader(moduleGrid, nameof(ModuleRow.Handle), "Дескриптор");
        SetHeader(moduleGrid, nameof(ModuleRow.BaseAddress), "Базовый адрес");
        SetHeader(moduleGrid, nameof(ModuleRow.Size), "Размер");
        SetHeader(moduleGrid, nameof(ModuleRow.FullPath), "Полный путь");
    }

    private static NativeMethods.ProcessEntry32 NewProcessEntry() => new()
    {
        Size = (uint)Marshal.SizeOf<NativeMethods.ProcessEntry32>()
    };
    private static NativeMethods.ThreadEntry32 NewThreadEntry() => new()
    {
        Size = (uint)Marshal.SizeOf<NativeMethods.ThreadEntry32>()
    };
    private static NativeMethods.ModuleEntry32 NewModuleEntry() => new()
    {
        Size = (uint)Marshal.SizeOf<NativeMethods.ModuleEntry32>()
    };

    private static bool TryParseHandle(string value, out IntPtr handle)
    {
        var normalized = value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? value[2..] : value;
        if (long.TryParse(normalized, System.Globalization.NumberStyles.HexNumber, null, out var number))
        {
            handle = new IntPtr(number);
            return true;
        }
        handle = IntPtr.Zero;
        return false;
    }

    private static DataGridView CreateGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        AutoGenerateColumns = true,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
        MultiSelect = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
    private static FlowLayoutPanel CreateToolbar() => new()
    {
        Dock = DockStyle.Top,
        Height = 54,
        Padding = new Padding(10, 10, 10, 6),
        WrapContents = false
    };
    private static Label CreateHeading(string text) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", 17F, FontStyle.Bold),
        AutoSize = true,
        Margin = new Padding(0, 0, 24, 0)
    };
    private static Button MakeButton(string text, EventHandler click)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 36, Margin = new Padding(0, 0, 10, 0) };
        button.Click += click;
        return button;
    }
    private static void SetHeader(DataGridView grid, string name, string header)
    {
        if (grid.Columns[name] is { } column) column.HeaderText = header;
    }
    private static string FormatHandle(IntPtr handle) => $"{handle.ToInt64()} (0x{handle.ToInt64():X})";
    private static string FormatBytes(ulong bytes)
    {
        string[] units = ["Б", "КБ", "МБ", "ГБ"];
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return $"{value:N2} {units[unit]}";
    }
    private static void ThrowLastError(string message) =>
        throw new Win32Exception(Marshal.GetLastWin32Error(), message);
    private void ShowLastError(string message)
    {
        var exception = new Win32Exception(Marshal.GetLastWin32Error());
        MessageBox.Show(this, $"{message}\r\n{exception.Message}", "Ошибка Win32 API",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
