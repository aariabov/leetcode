using System.Collections.Concurrent;
using Xunit.Abstractions;

namespace Tests.Concurrency;

public class H2OTests
{
    private readonly ITestOutputHelper _output;

    public H2OTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task Test()
    {
        var queue = new ConcurrentQueue<string>();
        var sut = new H2O();
        var tasks = new List<Task>();
        for (int i = 0; i < 2; i++)
        {
            tasks.Add(
                Task.Run(
                    () =>
                        sut.Hydrogen(() =>
                        {
                            _output.WriteLine("H");
                            queue.Enqueue("H");
                        })
                )
            );
        }
        for (int i = 0; i < 1; i++)
        {
            tasks.Add(
                Task.Run(
                    () =>
                        sut.Oxygen(() =>
                        {
                            _output.WriteLine("O");
                            queue.Enqueue("O");
                        })
                )
            );
        }
        await Task.WhenAll(tasks);
        var expected = new[] { "OHH", "HOH", "HHO" };
        Assert.Contains(string.Concat(queue), expected);
    }

    [Fact]
    public async Task Test1()
    {
        var queue = new ConcurrentQueue<string>();
        var sut = new H2O();
        var tasks = new List<Task>();
        for (int i = 0; i < 4; i++)
        {
            tasks.Add(
                Task.Run(
                    () =>
                        sut.Hydrogen(() =>
                        {
                            _output.WriteLine("H");
                            queue.Enqueue("H");
                        })
                )
            );
        }
        for (int i = 0; i < 2; i++)
        {
            tasks.Add(
                Task.Run(
                    () =>
                        sut.Oxygen(() =>
                        {
                            _output.WriteLine("O");
                            queue.Enqueue("O");
                        })
                )
            );
        }
        await Task.WhenAll(tasks);
        var expected = new[]
        {
            "HHOHHO",
            "HOHHHO",
            "OHHHHO",
            "HHOHOH",
            "HOHHOH",
            "OHHHOH",
            "HHOOHH",
            "HOHOHH",
            "OHHOHH",
        };
        Assert.Contains(string.Concat(queue), expected);
    }

    public class H2O
    {
        private SemaphoreSlim hSemaphore = new SemaphoreSlim(2);
        private SemaphoreSlim oSemaphore = new SemaphoreSlim(1);
        private SemaphoreSlim mutex = new SemaphoreSlim(1); // для защиты hydrogenCount от состояния гонки, выстраивает потоки Hydrogen в очередь

        private int hydrogenCount = 0;

        public void Hydrogen(Action releaseHydrogen)
        {
            hSemaphore.Wait();
            mutex.Wait();

            hydrogenCount++;

            releaseHydrogen();

            if (hydrogenCount == 2)
            {
                oSemaphore.Release();
            }

            mutex.Release();
        }

        public void Oxygen(Action releaseOxygen)
        {
            oSemaphore.Wait();

            releaseOxygen();

            hydrogenCount = 0;
            hSemaphore.Release(2);
        }
    }

    // мое костыльное решение
    public class H2OSpinLocker
    {
        private volatile char[] _arr = new char[3];
        private volatile int _idx = 0;
        private object _locker = new object();

        public void Hydrogen(Action releaseHydrogen)
        {
            // можно выполнять если есть 0 или 1 H
            var spinner = new System.Threading.SpinWait();
            while (true)
            {
                lock (_locker)
                {
                    if (_arr.Count(i => i == 'H') < 2)
                    {
                        _arr[_idx] = 'H';
                        _idx++;
                        releaseHydrogen();
                        if (_idx > 2)
                        {
                            _arr = new char[3];
                            _idx = 0;
                        }
                        return;
                    }
                }

                spinner.SpinOnce();
            }
        }

        public void Oxygen(Action releaseOxygen)
        {
            // можно выполнять если нет O
            var spinner = new System.Threading.SpinWait();
            while (true)
            {
                lock (_locker)
                {
                    if (!_arr.Contains('O'))
                    {
                        _arr[_idx] = 'O';
                        _idx++;
                        releaseOxygen();
                        if (_idx > 2)
                        {
                            _arr = new char[3];
                            _idx = 0;
                        }
                        return;
                    }
                }

                spinner.SpinOnce();
            }
        }
    }
}
