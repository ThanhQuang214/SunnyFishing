using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Các phần của màn đang chơi, LevelSession dựng lúc sinh màn rồi truyền cho component cần (không Find).</summary>
    public class LevelContext
    {
        public GameObject Level;
        public Board Board;
        public Current Current;
        public Boat Boat;
        public BucketSpawner Spawner;
        public WinCondition WinCondition;
        public SupplyCounter Supply;

        /// <summary>Cộng vào seed sinh xô (bot test đảo seed); 0 khi chơi thật.</summary>
        public int SeedOffset;
    }
}
