using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình ô mục tiêu: vòng + đĩa màu trên mặt nước, và ghim nổi phía trên quay về camera (cá đứng trước / cá đậu lên ô không che):
    /// chưa sáng = ghim hình cá; sáng = ghim dấu tích, đĩa đậm, phồng lên, hạt.
    /// Sáng do cá rơi vào → chờ cá bay tới (_litDelay) rồi mới diễn; hoàn tác / bot mô phỏng (Load) → hiện ngay đúng trạng thái.</summary>
    [RequireComponent(typeof(TargetCell))]
    public class TargetCellView : MonoBehaviour
    {
        [SerializeField] private GameConfig _config;
        [SerializeField] private SpriteRenderer _ring;
        [SerializeField] private SpriteRenderer _disc;
        [Tooltip("Nền ghim nổi (tô màu cá).")]
        [SerializeField] private SpriteRenderer _pinDisc;
        [SerializeField] private SpriteRenderer _icon;
        [SerializeField] private SpriteRenderer _check;
        [Tooltip("Gốc phồng lên khi sáng.")]
        [SerializeField] private Transform _visual;
        [SerializeField] private ParticleSystem _litVfx;
        [SerializeField] private RandomSound _litSound;

        [Header("Số liệu")]
        [Tooltip("Chờ cá từ giỏ rơi xuống rồi mới sáng (giây).")]
        [SerializeField, Min(0f)] private float _litDelay = 0.55f;
        [SerializeField, Min(0.01f)] private float _popTime = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _idleDiscAlpha = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _idleIconAlpha = 0.75f;

        private TargetCell _cell;
        private Collider _tap;
        private bool _expectLit;

        private bool Instant => _config == null || _config.InstantMode || !isActiveAndEnabled;

        private void Awake()
        {
            _cell = GetComponent<TargetCell>();
            _tap = GetComponent<Collider>();
            _cell.LitUp += OnLitUp;
            _cell.Changed += OnChanged;
        }

        private void OnDestroy()
        {
            _cell.LitUp -= OnLitUp;
            _cell.Changed -= OnChanged;
        }

        private void OnEnable() => Show(_cell.Lit);

        private void OnLitUp() => _expectLit = true;

        // Sáng do cá rơi vào → diễn sau khi cá tới; đổi khác (dựng màn, hoàn tác, bot thử nước) → huỷ diễn, hiện ngay.
        private void OnChanged()
        {
            StopAllCoroutines();
            bool play = _expectLit && !Instant;
            _expectLit = false;
            if (play) StartCoroutine(PlayLit());
            else Show(_cell.Lit);
        }

        private IEnumerator PlayLit()
        {
            Show(false);
            yield return new WaitForSeconds(_litDelay);
            Show(true);
            if (_litVfx != null) _litVfx.Play(true);
            if (_litSound != null) _litSound.Play();
            for (float t = 0f; t < _popTime; t += Time.deltaTime)
            {
                float k = t / _popTime;
                _visual.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            _visual.localScale = Vector3.one;
        }

        private void Show(bool lit)
        {
            var c = _cell.Color != null ? _cell.Color.Color : Color.white;
            _visual.localScale = Vector3.one;
            _ring.color = c;
            _disc.color = new Color(c.r, c.g, c.b, lit ? 1f : _idleDiscAlpha);
            if (_pinDisc != null) _pinDisc.color = new Color(c.r, c.g, c.b, lit ? 1f : _idleIconAlpha);
            _icon.enabled = !lit;
            // Chỉ ô chưa sáng nhận chạm (đổ xô mục tiêu); ô đã sáng nhường chạm cho cá đậu trên đó.
            if (_tap != null) _tap.enabled = !lit;
            _check.enabled = lit;
        }
    }
}
