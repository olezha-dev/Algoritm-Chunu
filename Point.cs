using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace ConvexHullChan
{
    public class Point
    {
        public double X { get; set; }
        public double Y { get; set; }

        public Point(double x, double y)
        {
            X = x;
            Y = y;
        }

        public static double Cross(Point o, Point a, Point b)
        {
            return (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
        }

        public static double Distance(Point a, Point b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        public override bool Equals(object obj)
        {
            if (obj is Point other)
                return Math.Abs(X - other.X) < 1e-9 && Math.Abs(Y - other.Y) < 1e-9;
            return false;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y);
        }

        public override string ToString()
        {
            return $"({X:F2}, {Y:F2})";
        }
    }

    public class AlgorithmMetrics
    {
        public long ExecutionTimeMs { get; set; }
        public long Iterations { get; set; }
        public int HullSize { get; set; }
        public int TotalPoints { get; set; }

        public override string ToString()
        {
            return $"Points: {TotalPoints}, Hull size: {HullSize}, Time: {ExecutionTimeMs} ms, Iterations: {Iterations}";
        }
    }

    public class ChanConvexHull
    {
        private static int _iterations;

        public static List<Point> ConvexHull(List<Point> points, out AlgorithmMetrics metrics)
        {
            metrics = new AlgorithmMetrics();
            metrics.TotalPoints = points.Count;

            var stopwatch = Stopwatch.StartNew();

            var result = ConvexHullInternal(points);

            stopwatch.Stop();
            metrics.ExecutionTimeMs = stopwatch.ElapsedMilliseconds;
            metrics.Iterations = _iterations;
            metrics.HullSize = result.Count;

            return result;
        }

        private static List<Point> ConvexHullInternal(List<Point> points)
        {
            if (points == null || points.Count <= 1)
                return points ?? new List<Point>();
            points = points.Distinct().ToList();
            if (points.Count <= 1)
                return points;

            _iterations = 0;
            Point start = points.OrderBy(p => p.Y).ThenBy(p => p.X).First();

            int n = points.Count;
            int h = 1;
            List<Point> result = null;

            while (h < n)
            {
                _iterations++;
                int m = Math.Min(n, h * h);
                var groups = new List<List<Point>>();
                for (int i = 0; i < points.Count; i += m)
                {
                    groups.Add(points.Skip(i).Take(m).ToList());
                }

                var partialHulls = new List<List<Point>>();
                foreach (var group in groups)
                {
                    if (group.Count >= 3)
                        partialHulls.Add(GrahamScan(group));
                    else
                        partialHulls.Add(new List<Point>(group));
                }
                var hull = JarvisMarchWithPartialHulls(points, partialHulls, start);

                if (hull.Count > 1)
                {
                    bool isFull = true;
                    for (int i = 0; i < hull.Count - 1; i++)
                    {
                        if (!IsLeftTurn(hull[i], hull[i + 1], start))
                        {
                            isFull = false;
                            break;
                        }
                    }

                    if (isFull && hull.Count <= h)
                    {
                        result = hull;
                        break;
                    }
                }

                h = Math.Min(n, h * 2);
            }

            return result ?? GrahamScan(points);
        }

        private static List<Point> JarvisMarchWithPartialHulls(List<Point> allPoints, List<List<Point>> partialHulls, Point start)
        {
            var result = new List<Point>();
            var current = start;
            result.Add(current);

            while (true)
            {
                Point next = null;
                foreach (var hull in partialHulls)
                {
                    if (hull.Count == 0) continue;
                    var candidate = FindBestPointInHull(hull, current);
                    if (candidate != null)
                    {
                        if (next == null || ComparePoints(current, next, candidate) > 0)
                        {
                            next = candidate;
                        }
                    }
                }
                foreach (var p in allPoints)
                {
                    if (p.Equals(current)) continue;
                    if (next == null || ComparePoints(current, next, p) > 0)
                    {
                        next = p;
                    }
                }

                if (next == null || next.Equals(start))
                    break;

                result.Add(next);
                current = next;
            }

            return result;
        }

        private static int ComparePoints(Point current, Point a, Point b)
        {
            double cross = Point.Cross(current, a, b);
            if (Math.Abs(cross) > 1e-9)
                return cross > 0 ? 1 : -1;
            double distA = Point.Distance(current, a);
            double distB = Point.Distance(current, b);
            return distB.CompareTo(distA);
        }

        private static Point FindBestPointInHull(List<Point> hull, Point current)
        {
            if (hull.Count == 0) return null;
            if (hull.Count == 1) return hull[0];
            int left = 0, right = hull.Count - 1;

            while (left <= right)
            {
                int mid = (left + right) / 2;
                int prev = (mid - 1 + hull.Count) % hull.Count;
                int next = (mid + 1) % hull.Count;

                double crossPrev = Point.Cross(current, hull[prev], hull[mid]);
                double crossNext = Point.Cross(current, hull[mid], hull[next]);

                if (crossPrev <= 0 && crossNext <= 0)
                    return hull[mid];

                if (crossPrev > 0)
                    right = mid - 1;
                else
                    left = mid + 1;
            }

            return hull[left % hull.Count];
        }

        private static List<Point> GrahamScan(List<Point> points)
        {
            if (points.Count <= 1) return points;
            var start = points.OrderBy(p => p.Y).ThenBy(p => p.X).First();
            var sorted = points.OrderBy(p => p, new PolarAngleComparer(start)).ToList();

            var stack = new Stack<Point>();
            stack.Push(sorted[0]);
            stack.Push(sorted[1]);

            for (int i = 2; i < sorted.Count; i++)
            {
                Point p = sorted[i];
                while (stack.Count >= 2)
                {
                    Point a = stack.ElementAt(1);
                    Point b = stack.Peek();
                    if (Point.Cross(a, b, p) > 0)
                        break;
                    stack.Pop();
                }
                stack.Push(p);
            }

            return stack.ToList();
        }

        private class PolarAngleComparer : IComparer<Point>
        {
            private Point _start;

            public PolarAngleComparer(Point start)
            {
                _start = start;
            }

            public int Compare(Point a, Point b)
            {
                double cross = Point.Cross(_start, a, b);
                if (Math.Abs(cross) < 1e-9)
                    return Point.Distance(_start, a).CompareTo(Point.Distance(_start, b));
                return cross > 0 ? -1 : 1;
            }
        }

        private static bool IsLeftTurn(Point a, Point b, Point c)
        {
            return Point.Cross(a, b, c) > 0;
        }
    }
}