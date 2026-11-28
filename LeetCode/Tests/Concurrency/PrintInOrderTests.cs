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

    private class Foo
    {
        private System.Threading.ManualResetEventSlim _firstEvent = new(false); // шлагбаум закрыт
        private System.Threading.ManualResetEventSlim _secondEvent = new(false);

        public void First(Action printFirst)
        {
            printFirst();
            _firstEvent.Set(); // открываем шлагбаум
        }

        public void Second(Action printSecond)
        {
            _firstEvent.Wait(); // ждем, когда откроют шлагбаум
            printSecond();
            _secondEvent.Set(); // открываем шлагбаум
        }

        public void Third(Action printThird)
        {
            _secondEvent.Wait(); // ждем, когда откроют шлагбаум
            printThird();
        }
    }

    private class FooSemaphoreSlim
    {
        private System.Threading.SemaphoreSlim _firstSemaphore = new(0, 1); // турникет, изначально 0 - закрыт
        private System.Threading.SemaphoreSlim _secondSemaphore = new(0, 1);

        public void First(Action printFirst)
        {
            printFirst();
            _firstSemaphore.Release(); // открываем турникет, счетчик станет 1
        }

        public void Second(Action printSecond)
        {
            _firstSemaphore.Wait(); // ждем пока откроется турникет (счетчик станет 1)
            printSecond();
            _secondSemaphore.Release(); // открываем турникет, счетчик станет 1
        }

        public void Third(Action printThird)
        {
            _secondSemaphore.Wait(); // ждем пока откроется турникет (счетчик станет 1)
            printThird();
        }
    }

    private class FooLockMonitor
    {
        private object locker = new object();
        private int step = 1;

        public void First(Action printFirst)
        {
            lock (locker)
            {
                printFirst();
                step = 2;
                System.Threading.Monitor.PulseAll(locker); // Будим все спящие потоки
            }
        }

        public void Second(Action printSecond)
        {
            lock (locker)
            {
                while (step != 2)
                {
                    System.Threading.Monitor.Wait(locker); // Отпускаем lock и засыпаем до сигнала
                }
                printSecond();
                step = 3;
                System.Threading.Monitor.PulseAll(locker); // Будим все спящие потоки
            }
        }

        public void Third(Action printThird)
        {
            lock (locker)
            {
                while (step != 3)
                {
                    System.Threading.Monitor.Wait(locker); // Отпускаем lock и засыпаем до сигнала
                }
                printThird();
            }
        }
    }

    private class FooTaskCompletionSource
    {
        private readonly System.Threading.Tasks.TaskCompletionSource<bool> _firstTcs = new();
        private readonly System.Threading.Tasks.TaskCompletionSource<bool> _secondTcs = new();

        public FooTaskCompletionSource() { }

        public void First(Action printFirst)
        {
            // printFirst() outputs "first". Do not change or remove this line.
            printFirst();
            _firstTcs.SetResult(true);
        }

        public void Second(Action printSecond)
        {
            _firstTcs.Task.Wait();
            // printSecond() outputs "second". Do not change or remove this line.
            printSecond();
            _secondTcs.SetResult(true);
        }

        public void Third(Action printThird)
        {
            _secondTcs.Task.Wait();
            // printThird() outputs "third". Do not change or remove this line.
            printThird();
        }
    }
}
