using System.Collections.Concurrent;

namespace Tests.Concurrency;

/// <summary>
/// [Напечатать foobar по очереди](https://leetcode.com/problems/print-foobar-alternately/description)
/// </summary>
public class FooBarTests
{
    [Fact]
    public async Task Test()
    {
        const int n = 1;
        var fooBar = new FooBar(n);

        var result = new ConcurrentQueue<string>();
        var taskFoo = Task.Run(() =>
        {
            fooBar.Foo(() => result.Enqueue("foo"));
        });
        var taskBar = Task.Run(() =>
        {
            fooBar.Bar(() => result.Enqueue("bar"));
        });

        await Task.WhenAll(taskFoo, taskBar);
        Assert.Equal("foobar", string.Concat(result));
    }

    [Fact]
    public async Task Test1()
    {
        const int n = 2;
        var fooBar = new FooBar(n);

        var result = new ConcurrentQueue<string>();
        var taskFoo = Task.Run(() =>
        {
            fooBar.Foo(() => result.Enqueue("foo"));
        });
        var taskBar = Task.Run(() =>
        {
            fooBar.Bar(() => result.Enqueue("bar"));
        });

        await Task.WhenAll(taskFoo, taskBar);
        Assert.Equal("foobarfoobar", string.Concat(result));
    }

    public class FooBar
    {
        private int n;
        private object _lock = new object();
        private volatile bool _isFooDone = false;

        public FooBar(int n)
        {
            this.n = n;
        }

        public void Foo(Action printFoo)
        {
            for (int i = 0; i < n; i++)
            {
                lock (_lock)
                {
                    while (_isFooDone)
                    {
                        Monitor.Wait(_lock);
                    }
                    printFoo();
                    _isFooDone = true;
                    Monitor.Pulse(_lock);
                }
            }
        }

        public void Bar(Action printBar)
        {
            for (int i = 0; i < n; i++)
            {
                lock (_lock)
                {
                    while (!_isFooDone)
                    {
                        Monitor.Wait(_lock);
                    }
                    printBar();
                    _isFooDone = false;
                    Monitor.Pulse(_lock);
                }
            }
        }
    }

    public class FooBarBarrier
    {
        private Barrier _barrier = new Barrier(2);
        private volatile bool _isFooDone = false;
        private int n;

        public FooBarBarrier(int n)
        {
            this.n = n;
        }

        public void Foo(Action printFoo)
        {
            for (int i = 0; i < n; i++)
            {
                printFoo();
                _isFooDone = true;
                _barrier.SignalAndWait(); // выполнили работу и выставляем барьер, чтобы подождать Bar
            }
        }

        public void Bar(Action printBar)
        {
            for (int i = 0; i < n; i++)
            {
                var spinner = new SpinWait();
                while (!_isFooDone)
                {
                    spinner.SpinOnce();
                }
                printBar();
                _isFooDone = false;

                // Сообщаем барьеру, что оба потока завершили фазу;
                // барьер атомарно разблокирует оба потока для следующей итерации
                _barrier.SignalAndWait();
            }
        }
    }

    public class FooBarSemaphore
    {
        private Semaphore _fooSemaphore = new(1, 1);
        private Semaphore _barSemaphore = new(0, 1);
        private int n;

        public FooBarSemaphore(int n)
        {
            this.n = n;
        }

        public void Foo(Action printFoo)
        {
            for (int i = 0; i < n; i++)
            {
                _fooSemaphore.WaitOne();
                printFoo();
                _barSemaphore.Release();
            }
        }

        public void Bar(Action printBar)
        {
            for (int i = 0; i < n; i++)
            {
                _barSemaphore.WaitOne();
                printBar();
                _fooSemaphore.Release();
            }
        }
    }

    public class FooBarSemaphoreSlim
    {
        private SemaphoreSlim _fooSemaphore = new SemaphoreSlim(1, 1);
        private SemaphoreSlim _barSemaphore = new SemaphoreSlim(0, 1);
        private int n;

        public FooBarSemaphoreSlim(int n)
        {
            this.n = n;
        }

        public void Foo(Action printFoo)
        {
            for (int i = 0; i < n; i++)
            {
                _fooSemaphore.Wait();
                printFoo();
                _barSemaphore.Release();
            }
        }

        public void Bar(Action printBar)
        {
            for (int i = 0; i < n; i++)
            {
                _barSemaphore.Wait();
                printBar();
                _fooSemaphore.Release();
            }
        }
    }

    public class FooBarManualResetEventSlim
    {
        private ManualResetEventSlim _fooEvent = new(true);
        private ManualResetEventSlim _barEvent = new(false);
        private int n;

        public FooBarManualResetEventSlim(int n)
        {
            this.n = n;
        }

        public void Foo(Action printFoo)
        {
            for (int i = 0; i < n; i++)
            {
                _fooEvent.Wait();
                printFoo();
                _fooEvent.Reset();
                _barEvent.Set();
            }
        }

        public void Bar(Action printBar)
        {
            for (int i = 0; i < n; i++)
            {
                _barEvent.Wait();
                printBar();
                _barEvent.Reset();
                _fooEvent.Set();
            }
        }
    }

    public class FooBarSpinWait
    {
        private int n;
        private volatile bool _isFoo = true;

        public FooBarSpinWait(int n)
        {
            this.n = n;
        }

        public void Foo(Action printFoo)
        {
            for (int i = 0; i < n; i++)
            {
                var spinner = new SpinWait();
                while (!_isFoo)
                {
                    spinner.SpinOnce();
                }
                printFoo();
                _isFoo = false;
            }
        }

        public void Bar(Action printBar)
        {
            for (int i = 0; i < n; i++)
            {
                var spinner = new SpinWait();
                while (_isFoo)
                {
                    spinner.SpinOnce();
                }
                printBar();
                _isFoo = true;
            }
        }
    }

    public class FooBarManualResetEvent
    {
        private ManualResetEvent _fooEvent = new ManualResetEvent(true);
        private ManualResetEvent _barEvent = new ManualResetEvent(false);
        private int n;

        public FooBarManualResetEvent(int n)
        {
            this.n = n;
        }

        public void Foo(Action printFoo)
        {
            for (int i = 0; i < n; i++)
            {
                _fooEvent.WaitOne();
                printFoo();
                _fooEvent.Reset();
                _barEvent.Set();
            }
        }

        public void Bar(Action printBar)
        {
            for (int i = 0; i < n; i++)
            {
                _barEvent.WaitOne();
                printBar();
                _barEvent.Reset();
                _fooEvent.Set();
            }
        }
    }

    public class FooBarAutoResetEvent
    {
        private int n;
        private AutoResetEvent _fooEvent = new AutoResetEvent(true);
        private AutoResetEvent _barEvent = new AutoResetEvent(false);

        public FooBarAutoResetEvent(int n)
        {
            this.n = n;
        }

        public void Foo(Action printFoo)
        {
            for (int i = 0; i < n; i++)
            {
                _fooEvent.WaitOne();
                printFoo();
                _barEvent.Set();
            }
        }

        public void Bar(Action printBar)
        {
            for (int i = 0; i < n; i++)
            {
                _barEvent.WaitOne();
                printBar();
                _fooEvent.Set();
            }
        }
    }
}
