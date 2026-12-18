namespace UniversityManagement.ConsoleApp;

public static class SynchronizationDemo
{
    public static async Task RunAsync()
    {
        var gate = new object();
        int counter = 0;
        Parallel.For(0, 1000, _ =>
        {
            lock (gate) { counter++; }
        });
        Console.WriteLine($"[lock] Лічильник: {counter}/1000");

        using var semaphore = new Semaphore(2, 2);
        int active = 0, maxActive = 0, completed = 0;
        Parallel.For(0, 8, _ =>
        {
            semaphore.WaitOne();
            try
            {
                lock (gate)
                {
                    active++;
                    maxActive = Math.Max(maxActive, active);
                }
                Thread.Sleep(15); // Імітація роботи зі спільним ресурсом.
                lock (gate) { active--; completed++; }
            }
            finally { semaphore.Release(); }
        });
        Console.WriteLine($"[Semaphore] Максимум одночасно: {maxActive}; ліміт: 2; завершено: {completed}/8");

        using var signal = new AutoResetEvent(false);
        var receiver = Task.Run(() => signal.WaitOne(TimeSpan.FromSeconds(5)));
        signal.Set();
        Console.WriteLine($"[AutoResetEvent] Сигнал отримано: {(await receiver ? "так" : "ні")}");
        Console.WriteLine("[SemaphoreSlim] Захищає асинхронний запис JSON від паралельних SaveAsync.");
        Console.WriteLine("[Interlocked] Атомарно оновлює лічильники створених об'єктів.");
    }
}
