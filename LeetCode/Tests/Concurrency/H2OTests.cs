using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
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
        private SemaphoreSlim _hSemaphore = new SemaphoreSlim(0, 2);
        private SemaphoreSlim _oSemaphore = new SemaphoreSlim(1, 1);
        private SemaphoreSlim _lockSemaphore = new SemaphoreSlim(1, 1);
        private int _hCount;

        public void Hydrogen(Action releaseHydrogen)
        {
            _hSemaphore.Wait();
            _lockSemaphore.Wait(); // аналог lock
            releaseHydrogen();
            _hCount++;
            if (_hCount == 2)
            {
                _hCount = 0;
                _oSemaphore.Release();
            }
            _lockSemaphore.Release();
        }

        public void Oxygen(Action releaseOxygen)
        {
            _oSemaphore.Wait();
            releaseOxygen();
            _hSemaphore.Release(2);
        }
    }

    // не проходит на leetcode
    public class H2OBarrier
    {
        private SemaphoreSlim _hSemaphore = new SemaphoreSlim(0, 2);
        private SemaphoreSlim _oSemaphore = new SemaphoreSlim(1, 1);
        private Barrier _barrier;

        public H2OBarrier()
        {
            _barrier = new Barrier(3, (_) => _oSemaphore.Release());
        }

        public void Hydrogen(Action releaseHydrogen)
        {
            _hSemaphore.Wait();
            releaseHydrogen();
            _barrier.SignalAndWait();
        }

        public void Oxygen(Action releaseOxygen)
        {
            _oSemaphore.Wait();
            releaseOxygen();
            _hSemaphore.Release(2);
            _barrier.SignalAndWait();
        }
    }

    public class H2OSemaphoreSlimLock
    {
        private SemaphoreSlim _hSemaphore = new SemaphoreSlim(0, 2);
        private SemaphoreSlim _oSemaphore = new SemaphoreSlim(1, 1);
        private int _hCount;
        private object _lock = new object();

        public void Hydrogen(Action releaseHydrogen)
        {
            lock (_lock)
            {
                _hSemaphore.Wait();
                releaseHydrogen();
                _hCount++;
                if (_hCount == 2)
                {
                    _hCount = 0;
                    _oSemaphore.Release();
                }
            }
        }

        public void Oxygen(Action releaseOxygen)
        {
            _oSemaphore.Wait();
            releaseOxygen();
            _hSemaphore.Release(2);
        }
    }

    public class H2OAutoResetEvent
    {
        private AutoResetEvent _hEvent = new AutoResetEvent(false);
        private AutoResetEvent _oEvent = new AutoResetEvent(true); // начинаем с кислорода, водород пока ждет
        private int _hCount;

        public void Hydrogen(Action releaseHydrogen)
        {
            _hEvent.WaitOne();
            releaseHydrogen();
            _hCount++;
            if (_hCount == 1)
            {
                _hEvent.Set();
            }
            else
            {
                _hCount = 0;
                _oEvent.Set();
            }
        }

        public void Oxygen(Action releaseOxygen)
        {
            _oEvent.WaitOne();
            releaseOxygen();
            _hEvent.Set();
        }
    }

    public class H2OMonitor
    {
        private int _hCount;
        private int _oCount;
        private readonly object _lock = new();

        public void Hydrogen(Action releaseHydrogen)
        {
            lock (_lock)
            {
                while (_hCount == 2)
                {
                    Monitor.Wait(_lock);
                }
                releaseHydrogen();
                _hCount++;
                if (_oCount == 1 && _hCount == 2)
                {
                    _oCount = 0;
                    _hCount = 0;
                    Monitor.PulseAll(_lock);
                }
            }
        }

        public void Oxygen(Action releaseOxygen)
        {
            lock (_lock)
            {
                while (_oCount == 1)
                {
                    Monitor.Wait(_lock);
                }
                releaseOxygen();
                _oCount++;
                if (_oCount == 1 && _hCount == 2)
                {
                    _oCount = 0;
                    _hCount = 0;
                    Monitor.PulseAll(_lock);
                }
            }
        }
    }
}
