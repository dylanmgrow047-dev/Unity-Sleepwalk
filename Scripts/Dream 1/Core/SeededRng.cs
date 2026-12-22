using System.Collections.Generic;

namespace Sleepwalk.Dream
{
    /// <summary>
    /// The original game's seeded random numbers (a Lehmer generator). Same seed = same castle, forever.
    /// Do NOT change the maths: the castle generator relies on it giving exactly the same sequence as the web version.
    /// </summary>
    public sealed class SeededRng
    {
        long s;

        public SeededRng(long seed)
        {
            s = seed % 2147483647L;
            if (s <= 0) s += 2147483646L;
        }

        /// <summary>A number from 0 (inclusive) to 1 (inclusive).</summary>
        public double Next()
        {
            s = (s * 16807L) % 2147483647L;
            return (s - 1) / 2147483646.0;
        }

        public int Int(int min, int max)
        {
            return (int)System.Math.Floor(Next() * (max - min + 1)) + min;
        }

        /// <summary>Returns a shuffled COPY (the original list is untouched).</summary>
        public List<T> Shuffle<T>(IList<T> source)
        {
            List<T> output = new List<T>(source);
            for (int i = output.Count - 1; i > 0; i--)
            {
                int j = (int)System.Math.Floor(Next() * (i + 1));
                T tmp = output[i];
                output[i] = output[j];
                output[j] = tmp;
            }
            return output;
        }
    }
}
