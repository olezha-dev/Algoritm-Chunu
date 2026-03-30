using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ConvexHullChan
{
    public class TestDataGenerator
    {
        private static Random _random = new Random();

        public static void GenerateTestData(string directory, int count, int minPoints, int maxPoints)
        {
            Directory.CreateDirectory(directory);

            for (int i = 0; i < count; i++)
            {
                int pointCount = _random.Next(minPoints, maxPoints + 1);
                var points = GenerateRandomPoints(pointCount);
                string filename = Path.Combine(directory, $"test_{i + 1}_{pointCount}.txt");
                SavePointsToFile(points, filename);
            }
        }

        public static List<Point> GenerateRandomPoints(int count)
        {
            var points = new List<Point>();


            int distributionType = _random.Next(4);

            switch (distributionType)
            {
                case 0:
                    for (int i = 0; i < count; i++)
                    {
                        points.Add(new Point(_random.NextDouble() * 1000, _random.NextDouble() * 1000));
                    }
                    break;

                case 1:
                    double centerX = 500, centerY = 500;
                    for (int i = 0; i < count; i++)
                    {
                        double x = NormalDistribution(centerX, 100);
                        double y = NormalDistribution(centerY, 100);
                        points.Add(new Point(x, y));
                    }
                    break;

                case 2: 
                    double radius = 400;
                    for (int i = 0; i < count; i++)
                    {
                        double angle = _random.NextDouble() * 2 * Math.PI;
                        double r = radius * Math.Sqrt(_random.NextDouble());
                        double x = 500 + r * Math.Cos(angle);
                        double y = 500 + r * Math.Sin(angle);
                        points.Add(new Point(x, y));
                    }
                    break;

                case 3: 
                    for (int i = 0; i < count; i++)
                    {
                        if (i < count * 0.9) 
                        {
                            points.Add(new Point(_random.NextDouble() * 600 + 200, _random.NextDouble() * 600 + 200));
                        }
                        else 
                        {
                            int corner = _random.Next(4);
                            double x = corner < 2 ? 0 : 1000;
                            double y = corner % 2 == 0 ? 0 : 1000;
                            points.Add(new Point(x + _random.NextDouble() * 50, y + _random.NextDouble() * 50));
                        }
                    }
                    break;
            }

            return points;
        }

        private static double NormalDistribution(double mean, double stdDev)
        {
            double u1 = 1.0 - _random.NextDouble();
            double u2 = 1.0 - _random.NextDouble();
            double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
            return mean + stdDev * randStdNormal;
        }

        public static void SavePointsToFile(List<Point> points, string filename)
        {
            using (var writer = new StreamWriter(filename))
            {
                writer.WriteLine(points.Count);
                foreach (var p in points)
                {
                    writer.WriteLine($"{p.X} {p.Y}");
                }
            }
        }

        public static List<Point> LoadPointsFromFile(string filename)
        {
            var points = new List<Point>();

            using (var reader = new StreamReader(filename))
            {
                string line = reader.ReadLine();
                if (line == null) return points;

                int count = int.Parse(line);

                for (int i = 0; i < count; i++)
                {
                    line = reader.ReadLine();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                    {
                        double x = double.Parse(parts[0]);
                        double y = double.Parse(parts[1]);
                        points.Add(new Point(x, y));
                    }
                }
            }

            return points;
        }
    }
}
