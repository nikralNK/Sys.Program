namespace SystemProgrammingLab4;

// Записи ниже соответствуют одной строке таблицы процессов, потоков или модулей.
// Я не храню в интерфейсе открытые дескрипторы, а сразу преобразую их в отображаемые значения.
internal sealed record ProcessRow(
    string Name,
    uint ProcessId,
    uint ParentProcessId,
    uint Threads,
    int BasePriority,
    string WorkingSet,
    string FullPath);

internal sealed record ThreadRow(
    uint ThreadId,
    uint OwnerProcessId,
    int BasePriority,
    int PriorityDelta);

internal sealed record ModuleRow(
    string Name,
    string Handle,
    string BaseAddress,
    string Size,
    string FullPath);
