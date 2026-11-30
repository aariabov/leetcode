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
        private volatile bool _fooTurn = true; // volatile гарантирует чтение актуального значения из памяти

        public FooBar(int n)
        {
            this.n = n;
        }

        public void Foo(Action printFoo)
        {
            var spinner = new System.Threading.SpinWait();
            for (int i = 0; i < n; i++)
            {
                while (!_fooTurn)
                {
                    spinner.SpinOnce(); // Эффективное ожидание без полного усыпления потока
                }
                printFoo();
                _fooTurn = false;
            }
        }

        public void Bar(Action printBar)
        {
            var spinner = new System.Threading.SpinWait();
            for (int i = 0; i < n; i++)
            {
                while (_fooTurn)
                {
                    spinner.SpinOnce();
                }
                printBar();
                _fooTurn = true;
            }
        }
    }

    public class FooBarSemaphoreSlim
    {
        private System.Threading.SemaphoreSlim _fooSemaphore = new(1, 1); // турникет, изначально 1 - открыт
        private System.Threading.SemaphoreSlim _barSemaphore = new(0, 1); // турникет, изначально 0 - закрыт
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
        private int n;
        private System.Threading.ManualResetEventSlim _fooEvent = new(false); // шлагбаум закрыт
        private System.Threading.ManualResetEventSlim _barEvent = new(false);

        public FooBarManualResetEventSlim(int n)
        {
            this.n = n;
            _barEvent.Set(); // открываем для Foo
        }

        public void Foo(Action printFoo)
        {
            for (int i = 0; i < n; i++)
            {
                _barEvent.Wait();
                printFoo();
                _fooEvent.Set(); // открываем для Bar
                _barEvent.Reset(); // закрываем для Foo
            }
        }

        public void Bar(Action printBar)
        {
            for (int i = 0; i < n; i++)
            {
                _fooEvent.Wait();
                printBar();
                _barEvent.Set();
                _fooEvent.Reset();
            }
        }
    }
}
