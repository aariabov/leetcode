using System.Collections.Concurrent;
using Xunit.Abstractions;

namespace Tests.Concurrency;

/// <summary>
/// [Fizz Bizz Number](https://leetcode.com/problems/fizz-buzz-multithreaded/description)
/// </summary>
public class FizzBuzzTests
{
    private readonly ITestOutputHelper _output;

    public FizzBuzzTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task Test()
    {
        var result = await RunFizzBuzzAsync(15);

        var expected = new List<string>
        {
            "1",
            "2",
            "fizz",
            "4",
            "buzz",
            "fizz",
            "7",
            "8",
            "fizz",
            "buzz",
            "11",
            "fizz",
            "13",
            "14",
            "fizzbuzz",
        };

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task Test1()
    {
        var result = await RunFizzBuzzAsync(5);

        var expected = new List<string> { "1", "2", "fizz", "4", "buzz" };

        Assert.Equal(expected, result);
    }

    // Вспомогательный метод для запуска 4 потоков и сбора результата
    private async Task<List<string>> RunFizzBuzzAsync(int n)
    {
        var fizzBuzz = new FizzBuzz(n);
        var output = new ConcurrentQueue<string>();

        var tasks = new[]
        {
            Task.Run(
                () =>
                    fizzBuzz.Fizz(() =>
                    {
                        output.Enqueue("fizz");
                        _output.WriteLine("fizz");
                    })
            ),
            Task.Run(
                () =>
                    fizzBuzz.Buzz(() =>
                    {
                        output.Enqueue("buzz");
                        _output.WriteLine("buzz");
                    })
            ),
            Task.Run(
                () =>
                    fizzBuzz.Fizzbuzz(() =>
                    {
                        output.Enqueue("fizzbuzz");
                        _output.WriteLine("fizzbuzz");
                    })
            ),
            Task.Run(
                () =>
                    fizzBuzz.Number(num =>
                    {
                        output.Enqueue(num.ToString());
                        _output.WriteLine(num.ToString());
                    })
            ),
        };

        // Защита от deadlock: если решение зависнет, тест упадет через 5 секунд
        await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(5));

        return new List<string>(output);
    }

    public class FizzBuzz
    {
        private int n;
        private Barrier _barrier = new Barrier(4);

        public FizzBuzz(int n)
        {
            this.n = n;
        }

        public void Fizzbuzz(Action printFizzBuzz)
        {
            for (int step = 1; step <= n; step++)
            {
                if (step % 3 == 0 && step % 5 == 0)
                    printFizzBuzz();
                _barrier.SignalAndWait();
            }
        }

        public void Fizz(Action printFizz)
        {
            for (int step = 1; step <= n; step++)
            {
                if (step % 3 == 0 && step % 5 != 0)
                    printFizz();
                _barrier.SignalAndWait();
            }
        }

        public void Buzz(Action printBuzz)
        {
            for (int step = 1; step <= n; step++)
            {
                if (step % 5 == 0 && step % 3 != 0)
                    printBuzz();
                _barrier.SignalAndWait();
            }
        }

        public void Number(Action<int> printNumber)
        {
            for (int step = 1; step <= n; step++)
            {
                if (step % 3 != 0 && step % 5 != 0)
                    printNumber(step);
                _barrier.SignalAndWait();
            }
        }
    }

    public class FizzBuzzAutoResetEvent
    {
        private int n;
        private int i = 1;
        private AutoResetEvent _event = new AutoResetEvent(true);

        public FizzBuzzAutoResetEvent(int n)
        {
            this.n = n;
        }

        public void Fizzbuzz(Action printFizzBuzz)
        {
            while (i <= n)
            {
                _event.WaitOne();
                if (i <= n && i % 3 == 0 && i % 5 == 0)
                {
                    printFizzBuzz();
                    i++;
                }
                _event.Set();
            }
        }

        public void Fizz(Action printFizz)
        {
            while (i <= n)
            {
                _event.WaitOne();
                if (i <= n && i % 3 == 0 && i % 5 != 0)
                {
                    printFizz();
                    i++;
                }
                _event.Set();
            }
        }

        public void Buzz(Action printBuzz)
        {
            while (i <= n)
            {
                _event.WaitOne();
                if (i <= n && i % 5 == 0 && i % 3 != 0)
                {
                    printBuzz();
                    i++;
                }
                _event.Set();
            }
        }

        public void Number(Action<int> printNumber)
        {
            while (i <= n)
            {
                _event.WaitOne();
                if (i <= n && i % 3 != 0 && i % 5 != 0)
                {
                    printNumber(i);
                    i++;
                }
                _event.Set();
            }
        }
    }

