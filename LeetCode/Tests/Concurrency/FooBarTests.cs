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
        private ManualResetEvent _fooEvent = new ManualResetEvent(true);
        private ManualResetEvent _barEvent = new ManualResetEvent(false);
        private int n;

        public FooBar(int n)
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
