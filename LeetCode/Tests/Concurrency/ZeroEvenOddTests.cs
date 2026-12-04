using System.Collections.Concurrent;
using Xunit.Abstractions;

namespace Tests.Concurrency;

/// <summary>
/// [Ноль нечетное четное](https://leetcode.com/problems/print-zero-even-odd/description)
/// </summary>
public class ZeroEvenOddTests
{
    private readonly ITestOutputHelper _output;

    public ZeroEvenOddTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task Test()
    {
        const int n = 2;
        var result = await RunTasks(n);
        Assert.Equal("0102", result);
    }

    [Fact]
    public async Task Test1()
    {
        const int n = 5;
        var result = await RunTasks(n);
        Assert.Equal("0102030405", result);
    }

    private async Task<string> RunTasks(int n)
    {
        var result = new ConcurrentQueue<string>();
        var sut = new ZeroEvenOdd(n);
        var zeroTask = Task.Run(() =>
        {
            sut.Zero(
                (num) =>
                {
                    _output.WriteLine(num.ToString());
                    result.Enqueue(num.ToString());
                }
            );
        });
        var evenTask = Task.Run(() =>
        {
            sut.Even(
                (num) =>
                {
                    _output.WriteLine(num.ToString());
                    result.Enqueue(num.ToString());
                }
            );
        });
        var oddTask = Task.Run(() =>
        {
            sut.Odd(
                (num) =>
                {
                    _output.WriteLine(num.ToString());
                    result.Enqueue(num.ToString());
                }
            );
        });

        await Task.WhenAll(zeroTask, evenTask, oddTask);
        return string.Concat(result);
    }

    public class ZeroEvenOdd
    {
        private bool _isZero = true;
        private bool _isOdd = false;
        private bool _isEven = false;
        private object _lock = new object();
        private int n;

        public ZeroEvenOdd(int n)
        {
            this.n = n;
        }

        public void Zero(Action<int> printNumber)
        {
            for (int i = 0; i < n; i++)
            {
                lock (_lock)
                {
                    while (!_isZero)
                    {
                        Monitor.Wait(_lock);
                    }
                    printNumber(0);
                    _isZero = false;
                    if (i % 2 == 0)
                    {
                        _isOdd = true;
                    }
                    else
                    {
                        _isEven = true;
                    }
                    Monitor.PulseAll(_lock);
                }
            }
        }

        public void Odd(Action<int> printNumber)
        {
            for (int i = 1; i <= n; i += 2)
            {
                lock (_lock)
                {
                    while (!_isOdd)
                    {
                        Monitor.Wait(_lock);
                    }
                    printNumber(i);
                    _isOdd = false;
                    _isZero = true;
                    Monitor.PulseAll(_lock);
                }
            }
        }

        public void Even(Action<int> printNumber)
        {
            for (int i = 2; i <= n; i += 2)
            {
                lock (_lock)
                {
                    while (!_isEven)
                    {
                        Monitor.Wait(_lock);
                    }
                    printNumber(i);
                    _isEven = false;
                    _isZero = true;
                    Monitor.PulseAll(_lock);
                }
            }
        }
    }

    public class ZeroEvenOddSpinWait
    {
        private bool _isZero = true;
        private bool _isOdd = false;
        private bool _isEven = false;
        private int n;

        public ZeroEvenOddSpinWait(int n)
        {
            this.n = n;
        }

        public void Zero(Action<int> printNumber)
        {
            for (int i = 0; i < n; i++)
            {
                var spinner = new SpinWait();
                while (!_isZero)
                {
                    spinner.SpinOnce();
                }
                printNumber(0);
                _isZero = false;
                if (i % 2 == 0)
                {
                    _isOdd = true;
                }
                else
                {
                    _isEven = true;
                }
            }
        }

        public void Odd(Action<int> printNumber)
        {
            for (int i = 1; i <= n; i += 2)
            {
                var spinner = new SpinWait();
                while (!_isOdd)
                {
                    spinner.SpinOnce();
                }
                printNumber(i);
                _isOdd = false;
                _isZero = true;
            }
        }

        public void Even(Action<int> printNumber)
        {
            for (int i = 2; i <= n; i += 2)
            {
                var spinner = new SpinWait();
                while (!_isEven)
                {
                    spinner.SpinOnce();
                }
                printNumber(i);
                _isEven = false;
                _isZero = true;
            }
        }
    }

    public class ZeroEvenOddSemaphoreSlim
    {
        private SemaphoreSlim _zeroEvent = new SemaphoreSlim(1, 1);
        private SemaphoreSlim _oddEvent = new SemaphoreSlim(0, 1);
        private SemaphoreSlim _evenEvent = new SemaphoreSlim(0, 1);
        private int n;

        public ZeroEvenOddSemaphoreSlim(int n)
        {
            this.n = n;
        }

        public void Zero(Action<int> printNumber)
        {
            for (int i = 0; i < n; i++)
            {
                _zeroEvent.Wait();
                printNumber(0);
                if (i % 2 == 0)
                {
                    _oddEvent.Release();
                }
                else
                {
                    _evenEvent.Release();
                }
            }
        }

        public void Odd(Action<int> printNumber)
        {
            for (int i = 1; i <= n; i += 2)
            {
                _oddEvent.Wait();
                printNumber(i);
                _zeroEvent.Release();
            }
        }

        public void Even(Action<int> printNumber)
        {
            for (int i = 2; i <= n; i += 2)
            {
                _evenEvent.Wait();
                printNumber(i);
                _zeroEvent.Release();
            }
        }
    }

    public class ZeroEvenOddAutoResetEvent
    {
        private AutoResetEvent _zeroEvent = new AutoResetEvent(true);
        private AutoResetEvent _evenEvent = new AutoResetEvent(false);
        private AutoResetEvent _oddEvent = new AutoResetEvent(false);
        private int n;

        public ZeroEvenOddAutoResetEvent(int n)
        {
            this.n = n;
        }

        public void Zero(Action<int> printNumber)
        {
            for (int i = 0; i < n; i++)
            {
                _zeroEvent.WaitOne();
                printNumber(0);
                if (i % 2 == 0)
                {
                    _oddEvent.Set();
                }
                else
                {
                    _evenEvent.Set();
                }
            }
        }

        public void Odd(Action<int> printNumber)
        {
            for (int i = 1; i <= n; i += 2)
            {
                _oddEvent.WaitOne();
                printNumber(i);
                _zeroEvent.Set();
            }
        }

        public void Even(Action<int> printNumber)
        {
            for (int i = 2; i <= n; i += 2)
            {
                _evenEvent.WaitOne();
                printNumber(i);
                _zeroEvent.Set();
            }
        }
    }
}
