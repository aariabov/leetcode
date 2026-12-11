using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Xunit;

namespace Tests.Concurrency;

/// <summary>
/// [Web crawler](https://leetcode.com/problems/web-crawler-multithreaded/description/)
/// </summary>
public class WebCrawlerTests
{
    // 1. Интерфейс из условия задачи (адаптированный под C#)
    public interface HtmlParser
    {
        IList<string> GetUrls(string url);
    }

    // 2. Вспомогательный класс для имитации сети/графа страниц в тестах
    public class MockHtmlParser : HtmlParser
    {
        private readonly Dictionary<string, List<string>> _graph = new();

        public MockHtmlParser(string[] urls, int[][] edges)
        {
            foreach (var url in urls)
            {
                _graph[url] = new List<string>();
            }

            foreach (var edge in edges)
            {
                string from = urls[edge[0]];
                string to = urls[edge[1]];
                _graph[from].Add(to);
            }
        }

        public IList<string> GetUrls(string url)
        {
            // Имитация небольшой задержки сети (по условию до 15ms)
            System.Threading.Thread.Sleep(5);
            return _graph.TryGetValue(url, out var neighbors) ? neighbors : new List<string>();
        }
    }

    [Fact]
    public void Test1()
    {
        // Arrange
        string[] urls =
        {
            "http://yahoo.com",
            "http://yahoo.com/news",
            "http://yahoo.com/news/topics/",
            "http://google.com",
            "http://yahoo.com/us",
        };
        int[][] edges =
        {
            new[] { 2, 0 },
            new[] { 2, 1 },
            new[] { 3, 2 },
            new[] { 3, 1 },
            new[] { 0, 4 },
        };
        string startUrl = "http://yahoo.com/news/topics/";

        var parser = new MockHtmlParser(urls, edges);
        var solution = new Solution();

        var expected = new HashSet<string>
        {
            "http://yahoo.com",
            "http://yahoo.com/news",
            "http://yahoo.com/news/topics/",
            "http://yahoo.com/us",
        };

        // Act
        IList<string> result = solution.Crawl(startUrl, parser);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expected.Count, result.Count);
        Assert.Equal(expected, new HashSet<string>(result));
    }

    [Fact]
    public void Test2()
    {
        // Arrange
        string[] urls =
        {
            "http://yahoo.com",
            "http://yahoo.com/news",
            "http://yahoo.com/news/topics/",
            "http://google.com",
        };
        int[][] edges =
        {
            new[] { 0, 2 },
            new[] { 2, 1 },
            new[] { 3, 2 },
            new[] { 3, 1 },
            new[] { 3, 0 },
        };
        string startUrl = "http://google.com";

        var parser = new MockHtmlParser(urls, edges);
        var solution = new Solution();

        var expected = new HashSet<string> { "http://google.com" };

        // Act
        IList<string> result = solution.Crawl(startUrl, parser);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expected.Count, result.Count);
        Assert.Equal(expected, new HashSet<string>(result));
    }

    class Solution
    {
        public IList<string> Crawl(string startUrl, HtmlParser htmlParser)
        {
            var hostName = GetHostName(startUrl);
            var visited = new ConcurrentDictionary<string, byte>();
            visited.TryAdd(startUrl, 0);

            // Инициализируем счетчик единицей (для startUrl)
            using var countdown = new CountdownEvent(1);

            void ProcessUrl(string currentUrl)
            {
                try
                {
                    var nextUrls = htmlParser.GetUrls(currentUrl);

                    foreach (string nextUrl in nextUrls)
                    {
                        if (GetHostName(nextUrl) == hostName && visited.TryAdd(nextUrl, 0))
                        {
                            countdown.AddCount();
                            Task.Run(() => ProcessUrl(nextUrl));
                        }
                    }
                }
                finally
                {
                    countdown.Signal(); // Уменьшаем счетчик при завершении обработки текущего URL
                }
            }

            Task.Run(() => ProcessUrl(startUrl));

            // Блокируем главный поток, пока счетчик не дойдет до 0
            countdown.Wait();

            return new List<string>(visited.Keys);
        }

        private string GetHostName(string url)
        {
            // Формат URL: http://example.org -> пропускаем "http://" (7 символов)
            int startIndex = 7;
            int slashIndex = url.IndexOf('/', startIndex);
            return slashIndex == -1
                ? url.Substring(startIndex)
                : url.Substring(startIndex, slashIndex - startIndex);
        }
    }

    // решение прошло, но ИИ указал, что есть проблемы
    class SolutionMy
    {
        public IList<string> Crawl(string startUrl, HtmlParser htmlParser)
        {
            var startHostName = (new Uri(startUrl)).Host;
            var results = new HashSet<string>();
            var queue = new ConcurrentQueue<string>();
            queue.Enqueue(startUrl);
            while (queue.Count > 0)
            {
                var countDownEvent = new CountdownEvent(1);
                for (int i = 0; i < queue.Count; i++)
                {
                    countDownEvent.AddCount(1);
                    queue.TryDequeue(out var url);
                    Task.Run(() =>
                    {
                        var curHost = (new Uri(url)).Host;
                        if (curHost == startHostName && !results.Contains(url))
                        {
                            results.Add(url);
                            var urls = htmlParser.GetUrls(url);
                            foreach (var childUrl in urls)
                            {
                                queue.Enqueue(childUrl);
                            }
                        }
                        countDownEvent.Signal();
                    });
                }

                countDownEvent.Signal();
                countDownEvent.Wait(); // ждем все таски на текущем уровне - тормоза
            }
            return results.ToList();
        }
    }

    class SolutionConcurrentQueue
    {
        public IList<string> Crawl(string startUrl, HtmlParser htmlParser)
        {
            var startHostName = (new Uri(startUrl)).Host;
            var results = new HashSet<string>();
            var queue = new ConcurrentQueue<Task>();
            queue.Enqueue(Task.Run(() => ProcessLink(startUrl)));
            while (queue.Count > 0 && queue.TryDequeue(out var task))
            {
                task.Wait();
            }
            return results.ToList();

            void ProcessLink(string url)
            {
                var curHost = (new Uri(url)).Host;
                if (curHost == startHostName && !results.Contains(url))
                {
                    results.Add(url);
                    var urls = htmlParser.GetUrls(url);
                    foreach (var childUrl in urls)
                    {
                        queue.Enqueue(Task.Run(() => ProcessLink(childUrl)));
                    }
                }
            }
        }
    }

    class SolutionBFS
    {
        public IList<string> Crawl(string startUrl, HtmlParser htmlParser)
        {
            var startHostName = (new Uri(startUrl)).Host;
            var results = new HashSet<string>();
            var queue = new ConcurrentQueue<string>();
            queue.Enqueue(startUrl);
            while (queue.Count > 0)
            {
                var levelUrls = new List<string>();
                for (int i = 0; i < queue.Count; i++)
                {
                    queue.TryDequeue(out var curUrl);
                    levelUrls.Add(curUrl);
                }
                Parallel.ForEach(
                    levelUrls,
                    url =>
                    {
                        var curHost = (new Uri(url)).Host;
                        if (curHost == startHostName && !results.Contains(url))
                        {
                            results.Add(url);
                            var urls = htmlParser.GetUrls(url);
                            foreach (var childUrl in urls)
                            {
                                queue.Enqueue(childUrl);
                            }
                        }
                    }
                );
            }
            return results.ToList();
        }
    }

    // рекурсивное решение
    class SolutionRec
    {
        public IList<string> Crawl(string startUrl, HtmlParser htmlParser)
        {
            var startHostName = (new Uri(startUrl)).Host;
            var results = new HashSet<string>();
            ProcessLink(startUrl).Wait();
            return results.ToList();

            async Task ProcessLink(string url)
            {
                var curHost = (new Uri(url)).Host;
                if (curHost == startHostName && !results.Contains(url))
                {
                    results.Add(url);
                    var urls = await Task.Run(() => htmlParser.GetUrls(url));
                    var tasks = new List<Task>();
                    foreach (var childUrl in urls)
                    {
                        tasks.Add(Task.Run(() => ProcessLink(childUrl)));
                    }

                    await Task.WhenAll(tasks);
                }
            }
        }
    }
}
