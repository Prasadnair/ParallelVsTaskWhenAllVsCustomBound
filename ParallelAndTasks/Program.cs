using System.Diagnostics;

Console.WriteLine("Parallel.ForEachAsync vs Task.WhenAll vs Custom Bounded Benchmark");
Console.WriteLine($"Runtime: {Environment.Version}");
Console.WriteLine();

int[] testSizes = { 10_000, 100_000 };

foreach (var size in testSizes)
{
    Console.WriteLine($"=== Testing with {size:N0} items ===");
    var data = Enumerable.Range(1, size).ToList();

    // Benchmark Parallel.ForEachAsync
    var parallelTime = await MeasureTimeAsync(async () =>
    {
        await Parallel.ForEachAsync(data, new ParallelOptions
        {
            MaxDegreeOfParallelism = Environment.ProcessorCount
        }, async (item, token) =>
        {
            await SimulateWorkAsync(item);
        });
    });

    // Benchmark Task.WhenAll
    var whenAllTime = await MeasureTimeAsync(async () =>
    {
        var tasks = data.Select(SimulateWorkAsync);
        await Task.WhenAll(tasks);
    });


    var boundedTime = await MeasureTimeAsync(async () =>
    {
        await ForEachAsync(data, maxDegreeOfParallelism: 50, SimulateWorkAsync);
    });

    Console.WriteLine($"Parallel.ForEachAsync: {parallelTime.TotalSeconds:F2}s");
    Console.WriteLine($"Task.WhenAll         : {whenAllTime.TotalSeconds:F2}s");
    Console.WriteLine($"Custom Bounded       : {boundedTime.TotalSeconds:F2}s");
    Console.WriteLine(new string('-', 50));
    Console.WriteLine("Benchmark completed.");
}
Console.ReadLine();

static async Task<TimeSpan> MeasureTimeAsync(Func<Task> action)
{
    var sw = Stopwatch.StartNew();
    await action();
    sw.Stop();
    return sw.Elapsed;
}

static async Task SimulateWorkAsync(int item)
{    // Simulate async I/O (50ms latency)
    await Task.Delay(50);
}


static async Task ForEachAsync<T>(
        IEnumerable<T> source,
        int maxDegreeOfParallelism,
        Func<T, Task> action)
{
    using var semaphore = new SemaphoreSlim(maxDegreeOfParallelism);

    var tasks = source.Select(async item =>
    {
        await semaphore.WaitAsync();
        try
        {
            await action(item);
        }
        finally
        {
            semaphore.Release();
        }
    });

    await Task.WhenAll(tasks);
}
