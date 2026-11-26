using System.Collections;
using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình một xô/giỏ đang chờ trên Ramp: chỉ để xem (không có Bucket, không nhận chạm),
    /// dải băng mang màu cá, số = sức chứa (giỏ: số cá bên trong). Pop / SlideFrom do QueueView gọi khi hàng chờ dịch.</summary>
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

        [Header("Hàng chờ dịch")]
        [Tooltip("Xô mới POP ra: phồng từ 0 vượt quá cỡ rồi về (giây).")]
        [SerializeField, Min(0f)] private float _popTime = 0.35f;

        [Tooltip("Hệ số vượt cỡ khi POP (ease-out-back: 1.7 ≈ to hơn 10% ở đỉnh, 2.5 ≈ 17%).")]
        [SerializeField, Min(0f)] private float _popOvershoot = 2.5f;

        [Tooltip("Xô chỗ sau trượt lên chỗ trước (giây).")]
        [SerializeField, Min(0f)] private float _slideTime = 0.3f;

        private MaterialPropertyBlock _block;
        private QueueEntry _entry;
        private bool _hasEntry;
        private bool _hasRest;
        private Vector3 _restPos;
        private Vector3 _restScale;
        private Coroutine _anim;

        /// <summary>Đang hiện đúng `entry` (cùng giỏ, hoặc cùng màu + sức chứa).</summary>
        public bool Shows(QueueEntry entry) =>
            _hasEntry && gameObject.activeSelf && _entry.Basket == entry.Basket && _entry.Color == entry.Color && _entry.Capacity == entry.Capacity;

        /// <summary>Hiện chỗ chờ theo `entry`.</summary>
        public void Show(QueueEntry entry)
        {
            CaptureRest();
            gameObject.SetActive(true);
            (_entry, _hasEntry) = (entry, true);
            SetLook(entry);
            if (_label != null) _label.text = (entry.IsBasket ? entry.FishLeft : entry.Capacity).ToString();
            if (entry.Color != null) Paint(entry.Color.Color);
        }

        public void Hide()
        {
            StopAnim();
            _hasEntry = false;
            gameObject.SetActive(false);
        }

        /// <summary>Xô mới xuất hiện: phồng từ 0, vượt cỡ rồi về.</summary>
        public void Pop() => Play(PopRoutine());

        /// <summary>Xô dịch từ chỗ sau (vị trí thế giới) về chỗ này.</summary>
        public void SlideFrom(Vector3 world) => Play(SlideRoutine(transform.parent.InverseTransformPoint(world)));

        private IEnumerator PopRoutine()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(_popTime, 1e-4f))
            {
                transform.localScale = _restScale * EaseOutBack(t);
                yield return null;
            }
            StopAnim();
        }

        private IEnumerator SlideRoutine(Vector3 from)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(_slideTime, 1e-4f))
            {
                float e = 1f - (1f - t) * (1f - t);
                transform.localPosition = Vector3.Lerp(from, _restPos, e);
                yield return null;
            }
            StopAnim();
        }

        // Ease-out-back chuẩn: 0 → vượt quá 1 ở ~70% → 1.
        private float EaseOutBack(float t)
        {
            float u = t - 1f;
            return 1f + (_popOvershoot + 1f) * u * u * u + _popOvershoot * u * u;
        }

        private void Play(IEnumerator routine)
        {
            StopAnim();
            if (isActiveAndEnabled) _anim = StartCoroutine(routine);
        }

        // Dừng giữa chừng (hàng chờ dịch tiếp, hoàn tác, ẩn) → về đúng chỗ, đúng cỡ.
        private void StopAnim()
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = null;
            if (!_hasRest) return;
            transform.localPosition = _restPos;
            transform.localScale = _restScale;
        }

        private void CaptureRest()
        {
            if (_hasRest) return;
            (_restPos, _restScale, _hasRest) = (transform.localPosition, transform.localScale, true);
        }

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
