using System;
using MistForest.Core.Consts;

namespace MistForest.Core.Utils
{
    public struct GameRandom
    {
        private ulong _state;
        private readonly ulong _increment;

        private GameRandom(ulong state, ulong increment)
        {
            _state = state;
            _increment = increment;
        }

        public static GameRandom? New(ulong seed)
        {
            if (seed == 0)
            {
                seed = GameConsts.DefaultSeed;
            }
            const ulong sequence = 0xda3e39cb94b95bdbUL;
            ulong increment = (sequence << 1) | 1;
            ulong state = 0;
            GameRandom result = new(state, increment);
            _ = result.NextUIntWithoutRange();
            result._state += seed;
            _ = result.NextUIntWithoutRange();
            return result;
        }

        private uint NextUIntWithoutRange()
        {
            ulong old = _state;
            _state = old * 6364136223846793005UL + _increment;

            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorShifted >> rot) | (xorShifted << ((-rot) & 31));
        }

        public int? NextInt(Range range)
        {
            int min = range.Start.Value;
            int max = range.End.Value;
            if (min >= max)
                return null;
            long len = (long)max - min;
            if (len == 1)
            {
                return min;
            }

            ulong ulen = (ulong)len;
            ulong threshold = ((1UL << 32) - ulen) % ulen;

            while (true)
            {
                uint value = NextUIntWithoutRange();
                if (value >= threshold)
                {
                    return (int)((long)(value % ulen) + min);
                }
            }
        }
    }
}
