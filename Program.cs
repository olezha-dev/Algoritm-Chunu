using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace ConvexHullChan
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Алгоритм Чана для построения выпуклой оболочки");

            string dataDirectory = "test_data";
            int testSetsCount = 50; 
            int minPoints = 100;
            int maxPoints = 10000;

            Console.WriteLine($"Генерация {testSetsCount} наборов тестовых данных...");
            TestDataGenerator.GenerateTestData(dataDirectory, testSetsCount, minPoints, maxPoints);
            Console.WriteLine("Генерация завершенa");

            Console.WriteLine("Запуск тестирования");
            var results = new List<AlgorithmMetrics>();

            var testFiles = Directory.GetFiles(dataDirectory, "test_*.txt")
                                     .OrderBy(f => int.Parse(Path.GetFileNameWithoutExtension(f).Split('_')[1]))
                                     .ToList();

            foreach (var file in testFiles)
            {
                Console.Write($"Обработка {Path.GetFileName(file)}... ");

                var points = TestDataGenerator.LoadPointsFromFile(file);
                var hull = ChanConvexHull.ConvexHull(points, out var metrics);

                results.Add(metrics);
                Console.WriteLine($"Выполнено. {metrics}");
            }

            AnalyzeResults(results);

            if (testFiles.Count > 0)
            {
                var lastPoints = TestDataGenerator.LoadPointsFromFile(testFiles.Last());
                var lastHull = ChanConvexHull.ConvexHull(lastPoints, out _);
                SaveHullToFile(lastHull, "last_hull.txt");
                Console.WriteLine("Последняя построенная оболочка сохранена в last_hull.txt");
            }

            Console.WriteLine("Тестирование завершено");
            Console.ReadKey();
        }

        static void AnalyzeResults(List<AlgorithmMetrics> results)
        {
            Console.WriteLine("АНАЛИЗ РЕЗУЛЬТАТОВ");

            var grouped = results.GroupBy(r => r.TotalPoints)
                                 .OrderBy(g => g.Key)
                                 .ToList();

            Console.WriteLine("Статистика по размеру входных данных:");
            Console.WriteLine("Размер | Кол-во тестов | Среднее время (мс) | Среднее кол-во итераций | Средний размер оболочки");
            Console.WriteLine("------|---------------|-------------------|------------------------|----------------------");

            foreach (var group in grouped)
            {
                var avgTime = group.Average(r => r.ExecutionTimeMs);
                var avgIterations = group.Average(r => r.Iterations);
                var avgHullSize = group.Average(r => r.HullSize);

                Console.WriteLine($"{group.Key,6} | {group.Count(),13} | {avgTime,17:F2} | {avgIterations,22:F0} | {avgHullSize,20:F0}");
            }
            Console.WriteLine("\nОбщая статистика:");
            Console.WriteLine($"Всего тестов: {results.Count}");
            Console.WriteLine($"Среднее время выполнения: {results.Average(r => r.ExecutionTimeMs):F2} мс");
            Console.WriteLine($"Минимальное время: {results.Min(r => r.ExecutionTimeMs)} мс");
            Console.WriteLine($"Максимальное время: {results.Max(r => r.ExecutionTimeMs)} мс");
            Console.WriteLine($"Среднее количество итераций: {results.Average(r => r.Iterations):F0}");
            Console.WriteLine($"Средний размер выпуклой оболочки: {results.Average(r => r.HullSize):F0}");

            var hullSizeCorrelation = CalculateCorrelation(results.Select(r => (double)r.HullSize).ToList(),
                                                            results.Select(r => (double)r.ExecutionTimeMs).ToList());
            Console.WriteLine($"\nКорреляция между размером оболочки и временем: {hullSizeCorrelation:F3}");

            var pointsCorrelation = CalculateCorrelation(results.Select(r => (double)r.TotalPoints).ToList(),
                                                          results.Select(r => (double)r.ExecutionTimeMs).ToList());
            Console.WriteLine($"Корреляция между количеством точек и временем: {pointsCorrelation:F3}");
            SaveResultsToCsv(results, "results.csv");
            Console.WriteLine("\nПодробные результаты сохранены в results.csv");
        }

        static double CalculateCorrelation(List<double> x, List<double> y)
        {
            if (x.Count != y.Count || x.Count == 0)
                return 0;

            double meanX = x.Average();
            double meanY = y.Average();

            double sumXY = 0, sumX2 = 0, sumY2 = 0;

            for (int i = 0; i < x.Count; i++)
            {
                double dx = x[i] - meanX;
                double dy = y[i] - meanY;
                sumXY += dx * dy;
                sumX2 += dx * dx;
                sumY2 += dy * dy;
            }

            if (sumX2 == 0 || sumY2 == 0)
                return 0;

            return sumXY / Math.Sqrt(sumX2 * sumY2);
        }

        static void SaveResultsToCsv(List<AlgorithmMetrics> results, string filename)
        {
            using (var writer = new StreamWriter(filename, false, Encoding.UTF8))
            {
                writer.WriteLine("TotalPoints,HullSize,ExecutionTimeMs,Iterations");
                foreach (var r in results)
                {
                    writer.WriteLine($"{r.TotalPoints},{r.HullSize},{r.ExecutionTimeMs},{r.Iterations}");
                }
            }
        }

        static void SaveHullToFile(List<Point> hull, string filename)
        {
            using (var writer = new StreamWriter(filename))
            {
                writer.WriteLine($"# Выпуклая оболочка содержит {hull.Count} точек");
                writer.WriteLine("# X\tY");
                foreach (var p in hull)
                {
                    writer.WriteLine($"{p.X}\t{p.Y}");
                }
            }
        }
    }
}