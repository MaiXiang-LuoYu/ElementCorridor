// ============================================================
// Rng.cs —— 确定性随机数（mulberry32），对应 HTML 版 mulberry
// 保证同一 seed 出同样的牌与敌人浮动，便于复现与测试。
// ============================================================
namespace ElementCorridor
{
    public sealed class Rng
    {
        uint _a;

        public Rng(uint seed)
        {
            _a = seed;
        }

        /// <summary>返回 [0,1) 的浮点数。</summary>
        public float Next()
        {
            _a = unchecked(_a + 0x6D2B79F5u);
            uint t = unchecked((_a ^ (_a >> 15)) * (1u | _a));
            t = unchecked((t + ((t ^ (t >> 7)) * (61u | t))) ^ t);
            return (t ^ (t >> 14)) / 4294967296f;
        }

        /// <summary>[min, max) 整数。</summary>
        public int Range(int min, int max)
        {
            return min + (int)(Next() * (max - min));
        }

        /// <summary>[min, max] 闭区间整数。</summary>
        public int RangeInclusive(int min, int max)
        {
            return min + (int)(Next() * (max - min + 1));
        }

        /// <summary>随机浮动 [lo, hi]，如 0.9~1.1。</summary>
        public float FloatRange(float lo, float hi)
        {
            return lo + Next() * (hi - lo);
        }
    }
}
