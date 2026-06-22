namespace SystemProgrammingLab3;

// Эти неизменяемые записи являются строками таблиц интерфейса.
// В них я храню уже подготовленные для отображения значения Win32-структур.
internal sealed record ProcessRow(
    string Name,
    uint ProcessId,
    uint ParentProcessId,
    uint Threads,
    string WorkingSet,
    string PrivateMemory,
    ulong WorkingSetBytes);

internal sealed record MemoryRegionRow(
    string BaseAddress,
    string AllocationBase,
    string RegionSize,
    string State,
    string Protection,
    string Type);