    public class FizzBuzzMonitor
    {
        private int n;
        private int i = 1;
        private object _lock = new object();

        public FizzBuzzMonitor(int n)
        {
            this.n = n;
        }

        public void Fizz(Action printFizz)
        {
            lock (_lock)
            {
                while (i <= n)
                {
                    if (i % 3 == 0 && i % 5 != 0)
                    {
                        printFizz();
                        i++;
                        Monitor.PulseAll(_lock);
                    }
                    else
                    {
                        Monitor.Wait(_lock);
                    }
                }
            }
        }

        public void Buzz(Action printBuzz)
        {
            lock (_lock)
            {
                while (i <= n)
                {
                    if (i % 5 == 0 && i % 3 != 0)
                    {
                        printBuzz();
                        i++;
                        Monitor.PulseAll(_lock);
                    }
                    else
                    {
                        Monitor.Wait(_lock);
                    }
                }
            }
        }

        public void Fizzbuzz(Action printFizzBuzz)
        {
            lock (_lock)
            {
                while (i <= n)
                {
                    if (i % 3 == 0 && i % 5 == 0)
                    {
                        printFizzBuzz();
                        i++;
                        Monitor.PulseAll(_lock);
                    }
                    else
                    {
                        Monitor.Wait(_lock);
                    }
                }
            }
        }

        public void Number(Action<int> printNumber)
        {
            lock (_lock)
            {
                while (i <= n)
                {
                    if (i % 3 != 0 && i % 5 != 0)
                    {
                        printNumber(i);
                        i++;
                        Monitor.PulseAll(_lock);
                    }
                    else
                    {
                        Monitor.Wait(_lock);
                    }
                }
            }
        }
    }

    public class FizzBuzzLock
    {
        private int n;
        private int i = 1;
        private object _lock = new object();

        public FizzBuzzLock(int n)
        {
            this.n = n;
        }

        public void Fizz(Action printFizz)
        {
            while (i <= n)
            {
                lock (_lock)
                {
                    if (i <= n && i % 3 == 0 && i % 5 != 0)
                    {
                        printFizz();
                        i++;
                    }
                }
            }
        }

        public void Buzz(Action printBuzz)
        {
            while (i <= n)
            {
                lock (_lock)
                {
                    if (i <= n && i % 5 == 0 && i % 3 != 0)
                    {
                        printBuzz();
                        i++;
                    }
                }
            }
        }

        public void Fizzbuzz(Action printFizzBuzz)
        {
            while (i <= n)
            {
                lock (_lock)
                {
                    if (i <= n && i % 3 == 0 && i % 5 == 0)
                    {
                        printFizzBuzz();
                        i++;
                    }
                }
            }
        }

        public void Number(Action<int> printNumber)
        {
            while (i <= n)
            {
                lock (_lock)
                {
                    if (i <= n && i % 3 != 0 && i % 5 != 0)
                    {
                        printNumber(i);
                        i++;
                    }
                }
            }
        }
    }

    public class FizzBuzzSpinWait
    {
        private int n;
        private volatile int i = 1;

        public FizzBuzzSpinWait(int n)
        {
            this.n = n;
        }

        public void Fizzbuzz(Action printFizzBuzz)
        {
            var spinner = new SpinWait();
            while (i <= n)
            {
                if (i % 3 == 0 && i % 5 == 0)
                {
                    printFizzBuzz();
                    Interlocked.Increment(ref i);
                }
                else
                {
                    spinner.SpinOnce();
                }
            }
        }

        public void Fizz(Action printFizz)
        {
            var spinner = new SpinWait();
            while (i <= n)
            {
                if (i % 3 == 0 && i % 5 != 0)
                {
                    printFizz();
                    Interlocked.Increment(ref i);
                }
                else
                {
                    spinner.SpinOnce();
                }
            }
        }

        public void Buzz(Action printBuzz)
        {
            var spinner = new SpinWait();
            while (i <= n)
            {
                if (i % 5 == 0 && i % 3 != 0)
                {
                    printBuzz();
                    Interlocked.Increment(ref i);
                }
                else
                {
                    spinner.SpinOnce();
                }
            }
        }

        public void Number(Action<int> printNumber)
        {
            var spinner = new SpinWait();
            while (i <= n)
            {
                if (i % 3 != 0 && i % 5 != 0)
                {
                    printNumber(i);
                    Interlocked.Increment(ref i);
                }
                else
                {
                    spinner.SpinOnce();
                }
            }
        }
    }
}
