using System;

namespace PegasusMod
{
    // Coat colours adapted from Procedural Horse Coats by 9-7-8 (https://github.com/9-7-8/Procedural-Horse-Coats), used with
    // permission: BodyNoise, BayCoat, PigmentField (the dilution), GreyCoat and WhitePattern, rewritten in C# for this pegasus.
    // None of its artwork is used: the pigment colours come from Pigment() below instead of its chart.
    // Nothing here uses Unity, so tools/coat_preview can make coats without the game.

    /// <summary>Noise worked out from a place on the body, so patterns cross the texture's seams without a join.</summary>
    internal static class BodyNoise
    {
        static double Hash(long seed, int x, int y, int z, int salt)
        {
            unchecked
            {
                ulong h = (ulong)seed;
                h = (h ^ ((ulong)(long)x * 0x9E3779B97F4A7C15UL)) * 0xBF58476D1CE4E5B9UL;
                h = (h ^ ((ulong)(long)y * 0xC2B2AE3D27D4EB4FUL)) * 0x94D049BB133111EBUL;
                h = (h ^ ((ulong)(long)z * 0x165667B19E3779F9UL)) * 0xD6E8FEB86659FD93UL;
                h = (h ^ ((ulong)(long)salt * 0x27D4EB2F165667C5UL)) * 0x9E3779B97F4A7C15UL;
                h ^= h >> 31;
                return (h >> 11) / (double)(1L << 53);
            }
        }

        static int Floor(double v) { int i = (int)v; return v < i ? i - 1 : i; }
        static double Smooth(double t) => t * t * (3 - 2 * t);
        static double Lerp(double a, double b, double t) => a + (b - a) * t;

        /// <summary>Smooth noise from 0 to 1, one lump per unit.</summary>
        internal static double Value(long seed, double x, double y, double z)
        {
            int a = Floor(x), b = Floor(y), c = Floor(z);
            double fx = Smooth(x - a), fy = Smooth(y - b), fz = Smooth(z - c);
            double Row(int j, int k) => Lerp(Hash(seed, a, b + j, c + k, 0), Hash(seed, a + 1, b + j, c + k, 0), fx);
            return Lerp(Lerp(Row(0, 0), Row(1, 0), fy), Lerp(Row(0, 1), Row(1, 1), fy), fz);
        }

        /// <summary>How far it is to the nearest point of an uneven grid: 0 at a point, about 1 in the gaps. Also a number (0 to 1)
        /// that belongs to that point. Round cells with a web between them, like dapples.</summary>
        internal static double Cell(long seed, double x, double y, double z, out double pick)
        {
            int a = Floor(x), b = Floor(y), c = Floor(z), bx = a, by = b, bz = c;
            double best = double.MaxValue;
            for (int i = a - 1; i <= a + 1; i++)
                for (int j = b - 1; j <= b + 1; j++)
                    for (int k = c - 1; k <= c + 1; k++)
                    {
                        double px = i + Hash(seed, i, j, k, 1) - x, py = j + Hash(seed, i, j, k, 2) - y, pz = k + Hash(seed, i, j, k, 3) - z;
                        double d = px * px + py * py + pz * pz;
                        if (d < best) { best = d; bx = i; by = j; bz = k; }
                    }
            pick = Hash(seed, bx, by, bz, 11);
            return Math.Min(1, Math.Sqrt(best) / 0.9);
        }
    }
}
