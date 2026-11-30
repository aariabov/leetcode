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
        private int n;
        private volatile int state = 0;

        public ZeroEvenOdd(int n)
        {
            this.n = n;
        }

        public void Zero(Action<int> printNumber)
        {
            var spinner = new System.Threading.SpinWait();
            for (int i = 1; i <= n; i++)
            {
                while (state != 0)
                {
                    spinner.SpinOnce();
                }
                printNumber(0);
                state = (i % 2 == 1) ? 1 : 2;
            }
        }

        public void Even(Action<int> printNumber)
        {
            var spinner = new System.Threading.SpinWait();
            for (int i = 2; i <= n; i += 2)
            {
                while (state != 2)
                {
                    spinner.SpinOnce();
                }
                printNumber(i);
                state = 0;
            }
        }

        public void Odd(Action<int> printNumber)
        {
            var spinner = new System.Threading.SpinWait();
            for (int i = 1; i <= n; i += 2)
            {
                while (state != 1)
                {
                    spinner.SpinOnce();
                }
                printNumber(i);
                state = 0;
            }
        }
    }

    public class ZeroEvenOddAutoResetEvent
    {
        private System.Threading.AutoResetEvent _zeroEvent = new(true); // сразу открыт для 1 потока
        private System.Threading.AutoResetEvent _evenEvent = new(false);
        private System.Threading.AutoResetEvent _oddEvent = new(false);
        private int n;
        private int counter = 0;

        public ZeroEvenOddAutoResetEvent(int n)
        {
            this.n = n;
            _zeroEvent.Set();
        }

        public void Zero(Action<int> printNumber)
        {
            for (int i = 0; i < n; i++)
            {
                _zeroEvent.WaitOne();
                printNumber(0);
                counter++;
                if (counter % 2 == 1)
                {
                    _oddEvent.Set();
                }
                else
                {
                    _evenEvent.Set();
                }
            }
        }

        public void Even(Action<int> printNumber)
        {
            for (int i = 2; i <= n; i++)
            {
                if (i % 2 == 0)
                {
                    _evenEvent.WaitOne();
                    printNumber(i);
                    _zeroEvent.Set();
                }
            }
        }

        public void Odd(Action<int> printNumber)
        {
            for (int i = 1; i <= n; i++)
            {
                if (i % 2 == 1)
                {
                    _oddEvent.WaitOne();
                    printNumber(i);
                    _zeroEvent.Set();
                }
            }
        }
    }

    public class ZeroEvenOddSemaphoreSlim
    {
        private System.Threading.SemaphoreSlim _zeroSemaphore = new(1, 1); // турникет, изначально 1 - открыт
        private System.Threading.SemaphoreSlim _evenSemaphore = new(0, 1); // турникет, изначально 0 - закрыт
        private System.Threading.SemaphoreSlim _oddSemaphore = new(0, 1); // турникет, изначально 0 - закрыт
        private int n;
        private int counter = 0;

        public ZeroEvenOddSemaphoreSlim(int n)
        {
            this.n = n;
        }

        public void Zero(Action<int> printNumber)
        {
            for (int i = 0; i < n; i++)
            {
                _zeroSemaphore.Wait();
                printNumber(0);
                counter++;
                if (counter % 2 == 1)
                {
                    _oddSemaphore.Release();
                }
                else
                {
                    _evenSemaphore.Release();
                }
            }
        }

        public void Even(Action<int> printNumber)
        {
            for (int i = 2; i <= n; i++)
            {
                if (i % 2 == 0)
                {
                    _evenSemaphore.Wait();
                    printNumber(i);
                    _zeroSemaphore.Release();
                }
            }
        }

        public void Odd(Action<int> printNumber)
        {
            for (int i = 1; i <= n; i++)
            {
                if (i % 2 == 1)
                {
                    _oddSemaphore.Wait();
                    printNumber(i);
                    _zeroSemaphore.Release();
                }
            }
        }
    }
}
