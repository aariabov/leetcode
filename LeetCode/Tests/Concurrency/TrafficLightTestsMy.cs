using Xunit.Abstractions;

namespace Tests.Concurrency;

/// <summary>
/// [Светофор](https://leetcode.com/problems/traffic-light-controlled-intersection/description)
/// </summary>
public class TrafficLightTestsMy
{
    private readonly ITestOutputHelper _output;

    public TrafficLightTestsMy(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task Test()
    {
        var trafficLight = new TrafficLight();
        int[] cars = new int[] { 1, 3, 5, 2, 4 };
        int[] directions = new int[] { 2, 1, 2, 4, 3 };
        int[] arrivalTimes = new int[] { 100, 200, 300, 400, 500 };

        string[] expected =
        [
            "Car 1 Has Passed Road A In Direction 2",
            "Car 3 Has Passed Road A In Direction 1",
            "Car 5 Has Passed Road A In Direction 2",
            "Traffic Light On Road B Is Green",
            "Car 2 Has Passed Road B In Direction 4",
            "Car 4 Has Passed Road B In Direction 3",
        ];

        var results = new List<string>();

        var tasks = new List<Task>();
        for (int i = 0; i < cars.Length; i++)
        {
            var roadId = directions[i] is 1 or 2 ? 1 : 2;
            var direction = directions[i];
            var carId = cars[i];
            var delay = arrivalTimes[i];

            var task = Task.Run(async () =>
            {
                await Task.Delay(delay);
                trafficLight.CarArrived(
                    carId,
                    roadId,
                    direction,
                    () =>
                        results.Add($"Traffic Light On Road {(roadId == 1 ? "A" : "B")} Is Green"),
                    () =>
                        results.Add(
                            $"Car {carId} Has Passed Road {(roadId == 1 ? "A" : "B")} In Direction {direction}"
                        )
                );
            });
            tasks.Add(task);
        }
        await Task.WhenAll(tasks);
        Assert.Equal(string.Join(',', expected), string.Join(',', results));
    }

    [Fact]
    public async Task Test2()
    {
        var trafficLight = new TrafficLight();
        int[] cars = new int[] { 1, 2, 3, 4, 5 };
        int[] directions = new int[] { 2, 4, 3, 3, 1 };
        int[] arrivalTimes = new int[] { 100, 200, 300, 400, 400 };

        string[] expected =
        [
            "Car 1 Has Passed Road A In Direction 2",
            "Traffic Light On Road B Is Green",
            "Car 2 Has Passed Road B In Direction 4",
            "Car 3 Has Passed Road B In Direction 3",
            "Car 4 Has Passed Road B In Direction 3",
            "Traffic Light On Road A Is Green",
            "Car 5 Has Passed Road A In Direction 1",
        ];

        var results = new List<string>();

        var tasks = new List<Task>();
        for (int i = 0; i < cars.Length; i++)
        {
            var roadId = directions[i] is 1 or 2 ? 1 : 2;
            var direction = directions[i];
            var carId = cars[i];
            var delay = arrivalTimes[i];

            var task = Task.Run(async () =>
            {
                await Task.Delay(delay);
                trafficLight.CarArrived(
                    carId,
                    roadId,
                    direction,
                    () =>
                        results.Add($"Traffic Light On Road {(roadId == 1 ? "A" : "B")} Is Green"),
                    () =>
                        results.Add(
                            $"Car {carId} Has Passed Road {(roadId == 1 ? "A" : "B")} In Direction {direction}"
                        )
                );
            });
            tasks.Add(task);
        }
        await Task.WhenAll(tasks);
        Assert.Equal(string.Join(',', expected), string.Join(',', results));
    }

    public class TrafficLight
    {
        private int GreenRoadId = 1;
        private object locker = new object();

        public void CarArrived(
            int carId,
            int roadId, // ID 1 (road A) or 2 (road B)
            int direction, // Direction of the car
            Action turnGreen, // Use turnGreen() to turn light to green on current road
            Action crossCar // Use crossCar() to make car cross the intersection
        )
        {
            lock (locker)
            {
                if (roadId != GreenRoadId)
                {
                    turnGreen();
                    GreenRoadId = roadId;
                }

                crossCar();
            }
        }
    }

    // сложное решение для одновременного проезда машин
    public class TrafficLight2SemaphoreSlim
    {
        private int _currentGreenRoad = 1;
        private int _carsOnIntersection = 0;

        // Семафор для доступа к самому перекрестку (как единому ресурсу для дороги)
        // Его захватывает первая машина из группы и удерживает до тех пор, пока перекресток не покинет последняя машина этой же группы.
        private readonly SemaphoreSlim _intersectionLock = new SemaphoreSlim(1, 1);

        // Семафор для безопасного изменения счетчика машин
        private readonly SemaphoreSlim _counterLock = new SemaphoreSlim(1, 1);

        public void CarArrived(
            int carId,
            int roadId,
            int direction,
            Action turnGreen,
            Action crossCar
        )
        {
            // 1. Вход на перекресток (регистрация машины)
            _counterLock.Wait();
            try
            {
                // Если на перекрестке никого нет или приехала машина с другой дороги:
                if (_currentGreenRoad != roadId)
                {
                    // Если на перекрестке еще едут машины с предыдущей дороги,
                    // мы не можем переключить свет прямо сейчас. Освобождаем счетчик и ждем перекресток.
                    if (_carsOnIntersection > 0)
                    {
                        _counterLock.Release();
                        _intersectionLock.Wait(); // Ждем, пока последняя машина с другой дороги уедет
                        _counterLock.Wait();
                    }
                    else
                    {
                        _intersectionLock.Wait(); // Занимаем перекресток для нашей дороги
                    }

                    // Повторная проверка (на случай, если другая машина нашей дороги уже переключила свет)
                    if (_currentGreenRoad != roadId)
                    {
                        turnGreen();
                        _currentGreenRoad = roadId;
                    }
                }
                else if (_carsOnIntersection == 0)
                {
                    // Дорога наша, но перекресток был пуст — занимаем его
                    _intersectionLock.Wait();
                }

                _carsOnIntersection++;
            }
            finally
            {
                _counterLock.Release();
            }

            // 2. Проезд машины (выполняется ПАРАЛЛЕЛЬНО для всех машин текущей дороги!)
            try
            {
                crossCar();
            }
            finally
            {
                // 3. Выезд с перекрестка
                _counterLock.Wait();
                try
                {
                    _carsOnIntersection--;
                    // Если мы были последней машиной на перекрестке — освобождаем его для других дорог
                    if (_carsOnIntersection == 0)
                    {
                        _intersectionLock.Release();
                    }
                }
                finally
                {
                    _counterLock.Release();
                }
            }
        }
    }

    // аналог lock
    public class TrafficLightSemaphoreSlim
    {
        private int _currentGreenRoad = 1;
        private readonly System.Threading.SemaphoreSlim _semaphore = new(1, 1);

        public void CarArrived(
            int carId,
            int roadId,
            int direction,
            Action turnGreen,
            Action crossCar
        )
        {
            _semaphore.Wait();
            try
            {
                if (_currentGreenRoad != roadId)
                {
                    turnGreen();
                    _currentGreenRoad = roadId;
                }
                crossCar();
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }

    public class TrafficLightReaderWriterLockSlim
    {
        private int GreenRoadId = 1;
        private readonly ReaderWriterLockSlim _rwLock = new ReaderWriterLockSlim();

        public void CarArrived(
            int carId,
            int roadId, // ID 1 (road A) or 2 (road B)
            int direction, // Direction of the car
            Action turnGreen, // Use turnGreen() to turn light to green on current road
            Action crossCar // Use crossCar() to make car cross the intersection
        )
        {
            _rwLock.EnterReadLock();
            if (roadId == GreenRoadId)
            {
                crossCar();
                _rwLock.ExitReadLock();
                return;
            }
            _rwLock.ExitReadLock();

            _rwLock.EnterWriteLock();
            turnGreen();
            GreenRoadId = roadId;
            crossCar();
            _rwLock.ExitWriteLock();
        }
    }

    // тупое решение в лоб, но leetcode почему-то принимает)) - просто повезло
    public class TrafficLightStupid
    {
        private bool IsAGreen = true;

        public void CarArrived(
            int carId,
            int roadId, // ID 1 (road A) or 2 (road B)
            int direction, // Direction of the car
            Action turnGreen, // Use turnGreen() to turn light to green on current road
            Action crossCar // Use crossCar() to make car cross the intersection
        )
        {
            if (IsAGreen)
            {
                if (roadId == 1)
                {
                    crossCar();
                }
                else
                {
                    turnGreen();
                    IsAGreen = false;
                    crossCar();
                }
            }
            else
            {
                if (roadId == 2)
                {
                    crossCar();
                }
                else
                {
                    turnGreen();
                    IsAGreen = true;
                    crossCar();
                }
            }
        }
    }
}
