namespace SunnyFishing
{
    /// <summary>RNG có seed (mulberry32, như bản web). Trạng thái là một số nên hoàn tác giữ nguyên chuỗi số.</summary>
    public class SeededRandom
    {
        public uint State { get; set; }

        public SeededRandom(int seed) => State = (uint)((ulong)seed * 2654435761UL);

        /// <summary>Số thực trong [0, 1).</summary>
        public double Next()
        {
            unchecked
            {
                State += 0x6D2B79F5;
                uint t = State;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        /// <summary>Số nguyên trong [min, max] (gồm cả hai đầu).</summary>
        public int Range(int min, int max) => min + (int)System.Math.Floor(Next() * (max - min + 1));
    }
}
