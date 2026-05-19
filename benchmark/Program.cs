using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        Console.WriteLine("Starting Thread Pool Exhaustion Benchmark...");

        long syncTime = await BenchmarkMethod(false);
        Console.WriteLine($"Baseline (process.WaitForExit): {syncTime} ms");

        long asyncTime = await BenchmarkMethod(true);
        Console.WriteLine($"Optimized (process.WaitForExitAsync): {asyncTime} ms");
    }

    static async Task<long> BenchmarkMethod(bool useAsyncWait)
    {
        // Limit thread pool to simulate a constrained environment or thread pool starvation
        ThreadPool.SetMinThreads(2, 2);
        ThreadPool.SetMaxThreads(10, 10);

        var sw = Stopwatch.StartNew();

        var tasks = new Task[30];
        for (int i = 0; i < 30; i++)
        {
            tasks[i] = Task.Run(() => RunProcess(useAsyncWait));
        }
        await Task.WhenAll(tasks);

        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    static async Task RunProcess(bool useAsyncWait)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "sh",
            Arguments = "-c \"sleep 0.2; echo 'Test'; echo 'Error' >&2\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        var process = Process.Start(psi);

        if (useAsyncWait)
        {
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync();

            string output = await outputTask;
            string error = await errorTask;
        }
        else
        {
            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();

            process.WaitForExit();
        }
    }
}
