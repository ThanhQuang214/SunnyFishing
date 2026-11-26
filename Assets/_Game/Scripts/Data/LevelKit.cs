using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Bộ "gạch" để dựng màn từ LevelData: bảng màu cá, prefab vật cản theo cỡ, prefab giỏ.</summary>
    [CreateAssetMenu(menuName = "SunnyFishing/Level Kit", fileName = "LevelKit")]
    public class LevelKit : ScriptableObject
    {
        [Tooltip("Mọi FishColor; mã một chữ cái trong bản đồ tra ở đây.")]
        [SerializeField] private FishColor[] _palette = new FishColor[0];

        [Tooltip("Prefab thùng mọi cỡ (PF_Crate, PF_Crate_1x2 …); cỡ đọc từ Cells của prefab.")]
        [SerializeField] private Crate[] _crates = new Crate[0];

        [Tooltip("Prefab đá mọi cỡ (PF_Stone, PF_Stone_1x2 …).")]
        [SerializeField] private Stone[] _stones = new Stone[0];

        [Tooltip("PF_Ice (1 ô); nhiều ô thì nhân bản Visual/Block.")]
        [SerializeField] private Ice _ice;

        [Tooltip("PF_TargetCell (ô mục tiêu, tô màu theo LevelData).")]
        [SerializeField] private TargetCell _targetCell;

        [Tooltip("Mesh băng kiểu B, xen kẽ với kiểu A ở các ô băng.")]
        [SerializeField] private Mesh _iceAltMesh;

        [SerializeField] private Basket _basket;
        [SerializeField] private Basket _seaBasket;

        public FishColor[] Palette => _palette;
        public Crate[] Crates => _crates;
        public Stone[] Stones => _stones;
        public Ice Ice => _ice;
        public Mesh IceAltMesh => _iceAltMesh;
        public Basket Basket => _basket;
        public TargetCell TargetCell => _targetCell;
        public Basket SeaBasket => _seaBasket;
    }
}
