using System;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Xu, mạng, kho booster (GAME_DESIGN luật 12), lưu trong SaveData qua ProgressStore.
    /// ProgressStore tắt (test) → Wallet không giới hạn: luôn còn mạng, booster không trừ lượt.
    /// OnWon / OnLevelStarted nối từ GameEventListener (EV_LevelWon / Started); LoseView gọi Revive / PayRestart; nút + gọi AddFreeCoins.</summary>
    public class Wallet : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private ProgressStore _progress;
        [SerializeField] private GameConfig _config;
        [Tooltip("Booster ẩn của nút Tiếp tục trên bảng thua (ReviveBooster trên PF_Systems/Boosters).")]
        [SerializeField] private Booster _revive;

        private bool _lifeTaken;

        /// <summary>Xu, mạng hoặc lượt booster đổi.</summary>
        public event Action Changed;

        /// <summary>Hết lượt booster `i` mà vẫn bấm → UI mở bảng mua.</summary>
        public event Action<int> BoosterShopRequested;

        public bool Active => isActiveAndEnabled && _progress != null && _progress.isActiveAndEnabled;
        public int Coins => Active ? Data.Coins : 0;
        public int MaxLives => _config.MaxLives;
        public int LifePrice => _config.LifePrice;

        public int Lives
        {
            get
            {
                if (!Active) return _config.MaxLives;
                Regen();
                return Data.Lives;
            }
        }

        public bool HasLife => Lives > 0;
        public int RevivePrice => _config.RevivePrice;

        /// <summary>Chơi lại lần này sẽ mất 1 mạng (mỗi lượt vào màn mất tối đa 1) — bảng thua hiện tim xám "-1".</summary>
        public bool RestartCostsLife => Active && InCatalog && !_lifeTaken;

        /// <summary>Lúc này "Tiếp tục" có xô cá nào để lấp không.</summary>
        public bool CanRevive => _revive != null && _revive.HasTarget();
        public bool LivesFull => Lives >= _config.MaxLives;

        /// <summary>Còn bao lâu tới mạng kế tiếp; đầy mạng = 0.</summary>
        public TimeSpan NextLifeIn
        {
            get
            {
                if (LivesFull) return TimeSpan.Zero;
                var left = new DateTime(Data.LifeClock, DateTimeKind.Utc) + _config.LifeRegen - DateTime.UtcNow;
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        private void OnEnable()
        {
            if (_session != null) _session.BoosterUsed += Consume;
        }

        private void OnDisable()
        {
            if (_session != null) _session.BoosterUsed -= Consume;
        }

        // Đọc lười, khởi tạo lần đầu (bản lưu cũ chưa có ví).
        private SaveData Data
        {
            get
            {
                var d = _progress.Data;
                if (d.WalletStarted) return d;
                d.WalletStarted = true;
                d.Lives = _config.MaxLives;
                d.LifeClock = DateTime.UtcNow.Ticks;
                return d;
            }
        }

        public void AddFreeCoins() => AddCoins(_config.FreeCoins);

        public void AddCoins(int amount)
        {
            if (!Active || amount <= 0) return;
            Data.Coins = Mathf.Min(Data.Coins + amount, _config.MaxCoins);
            Save();
        }

        public bool CanAfford(int price) => !Active || Data.Coins >= price;

        // ---- Sự kiện màn (chỉ màn trong catalog; Index −1 = chơi thử / công cụ) ----

        public void OnLevelStarted()
        {
            _lifeTaken = false;
            if (_revive != null) _revive.Init(_session.Context);
        }

        public void OnWon()
        {
            if (InCatalog) AddCoins(_config.WinCoins);
        }

        /// <summary>Thua rồi chọn "Chơi lại" → mất 1 mạng (thua không trừ ngay; "Tiếp tục" thì không mất).</summary>
        public void PayRestart()
        {
            if (!RestartCostsLife) return;
            _lifeTaken = true;
            if (LivesFull) Data.LifeClock = DateTime.UtcNow.Ticks; // đồng hồ hồi chạy từ lúc mất mạng đầu tiên
            Data.Lives = Mathf.Max(0, Lives - 1);
            Save();
        }

        /// <summary>"Tiếp tục" khi thua: trả xu, lấp đầy các xô cá trên tàu (ReviveBooster), không mất mạng.</summary>
        public bool Revive()
        {
            if (!CanAfford(RevivePrice) || _revive == null || !_session.UseSpecial(_revive)) return false;
            if (Active) Spend(RevivePrice);
            if (Active) Save();
            return true;
        }

        public bool BuyLife()
        {
            if (!Active || LivesFull || !Spend(_config.LifePrice)) return false;
            Data.Lives++;
            Save();
            return true;
        }

        // ---- Kho booster ----

        /// <summary>Số lượt còn của booster `i`; Wallet không chạy = không giới hạn (−1).</summary>
        public int Stock(int i)
        {
            if (!Active) return -1;
            var stock = Data.BoosterStock;
            while (stock.Count <= i) stock.Add(_session.BoosterAt(stock.Count).StartStock);
            return stock[i];
        }

        public int PriceOf(int i) => _session.BoosterAt(i).Price;

        /// <summary>Nút booster trên khay: còn lượt (hoặc đang chọn → huỷ) thì chọn như cũ; hết lượt thì mở bảng mua.</summary>
        public void TapBooster(int i)
        {
            if (Stock(i) != 0 || _session.ActiveBooster == i) _session.SelectBooster(i);
            else BoosterShopRequested?.Invoke(i);
        }

        public bool BuyBooster(int i)
        {
            if (!Active || !Spend(PriceOf(i))) return false;
            Data.BoosterStock[i] = Stock(i) + 1;
            Save();
            return true;
        }

        private void Consume(int i)
        {
            if (Stock(i) <= 0) return;
            Data.BoosterStock[i]--;
            Save();
        }

        private bool InCatalog => _session != null && _session.LevelIndex >= 0;

        private bool Spend(int price)
        {
            if (Data.Coins < price) return false;
            Data.Coins -= price;
            return true;
        }

        // Cộng mạng theo thời gian đã trôi (cả lúc tắt game); mốc đồng hồ dời đúng số lần hồi.
        private void Regen()
        {
            var d = Data;
            if (d.Lives >= _config.MaxLives) return;
            long step = _config.LifeRegen.Ticks;
            long passed = DateTime.UtcNow.Ticks - d.LifeClock;
            if (passed < step) return;
            int gained = (int)Math.Min(passed / step, _config.MaxLives - d.Lives);
            d.Lives += gained;
            d.LifeClock += gained * step;
            Save();
        }

        private void Save()
        {
            _progress.Write();
            Changed?.Invoke();
        }
    }
}
