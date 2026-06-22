using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SystemProgrammingLab3;

// На форме я разделила работу на три логических этапа:
// общая память системы, список процессов и карта памяти выбранного процесса.
public sealed class MainForm : Form
{
    private readonly MemoryBar physicalBar = new();
    private readonly MemoryBar pageFileBar = new();
    private readonly MemoryBar virtualBar = new();
    private readonly Label memorySummary = new();
    private readonly DataGridView processGrid = CreateGrid();
    private readonly DataGridView regionGrid = CreateGrid();
    private readonly Label processStatus = new();
    private readonly Label regionStatus = new();
    private readonly BindingList<ProcessRow> processes = new();
    private readonly BindingList<MemoryRegionRow> regions = new();

    public MainForm()
    {
        Text = "Лабораторная работа №3 — Архитектура памяти Windows";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 650);
        Size = new Size(1220, 780);
        Font = new Font("Segoe UI", 10F);

        processGrid.DataSource = processes;
        regionGrid.DataSource = regions;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(CreateMemoryPage());
        tabs.TabPages.Add(CreateProcessesPage());
        tabs.TabPages.Add(CreateRegionsPage());
        Controls.Add(tabs);

        Load += (_, _) =>
        {
            RefreshMemory();
            RefreshProcesses();
            ConfigureColumns();
        };
    }

    private TabPage CreateMemoryPage()
    {
        var page = new TabPage("Состояние памяти");
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            Padding = new Padding(28, 24, 28, 20)
        };
        var heading = new Label
        {
            Text = "GlobalMemoryStatus",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 18)
        };
        memorySummary.AutoSize = true;
        memorySummary.Margin = new Padding(0, 0, 0, 18);
        var refresh = MakeButton("Обновить", (_, _) => RefreshMemory());
        refresh.Margin = new Padding(0, 8, 0, 0);
        content.Controls.Add(heading);
        content.Controls.Add(memorySummary);
        content.Controls.Add(physicalBar);
        content.Controls.Add(pageFileBar);
        content.Controls.Add(virtualBar);
        content.Controls.Add(refresh);
        page.Controls.Add(content);
        return page;
    }

    private TabPage CreateProcessesPage()
    {
        var page = new TabPage("Процессы");
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 54,
            Padding = new Padding(10, 10, 10, 6),
            WrapContents = false
        };
        toolbar.Controls.Add(MakeButton("Обновить процессы", (_, _) => RefreshProcesses()));
        toolbar.Controls.Add(MakeButton("Построить карту памяти", (_, _) => BuildSelectedMemoryMap()));
        processStatus.AutoSize = true;
        processStatus.Margin = new Padding(16, 8, 0, 0);
        toolbar.Controls.Add(processStatus);
        page.Controls.Add(processGrid);
        page.Controls.Add(toolbar);
        return page;
    }

    private TabPage CreateRegionsPage()
    {
        var page = new TabPage("Карта виртуальной памяти");
        regionStatus.Dock = DockStyle.Top;
        regionStatus.Height = 46;
        regionStatus.Padding = new Padding(12, 13, 12, 8);
        page.Controls.Add(regionGrid);
        page.Controls.Add(regionStatus);
        return page;
    }

    private void RefreshMemory()
    {
        // Перед вызовом Win32 API я обязательно записываю размер структуры в первое поле.
        // Windows использует его, чтобы понять версию переданной структуры.
        var status = new NativeMethods.MemoryStatus
        {
            Length = (uint)Marshal.SizeOf<NativeMethods.MemoryStatus>()
        };
        NativeMethods.GlobalMemoryStatus(ref status);
        var totalPhysical = status.TotalPhysical.ToUInt64();
        var availablePhysical = status.AvailablePhysical.ToUInt64();
        var totalPageFile = status.TotalPageFile.ToUInt64();
        var availablePageFile = status.AvailablePageFile.ToUInt64();
        var totalVirtual = status.TotalVirtual.ToUInt64();
        var availableVirtual = status.AvailableVirtual.ToUInt64();

        memorySummary.Text = $"Общая загрузка памяти: {status.MemoryLoad}%    " +
            $"Размер указателя: {IntPtr.Size * 8} бит";
        physicalBar.SetValue("Физическая память", totalPhysical - availablePhysical, totalPhysical);
        pageFileBar.SetValue("Файл подкачки", totalPageFile - availablePageFile, totalPageFile);
        virtualBar.SetValue("Виртуальная память процесса", totalVirtual - availableVirtual, totalVirtual);
    }

    private void RefreshProcesses()
    {
        // Process32First получает первую запись снимка, а Process32Next
        // позволяет пройти по остальным процессам до конца списка.
        processes.RaiseListChangedEvents = false;
        processes.Clear();
        var snapshot = NativeMethods.CreateToolhelp32Snapshot(NativeMethods.Th32csSnapProcess, 0);
        if (snapshot == NativeMethods.InvalidHandleValue)
        {
            ShowLastError("Не удалось создать снимок процессов.");
            processes.RaiseListChangedEvents = true;
            processes.ResetBindings();
            return;
        }

        try
        {
            var entry = new NativeMethods.ProcessEntry32
            {
                Size = (uint)Marshal.SizeOf<NativeMethods.ProcessEntry32>()
            };
            if (NativeMethods.Process32First(snapshot, ref entry))
            {
                do
                {
                    var workingSet = 0UL;
                    var privateMemory = 0UL;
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
                            {
                                workingSet = counters.WorkingSetSize.ToUInt64();
                                privateMemory = counters.PrivateUsage.ToUInt64();
                            }
                        }
                        finally { NativeMethods.CloseHandle(process); }
                    }

                    processes.Add(new ProcessRow(
                        entry.ExecutableFile,
                        entry.ProcessId,
                        entry.ParentProcessId,
                        entry.ThreadCount,
                        workingSet == 0 ? "нет доступа" : MemoryBar.FormatBytes(workingSet),
                        privateMemory == 0 ? "нет доступа" : MemoryBar.FormatBytes(privateMemory),
                        workingSet));
                    entry.Size = (uint)Marshal.SizeOf<NativeMethods.ProcessEntry32>();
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
    }

    private void BuildSelectedMemoryMap()
    {
        if (processGrid.CurrentRow?.DataBoundItem is not ProcessRow selected)
        {
            MessageBox.Show(this, "Выберите процесс в таблице.", "Карта памяти",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var process = NativeMethods.OpenProcess(
            NativeMethods.ProcessQueryInformation | NativeMethods.ProcessVmRead,
            false, selected.ProcessId);
        if (process == IntPtr.Zero)
        {
            ShowLastError("Нет доступа к выбранному процессу.");
            return;
        }

        regions.RaiseListChangedEvents = false;
        regions.Clear();
        try
        {
            NativeMethods.GetSystemInfo(out var systemInfo);
            var address = (ulong)systemInfo.MinimumApplicationAddress.ToInt64();
            var maximum = (ulong)systemInfo.MaximumApplicationAddress.ToInt64();
            var structureSize = (UIntPtr)(uint)Marshal.SizeOf<NativeMethods.MemoryBasicInformation>();

            // Начинаю с минимального пользовательского адреса и после каждого запроса
            // сдвигаюсь ровно на размер найденной области. Так адреса не перебираются побайтно.
            while (address < maximum && regions.Count < 100_000)
            {
                var result = NativeMethods.VirtualQueryEx(
                    process, new IntPtr((long)address), out var information, structureSize);
                if (result == UIntPtr.Zero) break;
                var regionSize = information.RegionSize.ToUInt64();
                if (regionSize == 0) break;
                regions.Add(new MemoryRegionRow(
                    FormatAddress(information.BaseAddress),
                    FormatAddress(information.AllocationBase),
                    MemoryBar.FormatBytes(regionSize),
                    GetState(information.State),
                    GetProtection(information.Protect),
                    GetMemoryType(information.Type)));
                var next = address + regionSize;
                if (next <= address) break;
                address = next;
            }
        }
        finally
        {
            NativeMethods.CloseHandle(process);
            regions.RaiseListChangedEvents = true;
            regions.ResetBindings();
        }

        regionStatus.Text = $"Процесс: {selected.Name} (PID {selected.ProcessId}). Областей: {regions.Count}";
        var tabs = (TabControl)regionGrid.Parent!.Parent!;
        tabs.SelectedTab = regionGrid.Parent as TabPage;
    }

    private void ConfigureColumns()
    {
        if (processGrid.Columns[nameof(ProcessRow.WorkingSetBytes)] is { } hidden)
            hidden.Visible = false;
        SetHeader(processGrid, nameof(ProcessRow.Name), "Процесс");
        SetHeader(processGrid, nameof(ProcessRow.ProcessId), "PID");
        SetHeader(processGrid, nameof(ProcessRow.ParentProcessId), "Родительский PID");
        SetHeader(processGrid, nameof(ProcessRow.Threads), "Потоки");
        SetHeader(processGrid, nameof(ProcessRow.WorkingSet), "Рабочий набор");
        SetHeader(processGrid, nameof(ProcessRow.PrivateMemory), "Частная память");
        SetHeader(regionGrid, nameof(MemoryRegionRow.BaseAddress), "Базовый адрес");
        SetHeader(regionGrid, nameof(MemoryRegionRow.AllocationBase), "База выделения");
        SetHeader(regionGrid, nameof(MemoryRegionRow.RegionSize), "Размер");
        SetHeader(regionGrid, nameof(MemoryRegionRow.State), "Состояние");
        SetHeader(regionGrid, nameof(MemoryRegionRow.Protection), "Защита");
        SetHeader(regionGrid, nameof(MemoryRegionRow.Type), "Тип");
    }

    private static void SetHeader(DataGridView grid, string columnName, string header)
    {
        if (grid.Columns[columnName] is { } column)
            column.HeaderText = header;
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

    private static Button MakeButton(string text, EventHandler click)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 34, Margin = new Padding(0, 0, 10, 0) };
        button.Click += click;
        return button;
    }

    private static string FormatAddress(IntPtr address) => $"0x{address.ToInt64():X16}";
    private static string GetState(uint state) => state switch
    {
        NativeMethods.MemCommit => "Передана",
        NativeMethods.MemReserve => "Зарезервирована",
        NativeMethods.MemFree => "Свободна",
        _ => $"0x{state:X}"
    };
    private static string GetMemoryType(uint type) => type switch
    {
        NativeMethods.MemImage => "Образ",
        NativeMethods.MemMapped => "Отображение",
        NativeMethods.MemPrivate => "Частная",
        0 => "—",
        _ => $"0x{type:X}"
    };
    private static string GetProtection(uint protection)
    {
        if (protection == 0) return "—";
        var baseProtection = protection & 0xFF;
        var text = baseProtection switch
        {
            0x01 => "NOACCESS",
            0x02 => "READONLY",
            0x04 => "READWRITE",
            0x08 => "WRITECOPY",
            0x10 => "EXECUTE",
            0x20 => "EXECUTE_READ",
            0x40 => "EXECUTE_READWRITE",
            0x80 => "EXECUTE_WRITECOPY",
            _ => $"0x{baseProtection:X}"
        };
        if ((protection & 0x100) != 0) text += " | GUARD";
        if ((protection & 0x200) != 0) text += " | NOCACHE";
        return text;
    }

    private void ShowLastError(string message)
    {
        var error = new Win32Exception(Marshal.GetLastWin32Error());
        MessageBox.Show(this, $"{message}\r\n{error.Message}", "Ошибка Win32 API",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
