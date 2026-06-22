using System.Collections.Concurrent;
using System.Diagnostics;

namespace SystemProgrammingLab5;

// Результат одной симуляции содержит не только баланс, но и число операций,
// нарушения инварианта, максимальный параллелизм и журнал системных потоков.
internal enum SynchronizationMode
{
    None,
    CriticalSection,
    Mutex,
    Semaphore
}

internal sealed record SimulationConfiguration(
    int InitialBalance,
    int ClientCount,
    int WithdrawalAmount);

internal sealed record SimulationResult(
    string Mode,
    int InitialBalance,
    int TotalWithdrawn,
    int FinalBalance,
    int Operations,
    int InvariantViolations,
    int MaximumConcurrentClients,
    long ElapsedMilliseconds,
    IReadOnlyList<string> Log);

internal static class BankSimulation
{
    internal static async Task<SimulationResult> RunAsync(
        SimulationConfiguration configuration,
        SynchronizationMode mode,
        CancellationToken cancellationToken)
    {
        // Все клиентские потоки получают ссылку на один и тот же счёт — это общий ресурс.
        // Стартовый барьер выпускает их одновременно, чтобы гонка воспроизводилась наглядно.
        var account = new BankAccount(configuration.InitialBalance);
        using var start = new ManualResetEventSlim(false);
        using var transactionGate = CreateTransactionGate(mode);
        using var cabinGate = mode == SynchronizationMode.Semaphore ? new SemaphoreGate(3) : null;
        using var semaphoreTransaction = mode == SynchronizationMode.Semaphore ? new CriticalSectionGate() : null;
        var log = new ConcurrentQueue<string>();
        var operations = 0;
        var totalWithdrawn = 0;
        var inside = 0;
        var maximumInside = 0;
        var stopwatch = Stopwatch.StartNew();

        // LongRunning создаёт отдельные системные потоки, а не выполняет клиентов по очереди
        // на одном потоке пула. ID каждого потока я получаю через GetCurrentThreadId.
        var clients = Enumerable.Range(1, configuration.ClientCount).Select(clientId => Task.Factory.StartNew(() =>
        {
            start.Wait(cancellationToken);
            while (!cancellationToken.IsCancellationRequested)
            {
                cabinGate?.Enter();
                if (cabinGate is not null)
                {
                    var currentInside = Interlocked.Increment(ref inside);
                    UpdateMaximum(ref maximumInside, currentInside);
                }

                try
                {
                    // Семафор ограничивает вход тремя клиентами, а короткая критическая секция
                    // внутри кабинки сохраняет атомарность проверки и изменения баланса.
                    var actualGate = semaphoreTransaction ?? transactionGate;
                    var success = account.TryWithdraw(
                        configuration.WithdrawalAmount,
                        actualGate,
                        mode == SynchronizationMode.None);
                    if (!success) break;

                    Interlocked.Increment(ref operations);
                    var withdrawn = Interlocked.Add(ref totalWithdrawn, configuration.WithdrawalAmount);
                    if (log.Count < 500)
                        log.Enqueue($"Клиент {clientId,2} | поток {NativeMethods.GetCurrentThreadId(),5} | " +
                            $"снял {configuration.WithdrawalAmount,4} | баланс {account.Balance,5} | всего снято {withdrawn,5}");
                }
                finally
                {
                    if (cabinGate is not null)
                    {
                        Interlocked.Decrement(ref inside);
                        cabinGate.Exit();
                    }
                }
                Thread.Yield();
            }
        }, cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();

        start.Set();
        await Task.WhenAll(clients);
        stopwatch.Stop();
        var violations = 0;
        if (account.Balance < 0) violations++;
        if (totalWithdrawn + account.Balance != configuration.InitialBalance) violations++;
        if (totalWithdrawn > configuration.InitialBalance) violations++;

        return new SimulationResult(
            GetModeName(mode), configuration.InitialBalance, totalWithdrawn, account.Balance,
            operations, violations,
            mode == SynchronizationMode.Semaphore ? maximumInside : configuration.ClientCount,
            stopwatch.ElapsedMilliseconds, log.ToArray());
    }

    private static ISynchronizationGate? CreateTransactionGate(SynchronizationMode mode) => mode switch
    {
        SynchronizationMode.CriticalSection => new CriticalSectionGate(),
        SynchronizationMode.Mutex => new MutexGate(),
        _ => null
    };

    private static string GetModeName(SynchronizationMode mode) => mode switch
    {
        SynchronizationMode.None => "Без синхронизации",
        SynchronizationMode.CriticalSection => "CRITICAL_SECTION",
        SynchronizationMode.Mutex => "Mutex",
        SynchronizationMode.Semaphore => "Semaphore (3 места)",
        _ => mode.ToString()
    };

    private static void UpdateMaximum(ref int maximum, int value)
    {
        int current;
        do
        {
            current = maximum;
            if (value <= current) return;
        } while (Interlocked.CompareExchange(ref maximum, value, current) != current);
    }

    private sealed class BankAccount(int initialBalance)
    {
        private int balance = initialBalance;
        internal int Balance => Volatile.Read(ref balance);

        internal bool TryWithdraw(int amount, ISynchronizationGate? gate, bool createRace)
        {
            // Без синхронизации несколько потоков читают одинаковый старый баланс.
            // Искусственная короткая пауза делает потерянное обновление хорошо заметным.
            gate?.Enter();
            try
            {
                var snapshot = balance;
                if (snapshot < amount) return false;
                if (createRace) Thread.Sleep(2);
                balance = snapshot - amount;
                return true;
            }
            finally { gate?.Exit(); }
        }
    }
}
