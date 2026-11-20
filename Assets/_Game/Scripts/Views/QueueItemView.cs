using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình một xô/giỏ đang chờ trên Ramp: chỉ để xem (không có Bucket, không nhận chạm),
    /// dải băng mang màu cá, số = sức chứa (giỏ: số cá bên trong).</summary>
    public class QueueItemView : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("Hình xô thường (Shell/Inner/Band của SM_Bucket).")]
        [SerializeField] private GameObject _bucketLook;

        [Tooltip("Hình giỏ (SM_Basket).")]
        [SerializeField] private GameObject _basketLook;

        [Tooltip("Biểu tượng sóng — chỉ bật cho giỏ 'sea'.")]
        [SerializeField] private GameObject _seaIcon;

        [Tooltip("Phần mang màu cá (dải băng của cả xô và giỏ).")]
        [SerializeField] private Renderer[] _colorRenderers = new Renderer[0];

        [Tooltip("Số trên đầu.")]
        [SerializeField] private TMP_Text _label;

        private MaterialPropertyBlock _block;

        /// <summary>Hiện chỗ chờ theo `entry`.</summary>
        public void Show(QueueEntry entry)
        {
            gameObject.SetActive(true);
            SetLook(entry);
            if (_label != null) _label.text = (entry.IsBasket ? entry.FishLeft : entry.Capacity).ToString();
            if (entry.Color != null) Paint(entry.Color.Color);
        }

        public void Hide() => gameObject.SetActive(false);

        private void SetLook(QueueEntry entry)
        {
            if (_bucketLook != null) _bucketLook.SetActive(!entry.IsBasket);
            if (_basketLook != null) _basketLook.SetActive(entry.IsBasket);
            if (_seaIcon != null) _seaIcon.SetActive(entry.IsBasket && entry.Basket.SeaOnly);
        }

        private void Paint(Color color)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            _block.SetColor(BaseColor, color);
            foreach (var r in _colorRenderers)
                if (r != null) r.SetPropertyBlock(_block);
        }
    }
}
