using System.Collections.Concurrent;
using FluentAssertions;

namespace Tests.Concurrency;

/// <summary>
/// [Обед философов](https://leetcode.com/problems/the-dining-philosophers/description)
/// </summary>
public class DiningPhilosophersTests
{
    [Fact]
    public async Task Test()
    {
        var sut = new DiningPhilosophers();
        var log = new ConcurrentQueue<string>();
        var forks = new int[5]; // 0 = свободна, 1 = занята

        // Атомарно меняет статус вилки и падает, если её состояние неверное
        void UseFork(int forkIndex, int expected, int next, string code)
        {
            Interlocked
                .CompareExchange(ref forks[forkIndex], next, expected)
                .Should()
                .Be(expected, $"конфликт на вилке {forkIndex} при операции {code}");
            log.Enqueue(code);
        }

        var tasks = Enumerable
            .Range(0, 5)
            .Select(id =>
                Task.Run(() =>
                {
                    int left = id;
                    int right = (id + 1) % 5;

                    sut.WantsToEat(
                        id,
                        () => UseFork(left, expected: 0, next: 1, $"{id}11"), // pick left
                        () => UseFork(right, expected: 0, next: 1, $"{id}21"), // pick right
                        () => log.Enqueue($"{id}03"), // eat
                        () => UseFork(left, expected: 1, next: 0, $"{id}12"), // put left
                        () => UseFork(right, expected: 1, next: 0, $"{id}22") // put right
                    );
                })
            )
            .ToArray();

        // Защита от Deadlock
        var completed = await Task.WhenAny(Task.WhenAll(tasks), Task.Delay(3000));
        completed.IsCompletedSuccessfully.Should().BeTrue("возможен Deadlock");

        // Проверяем, что все 25 событий записаны и правильный порядок соблюдён у каждого философа
        var result = log.ToArray();
        result.Should().HaveCount(25);

        for (int id = 0; id < 5; id++)
        {
            var actions = result.Where(x => x.StartsWith(id.ToString())).ToList();
            actions.Take(2).Should().BeEquivalentTo([$"{id}11", $"{id}21"]);
            actions[2].Should().Be($"{id}03");
            actions.Skip(3).Should().BeEquivalentTo([$"{id}12", $"{id}22"]);
        }
    }

    public class DiningPhilosophers
    {
        // Разрешаем одновременно тянуться за вилками только 4 философам из 5
        private readonly SemaphoreSlim _tableLimit = new SemaphoreSlim(4, 4);

        // вилки, будем использовать для блокировок
        private readonly object[] _forks = new object[5];

        public DiningPhilosophers()
        {
            for (int i = 0; i < 5; i++)
            {
                _forks[i] = new object();
            }
        }

        public void WantsToEat(
            int philosopher,
            Action pickLeftFork,
            Action pickRightFork,
            Action eat,
            Action putLeftFork,
            Action putRightFork
        )
        {
            int leftFork = philosopher;
            int rightFork = (philosopher + 1) % 5;

            // Ждем свободного «места» для захвата вилок
            _tableLimit.Wait();
            try
            {
                lock (_forks[leftFork])
                {
                    lock (_forks[rightFork])
                    {
                        pickLeftFork();
                        pickRightFork();
                        eat();
                        putRightFork();
                        putLeftFork();
                    }
                }
            }
            finally
            {
                _tableLimit.Release();
            }
        }
    }

    public class DiningPhilosophersSmartLock
    {
        private readonly object[] _forks = new object[5];

        public DiningPhilosophersSmartLock()
        {
            for (int i = 0; i < 5; i++)
            {
                _forks[i] = new object();
            }
        }

        public void WantsToEat(
            int philosopher,
            Action pickLeftFork,
            Action pickRightFork,
            Action eat,
            Action putLeftFork,
            Action putRightFork
        )
        {
            int leftFork = philosopher;
            int rightFork = (philosopher + 1) % 5;

            // Асимметричный захват вилок предотвращает цикл ожидания (deadlock)
            if (philosopher % 2 == 0)
            {
                lock (_forks[leftFork])
                {
                    lock (_forks[rightFork])
                    {
                        pickLeftFork();
                        pickRightFork();
                        eat();
                        putRightFork();
                        putLeftFork();
                    }
                }
            }
            else
            {
                lock (_forks[rightFork])
                {
                    lock (_forks[leftFork])
                    {
                        pickRightFork();
                        pickLeftFork();
                        eat();
                        putLeftFork();
                        putRightFork();
                    }
                }
            }
        }
    }

    public class DiningPhilosophersSpinWait
    {
        private readonly int[] _forkStatuses = new int[5];

        public void WantsToEat(
            int philosopher,
            Action pickLeftFork,
            Action pickRightFork,
            Action eat,
            Action putLeftFork,
            Action putRightFork
        )
        {
            int leftIdx = (philosopher + 1) % 5;
            int rightIdx = philosopher;
            var spinner = new SpinWait();

            while (true)
            {
                // Пытаемся атомарно захватить левую вилку (0 -> 1)
                if (Interlocked.CompareExchange(ref _forkStatuses[leftIdx], 1, 0) == 0)
                {
                    // Если левая получена, пытаемся сразу захватить правую (0 -> 1)
                    if (Interlocked.CompareExchange(ref _forkStatuses[rightIdx], 1, 0) == 0)
                    {
                        break; // Обе вилки успешно захвачены!
                    }

                    // Правая занята — отпускаем левую, чтобы не создать Deadlock
                    Volatile.Write(ref _forkStatuses[leftIdx], 0);
                }

                spinner.SpinOnce();
            }

            pickLeftFork();
            pickRightFork();
            eat();
            putLeftFork();
            putRightFork();

            // Освобождаем обе вилки с барьером памяти
            Volatile.Write(ref _forkStatuses[leftIdx], 0);
            Volatile.Write(ref _forkStatuses[rightIdx], 0);
        }
    }

    class DiningPhilosophersSemaphoreSlim
    {
        private SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

        public void WantsToEat(
            int philosopher,
            Action pickLeftFork,
            Action pickRightFork,
            Action eat,
            Action putLeftFork,
            Action putRightFork
        )
        {
            _semaphore.Wait();
            pickLeftFork();
            pickRightFork();
            eat();
            putLeftFork();
            putRightFork();
            _semaphore.Release();
        }
    }

    class DiningPhilosophersAutoResetEvent
    {
        private AutoResetEvent _autoResetEvent = new AutoResetEvent(true);

        public void WantsToEat(
            int philosopher,
            Action pickLeftFork,
            Action pickRightFork,
            Action eat,
            Action putLeftFork,
            Action putRightFork
        )
        {
            _autoResetEvent.WaitOne();
            pickLeftFork();
            pickRightFork();
            eat();
            putLeftFork();
            putRightFork();
            _autoResetEvent.Set();
        }
    }

    class DiningPhilosophersLock
    {
        private object _locker = new object();

        public void WantsToEat(
            int philosopher,
            Action pickLeftFork,
            Action pickRightFork,
            Action eat,
            Action putLeftFork,
            Action putRightFork
        )
        {
            lock (_locker)
            {
                pickLeftFork();
                pickRightFork();
                eat();
                putLeftFork();
                putRightFork();
            }
        }
    }
}
