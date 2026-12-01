using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Tiến độ người chơi, ghi JSON vào PlayerPrefs qua ProgressStore.</summary>
    [Serializable]
    public class SaveData
    {
        [Tooltip("Sao cao nhất theo chỉ số màn trong LevelCatalog; 0 = chưa qua.")]
        [SerializeField] private List<int> _stars = new List<int>();

        [Tooltip("Mã thẻ hướng dẫn đã xem (LevelData.Tutorials).")]
        [SerializeField] private List<string> _seenTutorials = new List<string>();

        [Header("Xu, mạng, kho booster (GAME_DESIGN luật 12)")]
        [Tooltip("Sai = chưa khởi tạo (bản lưu cũ / lần đầu): Wallet đặt đầy mạng + lượt booster ban đầu.")]
        [SerializeField] private bool _walletStarted;
        [SerializeField] private int _coins;
        [SerializeField] private int _lives;
        [Tooltip("Mốc đếm hồi mạng (DateTime.UtcNow.Ticks): mạng kế tiếp hồi lúc mốc + thời gian hồi.")]
        [SerializeField] private long _lifeClock;
        [Tooltip("Số lượt còn của từng booster theo thứ tự trên khay.")]
        [SerializeField] private List<int> _boosterStock = new List<int>();

        public List<int> Stars => _stars;
        public List<string> SeenTutorials => _seenTutorials;
        public bool WalletStarted { get => _walletStarted; set => _walletStarted = value; }
        public int Coins { get => _coins; set => _coins = value; }
        public int Lives { get => _lives; set => _lives = value; }
        public long LifeClock { get => _lifeClock; set => _lifeClock = value; }
        public List<int> BoosterStock => _boosterStock;
    }
}
