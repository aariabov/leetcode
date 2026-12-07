using System.Collections.Concurrent;
using Xunit.Abstractions;

namespace Tests.Concurrency;

public class BoundedBlockingQueueTests
{
    private readonly ITestOutputHelper _output;

    public BoundedBlockingQueueTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task Test()
    {
        BoundedBlockingQueue queue = new BoundedBlockingQueue(2); // initialize the queue with capacity = 2.

        // queue.Enqueue(1); // The producer thread enqueues 1 to the queue.
        // queue.Dequeue(); // The consumer thread calls dequeue and returns 1 from the queue.
        // queue.Dequeue(); // Since the queue is empty, the consumer thread is blocked.
        // queue.Enqueue(0); // The producer thread enqueues 0 to the queue. The consumer thread is unblocked and returns 0 from the queue.
        // queue.Enqueue(2); // The producer thread enqueues 2 to the queue.
        // queue.Enqueue(3); // The producer thread enqueues 3 to the queue.
        // queue.Enqueue(4); // The producer thread is blocked because the queue's capacity (2) is reached.
        // queue.Dequeue(); // The consumer thread returns 2 from the queue. The producer thread is unblocked and enqueues 4 to the queue.
        // queue.Size(); // 2 elements remaining in the queue. size() is always called at the end of each test case.

        var producerTask = Task.Run(async () =>
        {
            queue.Enqueue(1);
            await Task.Yield();
            queue.Enqueue(0);
            queue.Enqueue(2);
            queue.Enqueue(3);
            queue.Enqueue(4);
        });
        var consumerTask = Task.Run(async () =>
        {
            Assert.Equal(1, queue.Dequeue());
            Assert.Equal(0, queue.Dequeue());
            await Task.Yield();
            Assert.Equal(2, queue.Dequeue());
        });
        await Task.WhenAll(producerTask, consumerTask);
        Assert.Equal(2, queue.Size());
    }

    [Fact]
    public async Task Test1()
    {
        BoundedBlockingQueue queue = new BoundedBlockingQueue(3); // initialize the queue with capacity = 3.

        // queue.Enqueue(1); // Producer thread P1 enqueues 1 to the queue.
        // queue.Enqueue(0); // Producer thread P2 enqueues 0 to the queue.
        // queue.Enqueue(2); // Producer thread P3 enqueues 2 to the queue.
        // queue.Dequeue(); // Consumer thread C1 calls dequeue.
        // queue.Dequeue(); // Consumer thread C2 calls dequeue.
        // queue.Dequeue(); // Consumer thread C3 calls dequeue.
        // queue.Enqueue(3); // One of the producer threads enqueues 3 to the queue.
        // queue.Size(); // 1 element remaining in the queue.

        var tasks = new List<Task>();
        tasks.Add(Task.Run(() => queue.Enqueue(1)));
        tasks.Add(Task.Run(() => queue.Enqueue(0)));
        tasks.Add(Task.Run(() => queue.Enqueue(2)));
        tasks.Add(Task.Run(() => queue.Dequeue()));
        tasks.Add(Task.Run(() => queue.Dequeue()));
        tasks.Add(Task.Run(() => queue.Dequeue()));
        tasks.Add(Task.Run(() => queue.Enqueue(3)));
        await Task.WhenAll(tasks);
        Assert.Equal(1, queue.Size());
    }

    public class BoundedBlockingQueue
    {
        private int _capacity;
        private object _lock = new object();
        private ConcurrentQueue<int> _queue = new();
        private SemaphoreSlim _enSemaphore;
        private SemaphoreSlim _deSemaphore;

        public BoundedBlockingQueue(int capacity)
        {
            _capacity = capacity;
            _enSemaphore = new SemaphoreSlim(capacity, capacity);
            _deSemaphore = new SemaphoreSlim(0, capacity);
        }

        public int Size()
        {
            lock (_lock)
            {
                return _queue.Count;
            }
        }

        public int Dequeue()
        {
            _deSemaphore.Wait();
            _queue.TryDequeue(out var el);
            _enSemaphore.Release();
            return el;
        }

        public void Enqueue(int element)
        {
            _enSemaphore.Wait();
            _queue.Enqueue(element);
            _deSemaphore.Release();
        }
    }

    public class BoundedBlockingQueueSpinWait
    {
        private int _capacity;
        private object _lock = new object();
        private ConcurrentQueue<int> _queue = new();

        public BoundedBlockingQueueSpinWait(int capacity)
        {
            _capacity = capacity;
        }

        public int Size()
        {
            lock (_lock)
            {
                return _queue.Count;
            }
        }

        public int Dequeue()
        {
            var spinner = new SpinWait();
            while (_queue.Count == 0)
            {
                spinner.SpinOnce();
            }
            _queue.TryDequeue(out var el);
            return el;
        }

        public void Enqueue(int element)
        {
            var spinner = new SpinWait();
            while (_queue.Count == _capacity)
            {
                spinner.SpinOnce();
            }
            _queue.Enqueue(element);
        }
    }

    public class BoundedBlockingQueueMonitor
    {
        private int _capacity;
        private object _lock = new object();
        private Queue<int> _queue = new Queue<int>();

        public BoundedBlockingQueueMonitor(int capacity)
        {
            _capacity = capacity;
        }

        public int Size()
        {
            lock (_lock)
            {
                return _queue.Count;
            }
        }

        public int Dequeue()
        {
            lock (_lock)
            {
                while (_queue.Count == 0)
                {
                    Monitor.Wait(_lock);
                }
                var el = _queue.Dequeue();
                Monitor.PulseAll(_lock);
                return el;
            }
        }

        public void Enqueue(int element)
        {
            lock (_lock)
            {
                while (_queue.Count == _capacity)
                {
                    Monitor.Wait(_lock);
                }
                _queue.Enqueue(element);
                Monitor.PulseAll(_lock);
            }
        }
    }
}
