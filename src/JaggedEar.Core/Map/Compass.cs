using System;

namespace JaggedEar.Core.Map
{
    /// <summary>
    /// Bearings rounded to the eight points of a compass, numbered clockwise from north. The way back is
    /// always exactly the opposite point: a bearing and its reverse are rounded as one, so a tie on a
    /// boundary cannot fall differently each way.
    /// </summary>
    public static class Compass
    {
        private static readonly string[] Names = { "n", "ne", "e", "se", "s", "sw", "w", "nw" };

        /// <summary>The nearest point to the way (dx, dy), y counted northwards.</summary>
        public static int Point(double dx, double dy)
        {
            if (dx < 0 || (dx == 0 && dy < 0)) return (Point(-dx, -dy) + 4) % 8;
            double angle = Math.Atan2(dx, dy) * 180.0 / Math.PI;
            return (int)Math.Floor(angle / 45.0 + 0.5) % 8;
        }

        /// <summary>The point's short name, for the strings table.</summary>
        public static string Name(int point) => Names[point];
    }
}
