using System.Collections.Generic;

namespace RotK.Engine
{
    /// <summary>SplitMix64. Its whole state is one number, so a saved game continues the same random sequence.</summary>
    public sealed class Rng
    {
        public ulong State { get; set; }

        public Rng(ulong seed) { State = seed; }

        public ulong NextUInt64()
        {
            ulong z = (State += 0x9E3779B97F4A7C15UL);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>Uniform integer in [minInclusive, maxExclusive).</summary>
        public int Next(int minInclusive, int maxExclusive)
        {
            ulong range = (ulong)(maxExclusive - minInclusive);
            ulong limit = ulong.MaxValue - ulong.MaxValue % range;
            ulong v;
            do { v = NextUInt64(); } while (v >= limit);
            return minInclusive + (int)(v % range);
        }

        public int RollDie() => Next(1, 7);

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Next(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
