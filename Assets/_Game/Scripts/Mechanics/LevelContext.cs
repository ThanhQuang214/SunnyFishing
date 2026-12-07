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
        public ComboCounter Combo;
        public FishQueue Queue;

        /// <summary>Cộng vào seed sinh xô (bot test đảo seed); 0 khi chơi thật.</summary>
        public int SeedOffset;

        /// <summary>Số cá chưa lên xô: trên lưới + trong giỏ (trên tàu lẫn hàng chờ). Thắng khi về 0; HUD hiển thị.</summary>
        public int CountFishLeft()
        {
            int n = Board.CountFishOnBoard();
            for (int s = 0; s < Boat.SlotCount; s++)
            {
                var b = Boat.Get(s);
                if (b != null) n += b.FishLeft;
            }
            n += Queue.FishCount;
            foreach (var q in Spawner.Queue)
                n += q.FishLeft;
            return n;
        }
    }
}
