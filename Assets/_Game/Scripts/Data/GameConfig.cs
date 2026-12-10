using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Số liệu chung của game: thời gian animation, trợ giúp, ngưỡng sao, kích thước.</summary>
    [CreateAssetMenu(menuName = "SunnyFishing/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Thời gian (giây)")]
        [Tooltip("Thời gian bơi tối đa tới mép khung (cá xa mép bơi nhanh hơn để không quá thời gian này).")]
        [SerializeField, Min(0f)] private float _swimTime = 0.4f;

        [Tooltip("Cá lặn nhẹ rồi bật lên.")]
        [SerializeField, Min(0f)] private float _diveTime = 0.12f;

        [Tooltip("Cá bay vòng từ mặt biển lên xô.")]
        [SerializeField, Min(0f)] private float _flyTime = 0.45f;

        [Tooltip("Xô đầy: nảy, toả sao, bay đi.")]
        [SerializeField, Min(0f)] private float _bucketFullTime = 0.5f;

        [Tooltip("Cá bay từ mặt biển tới ô đợi (cũng là chặng đầu khi cá bay qua ô đợi lên xô).")]
        [SerializeField, Min(0f)] private float _slotFlyTime = 0.3f;

        [Tooltip("Cá bay từ ô đợi lên xô (chặng sau khi cá bay qua ô đợi, hoặc cá rời ô đợi khi có xô cùng màu).")]
        [SerializeField, Min(0f)] private float _slotHopTime = 0.3f;

        [Tooltip("Ô đợi mới hiện ra (Tiếp tục) phồng lên, và nhịp nảy của số khi ô đầy.")]
        [SerializeField, Min(0f)] private float _slotPopTime = 0.35f;

        [Tooltip("Xô mới trượt từ cửa vào cạnh đuôi tàu lên chỗ trên tàu.")]
        [SerializeField, Min(0f)] private float _bucketArriveTime = 0.35f;

        [Tooltip("Vật cản trúng/vỡ trễ sau lúc chạm, để khớp lúc xô hiện \"Đầy!\" (cá cuối rơi vào). Luật vẫn trừ đếm ngay.")]
        [SerializeField, Min(0f)] private float _obstacleHitDelay = 0.8f;

        [Tooltip("Từ lúc thắng tới khi hiện bảng thắng.")]
        [SerializeField, Min(0f)] private float _winDelay = 3.8f;

        [Header("Đường bơi tới mép khung")]
        [Tooltip("Mỗi cá chờ ngẫu nhiên 0 → số này (giây) rồi mới bơi, để cả đàn không xuất phát cùng lúc.")]
        [SerializeField, Min(0f)] private float _swimStartJitter = 0.15f;

        [Tooltip("Tốc độ bơi (ô/giây).")]
        [SerializeField, Min(0.1f)] private float _swimSpeed = 24f;

        [Tooltip("Biên độ uốn lượn sang ngang (ô).")]
        [SerializeField, Min(0f)] private float _swimWaveAmplitude = 0.22f;

        [Tooltip("Chiều dài một nhịp uốn dọc hướng bơi (ô).")]
        [SerializeField, Min(0.1f)] private float _swimWaveLength = 3f;

        [Tooltip("Độ sâu chìm khi bơi qua ô còn vật (m).")]
        [SerializeField, Min(0f)] private float _swimSinkDepth = 0.8f;

        [Tooltip("Thời gian chìm xuống / trồi lên (giây).")]
        [SerializeField, Min(0f)] private float _swimSinkTime = 0.06f;

        [Header("Đường bay")]
        [Tooltip("Độ cao theo tiến độ bay (0→1).")]
        [SerializeField] private AnimationCurve _flyHeight = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));

        [Tooltip("Tỉ lệ thu nhỏ theo tiến độ bay (0→1).")]
        [SerializeField] private AnimationCurve _flyScale = AnimationCurve.Linear(0f, 1f, 1f, 0.5f);

        [Tooltip("Độ cao đỉnh đường bay (m).")]
        [SerializeField, Min(0f)] private float _flyPeak = 2f;

        [Header("Trợ giúp mỗi màn")]
        [SerializeField, Min(0)] private int _undoCount = 5;

        [Header("Sao (theo số lần hoàn tác đã dùng)")]
        [Tooltip("Dùng ≤ số này → 3 sao.")]
        [SerializeField, Min(0)] private int _threeStarMaxUndo = 1;

        [Tooltip("Dùng ≤ số này → 2 sao; nhiều hơn → 1 sao.")]
        [SerializeField, Min(0)] private int _twoStarMaxUndo = 3;

        [Header("Xu, mạng (GAME_DESIGN luật 12; giá booster đặt trên từng Booster)")]
        [Tooltip("Xu nhận mỗi lần thắng một màn.")]
        [SerializeField, Min(0)] private int _winCoins = 50;

        [Tooltip("Xu cộng khi bấm nút + (tạm, chưa có cửa hàng).")]
        [SerializeField, Min(0)] private int _freeCoins = 100;

        [Tooltip("Số xu tối đa (HUD đủ chỗ cho 5 chữ số).")]
        [SerializeField, Min(1)] private int _maxCoins = 99999;

        [SerializeField, Min(1)] private int _maxLives = 5;

        [Tooltip("Thời gian hồi một mạng (phút).")]
        [SerializeField, Min(0.01f)] private float _lifeRegenMinutes = 30f;

        [Tooltip("Giá một mạng (xu).")]
        [SerializeField, Min(0)] private int _lifePrice = 300;

        [Tooltip("Giá \"Tiếp tục\" khi thua: lấp đầy các xô cá trên tàu, không mất mạng (xu).")]
        [SerializeField, Min(0)] private int _revivePrice = 500;

        [Header("Độ khó theo số màn (GAME_DESIGN luật 14; 0 = tắt)")]
        [SerializeField, Min(0)] private int _hardEvery = 5;
        [SerializeField, Min(0)] private int _superHardEvery = 20;

        [Header("Thiết bị")]
        [Tooltip("Khung hình mục tiêu (Application.targetFrameRate). Android mặc định 30 nếu không đặt.")]
        [SerializeField, Range(30, 120)] private int _targetFrameRate = 60;

        [Header("Kiểm thử")]
        [Tooltip("Bỏ mọi animation: View đặt trạng thái cuối ngay (test, bot).")]
        [SerializeField] private bool _instantMode;

        [System.NonSerialized] private bool _instantRuntime;

        [Header("Kích thước")]
        [Tooltip("Độ cao cá trên mặt nước (m).")]
        [SerializeField] private float _fishHeight = 0.25f;

        public float SwimTime => _swimTime;
        public float SwimStartJitter => _swimStartJitter;
        public float SwimSpeed => _swimSpeed;
        public float SwimWaveAmplitude => _swimWaveAmplitude;
        public float SwimWaveLength => _swimWaveLength;
        public float SwimSinkDepth => _swimSinkDepth;
        public float SwimSinkTime => _swimSinkTime;
        public float DiveTime => _diveTime;
        public float FlyTime => _flyTime;
        public float SlotFlyTime => _slotFlyTime;
        public float SlotHopTime => _slotHopTime;
        public float SlotPopTime => _slotPopTime;
        public float BucketFullTime => _bucketFullTime;
        public float BucketArriveTime => _bucketArriveTime;
        public float ObstacleHitDelay => _obstacleHitDelay;
        /// <summary>Từ lúc chạm tới khi cá rơi vào xô, lâu nhất (bơi tối đa + lặn + bay).</summary>
        public float FishArriveTime => _swimStartJitter + _swimTime + _diveTime + Mathf.Max(_flyTime, _slotFlyTime + _slotHopTime);
        public float WinDelay => _winDelay;
        public AnimationCurve FlyHeight => _flyHeight;
        public AnimationCurve FlyScale => _flyScale;
        public float FlyPeak => _flyPeak;
        public int UndoCount => _undoCount;
        public int ThreeStarMaxUndo => _threeStarMaxUndo;
        public int TwoStarMaxUndo => _twoStarMaxUndo;
        public float FishHeight => _fishHeight;
        public int TargetFrameRate => _targetFrameRate;
        public int WinCoins => _winCoins;
        public int FreeCoins => _freeCoins;
        public int MaxCoins => _maxCoins;
        public int HardEvery => _hardEvery;
        public int SuperHardEvery => _superHardEvery;
        public int MaxLives => _maxLives;
        public System.TimeSpan LifeRegen => System.TimeSpan.FromMinutes(_lifeRegenMinutes);
        public int LifePrice => _lifePrice;
        public int RevivePrice => _revivePrice;

        /// <summary>Chế độ tức thì: bật trong Inspector, hoặc lúc chạy (test) — giá trị lúc chạy không lưu vào asset.</summary>
        public bool InstantMode
        {
            get => _instantMode || _instantRuntime;
            set => _instantRuntime = value;
        }
    }
}
