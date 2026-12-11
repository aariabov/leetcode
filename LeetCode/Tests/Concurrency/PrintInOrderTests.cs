using Xunit.Abstractions;

namespace Tests.Concurrency;

/// <summary>
/// [Вывод по очереди](https://leetcode.com/problems/print-in-order/description)
/// </summary>
public class PrintInOrderTests
{
    private readonly ITestOutputHelper _output;
    private readonly StringWriter _stringWriter;
    private readonly TextWriter _originalOut;

    public PrintInOrderTests(ITestOutputHelper output)
    {
        _output = output;
        _originalOut = Console.Out;
        _stringWriter = new StringWriter();
        Console.SetOut(_stringWriter);
    }

    [Fact]
    public async Task Test()
    {
        var foo = new Foo();
        var task1 = Task.Run(() => foo.First(() => Console.Write("first")));
        var task2 = Task.Run(() => foo.Second(() => Console.Write("second")));
        var task3 = Task.Run(() => foo.Third(() => Console.Write("third")));
        await Task.WhenAll(task1, task2, task3);
        Assert.Equal("firstsecondthird", _stringWriter.ToString());
    }

    [Fact]
    public async Task Test1()
    {
        var foo = new Foo();
        var task1 = Task.Run(() => foo.First(() => Console.Write("first")));
        var task2 = Task.Run(() => foo.Third(() => Console.Write("third")));
        var task3 = Task.Run(() => foo.Second(() => Console.Write("second")));
        await Task.WhenAll(task1, task2, task3);
        Assert.Equal("firstsecondthird", _stringWriter.ToString());
    }

    public class Foo
    {
        private CountdownEvent _isFirstDone = new CountdownEvent(1);
        private CountdownEvent _isSecondDone = new CountdownEvent(1);

        public void First(Action printFirst)
        {
            printFirst();
            _isFirstDone.Signal();
        }

        public void Second(Action printSecond)
        {
            _isFirstDone.Wait();
            printSecond();
            _isSecondDone.Signal();
        }

        public void Third(Action printThird)
        {
            _isSecondDone.Wait();
            printThird();
        }
    }

    public class FooSpinLock
    {
        private SpinLock _spinLock = new SpinLock();
        private int _step = 1;

        public void First(Action printFirst)
        {
            // Первый поток не ждёт других, но захватывает замок для безопасного изменения _step
            bool lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);
                printFirst();
                _step = 2;
            }
            finally
            {
                if (lockTaken)
                    _spinLock.Exit();
            }
        }

        public void Second(Action printSecond)
        {
            WaitForStep(2);

            bool lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);
                printSecond();
                _step = 3;
            }
            finally
            {
                if (lockTaken)
                    _spinLock.Exit();
            }
        }

        public void Third(Action printThird)
        {
            WaitForStep(3);

            bool lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);
                printThird();
            }
            finally
            {
                if (lockTaken)
                    _spinLock.Exit();
            }
        }

        // Вспомогательный метод безопасного ожидания нужного шага
        private void WaitForStep(int targetStep)
        {
            while (true)
            {
                bool lockTaken = false;
                try
                {
                    _spinLock.Enter(ref lockTaken);
                    if (_step == targetStep)
                    {
                        return; // Очередь наступила, выходим (блок finally освободит замок)
                    }
                }
                finally
                {
                    if (lockTaken)
                        _spinLock.Exit();
                }

                // Даём процессорному ядру небольшую передышку между проверками
                Thread.Yield();
            }
        }
    }

    public class FooTaskCompletionSource
    {
        private TaskCompletionSource<bool> _isFirstDone = new TaskCompletionSource<bool>();
        private TaskCompletionSource<bool> _isSecondDone = new TaskCompletionSource<bool>();

        public void First(Action printFirst)
        {
            printFirst();
            _isFirstDone.SetResult(true);
        }

        public void Second(Action printSecond)
        {
            _isFirstDone.Task.Wait();
            printSecond();
            _isSecondDone.SetResult(true);
        }

        public void Third(Action printThird)
        {
            _isSecondDone.Task.Wait();
            printThird();
        }
    }

    public class FooSemaphore
    {
        private Semaphore _isFirstDone = new(0, 1);
        private Semaphore _isSecondDone = new(0, 1);

        public void First(Action printFirst)
        {
            printFirst();
            _isFirstDone.Release();
        }

        public void Second(Action printSecond)
        {
            _isFirstDone.WaitOne();
            printSecond();
            _isSecondDone.Release();
        }

        public void Third(Action printThird)
        {
            _isSecondDone.WaitOne();
            printThird();
        }
    }

    public class FooManualResetEventSlim
    {
        private ManualResetEventSlim _isFirstDone = new ManualResetEventSlim(false);
        private ManualResetEventSlim _isSecondDone = new ManualResetEventSlim(false);

        public void First(Action printFirst)
        {
            printFirst();
            _isFirstDone.Set();
        }

        public void Second(Action printSecond)
        {
            _isFirstDone.Wait();
            printSecond();
            _isSecondDone.Set();
        }

        public void Third(Action printThird)
        {
            _isSecondDone.Wait();
            printThird();
        }
    }

    public class FooAutoResetEvent
    {
        private AutoResetEvent _isFirstDone = new AutoResetEvent(false);
        private AutoResetEvent _isSecondDone = new AutoResetEvent(false);

        public void First(Action printFirst)
        {
            printFirst();
            _isFirstDone.Set();
        }

        public void Second(Action printSecond)
        {
            _isFirstDone.WaitOne(); // ждем первый
            printSecond();
            _isSecondDone.Set(); // пропускаем второй
        }

        public void Third(Action printThird)
        {
            _isSecondDone.WaitOne();
            printThird();
        }
    }

    public class FooSpinWait
    {
        private volatile bool _isFirstDone = false; // volatile чтобы не кешировалось
        private volatile bool _isSecondDone = false;
        private object _locker = new object();

        public void First(Action printFirst)
        {
            printFirst();
            _isFirstDone = true;
        }

        public void Second(Action printSecond)
        {
            var spinner = new SpinWait();
            while (!_isFirstDone)
            {
                spinner.SpinOnce(); // крутим пока _isFirstDone не станет true
            }

            printSecond();
            _isSecondDone = true;
        }

        public void Third(Action printThird)
        {
            var spinner = new SpinWait();
            while (!_isSecondDone)
            {
                spinner.SpinOnce();
            }

            printThird();
        }
    }

    public class FooMonitor
    {
        private readonly object _locker = new object();
        private bool _isFirstDone = false;
        private bool _isSecondDone = false;

        public void First(Action printFirst)
        {
            lock (_locker)
            {
                printFirst();
                _isFirstDone = true;
                Monitor.PulseAll(_locker); // будим другие потоки
            }
        }

        public void Second(Action printSecond)
        {
            lock (_locker)
            {
                while (!_isFirstDone)
                {
                    Monitor.Wait(_locker);
                }

                printSecond();
                _isSecondDone = true;
                Monitor.Pulse(_locker); // будим третий поток
            }
        }

        public void Third(Action printThird)
        {
            lock (_locker)
            {
                while (!_isSecondDone)
                {
                    Monitor.Wait(_locker);
                }
                printThird();
            }
        }
    }
}
