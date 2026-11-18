using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Thông tin màn (trên gốc prefab màn): tên, ảnh thu nhỏ, tàu dùng, thẻ hướng dẫn.</summary>
    public class LevelInfo : MonoBehaviour
    {
        [Tooltip("Tên tranh hiển thị.")]
        [SerializeField] private string _displayName;

        [Tooltip("Ảnh thu nhỏ PIC_* cho menu.")]
        [SerializeField] private Sprite _thumbnail;

        [Tooltip("Prefab tàu: PF_Boat (3 chỗ) hoặc PF_Boat_Small (2 chỗ).")]
        [SerializeField] private Boat _boatPrefab;

        [Tooltip("Mã thẻ hướng dẫn hiện khi vào màn (tap, boat, queue, crate…).")]
        [SerializeField] private string[] _tutorials = new string[0];

        public string DisplayName => _displayName;
        public Sprite Thumbnail => _thumbnail;
        public Boat BoatPrefab => _boatPrefab;
        public string[] Tutorials => _tutorials;
    }
}
