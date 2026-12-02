// ============================================================
// SeededRng.cs -- Deterministic Mulberry32 PRNG (double precision)
// Fixes v0.08 float32 rounding bug where Next() could return 1.0f.
// ============================================================
using System;

namespace ElementCorridor.Domain
{
    public sealed class SeededRng
    {
        private uint _state;

        public uint State
        {
            get { return _state; }
        }

        public SeededRng(uint seed)
        {
            _state = seed == 0u ? 0x9E3779B9u : seed;
        }

        public SeededRng Clone()
        {
            var copy = new SeededRng(1u);
            copy._state = _state;
            return copy;
        }

        public void RestoreState(uint state)
        {
            _state = state;
        }

        /// <summary>Returns double strictly in [0.0, 1.0).</summary>
        public double NextDouble()
        {
            _state = unchecked(_state + 0x6D2B79F5u);
            uint t = unchecked((_state ^ (_state >> 15)) * (1u | _state));
            t = unchecked((t + ((t ^ (t >> 7)) * (61u | t))) ^ t);
            uint r = t ^ (t >> 14);
            return r / 4294967296.0;
        }

        /// <summary>Returns int strictly in [minInclusive, maxExclusive).</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            int offset = (int)(NextDouble() * (maxExclusive - minInclusive));
            if (offset >= maxExclusive - minInclusive) offset = maxExclusive - minInclusive - 1;
            return minInclusive + offset;
        }

        public float FloatRange(float minInclusive, float maxInclusive)
        {
            return (float)(minInclusive + NextDouble() * (maxInclusive - minInclusive));
        }
    }
}
