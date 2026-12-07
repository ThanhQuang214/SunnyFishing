using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Một màn chơi dạng dữ liệu: bản đồ cá, vật cản, giỏ, hải lưu, tàu, danh sách xô cố định.
    /// LevelBuilder dựng màn từ đây lúc chạy; Level Editor tạo/sửa asset này.</summary>
    [CreateAssetMenu(menuName = "SunnyFishing/Level Data", fileName = "LV_00_New")]
    public class LevelData : ScriptableObject
    {
        [Header("Hiển thị")]
        [SerializeField] private string _displayName;
        [Tooltip("Ảnh thu nhỏ PIC_* cho menu.")]
        [SerializeField] private Sprite _thumbnail;
        [Tooltip("Mã thẻ hướng dẫn hiện khi vào màn (tap, boat, queue, crate…).")]
        [SerializeField] private string[] _tutorials = new string[0];
        [Tooltip("Bộ bối cảnh bờ trên / dưới (SC_*). Để trống → bộ mặc định của SceneryView.")]
        [SerializeField] private SceneryTheme _scenery;

        [Header("Bản đồ")]
        [Tooltip("Các hàng từ trên xuống, gồm cả 1 ô nước viền. '.' = nước, chữ cái = mã FishColor.")]
        [SerializeField, TextArea(4, 24)] private string[] _rows = new string[0];
        [SerializeField] private List<ObstacleSpec> _obstacles = new List<ObstacleSpec>();
        [Tooltip("Thứ tự = thứ tự vào tàu.")]
        [SerializeField] private List<BasketSpec> _baskets = new List<BasketSpec>();
        [Tooltip("Ô mục tiêu (GAME_DESIGN luật 13): thả cá đúng màu từ giỏ vào mới thắng.")]
        [SerializeField] private List<TargetSpec> _targets = new List<TargetSpec>();

        [Header("Luật")]
        [Tooltip("PF_Boat (3 chỗ) hoặc PF_Boat_Small (2 chỗ).")]
        [SerializeField] private Boat _boatPrefab;
        [SerializeField] private ExitDirection _direction = ExitDirection.Left;
        [Tooltip("Số lượt rồi xoay một lần. 0 = không xoay.")]
        [SerializeField, Min(0)] private int _turnsPerRotation;

        [Tooltip("Số ô đợi cá trên tàu (GAME_DESIGN luật 16).")]
        [SerializeField, Range(1, 3)] private int _waitSlots = 3;
        [Tooltip("Sức chứa mỗi ô đợi.")]
        [SerializeField, Min(1)] private int _waitCapacity = 10;

        [Header("Xô")]
        [Tooltip("Danh sách xô cố định theo thứ tự lên tàu (sau các giỏ).")]
        [SerializeField] private List<BucketSpec> _buckets = new List<BucketSpec>();
        [Tooltip("Thông số bộ sinh xô — chỉ để công cụ tạo lại danh sách xô.")]
        [SerializeField] private BucketGenParams _generator = new BucketGenParams
        {
            Seed = 1, CapMin = 8, CapMax = 12, Slack = 3, MaxDeficit = 2, Depth = 1,
        };

        public string DisplayName => _displayName;
        public Sprite Thumbnail => _thumbnail;
        public string[] Tutorials => _tutorials;
        public SceneryTheme Scenery => _scenery;
        public string[] Rows => _rows;
        public IReadOnlyList<ObstacleSpec> Obstacles => _obstacles;
        public IReadOnlyList<BasketSpec> Baskets => _baskets;
        public IReadOnlyList<TargetSpec> Targets => _targets;
        public Boat BoatPrefab => _boatPrefab;
        public ExitDirection Direction => _direction;
        public int TurnsPerRotation => _turnsPerRotation;
        public int WaitSlots => _waitSlots;
        public int WaitCapacity => _waitCapacity;
        public IReadOnlyList<BucketSpec> Buckets => _buckets;
        public BucketGenParams Generator => _generator;

        /// <summary>Ghi danh sách xô cố định (công cụ tạo danh sách xô, Level Editor).</summary>
        public void SetBuckets(IEnumerable<BucketSpec> buckets)
        {
            _buckets.Clear();
            if (buckets != null) _buckets.AddRange(buckets);
        }

        /// <summary>Đổi seed bộ sinh xô (công cụ thử nhiều seed).</summary>
        public void SetGeneratorSeed(int seed) => _generator.Seed = seed;
    }
}
