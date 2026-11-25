using System.Collections;
using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình của vật cản: số đếm; trúng → nhún + vài mảnh vụn; vỡ/tan → bẹp xuống + nổ mảnh rồi ẩn.
    /// Hình trễ ObstacleHitDelay so với luật để khớp lúc xô hiện "Đầy!"; hoàn tác giữa chừng về dáng cũ.</summary>
    [RequireComponent(typeof(Obstacle))]
    public class ObstacleView : ItemView
    {
        private static readonly int HitTrigger = Animator.StringToHash("Hit");
        private static readonly int BreakTrigger = Animator.StringToHash("Break");
        private static readonly int IdleState = Animator.StringToHash("Idle");

        [Tooltip("Số đếm (để trống nếu vật cản không có số, ví dụ đá).")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("Thời gian trễ. Bật InstantMode → đổi số / ẩn ngay, không animation.")]
        [SerializeField] private GameConfig _config;

        [Header("Hạt (con của VFX — gốc VFX được kéo theo các ô vật cản chiếm)")]
        [Tooltip("Gốc chứa hạt trúng/vỡ: đặt giữa vùng vật cản, scale = cỡ vùng (hạt dùng Scaling Mode = Shape).")]
        [SerializeField] private Transform _vfxRoot;

        [Tooltip("Mảnh vụn khi trúng (bắn vài hạt bằng Emit).")]
        [SerializeField] private ParticleSystem _hitVfx;

        [Tooltip("Số mảnh vụn mỗi lần trúng.")]
        [SerializeField, Min(0)] private int _hitBurst = 5;

        [Tooltip("Nổ khi vỡ/tan (Play cả con).")]
        [SerializeField] private ParticleSystem _breakVfx;

        [Tooltip("Từ lúc bắt đầu vỡ tới khi ẩn hẳn (giây) — chờ hạt tan.")]
        [SerializeField, Min(0f)] private float _breakLinger = 1f;

        [Header("Tiếng riêng loại vật cản (con Audio/)")]
        [SerializeField] private RandomSound _hitSound;
        [SerializeField] private RandomSound _breakSound;

        [Header("Sự kiện chung (phát đúng lúc hình trúng / vỡ)")]
        [SerializeField] private GameEvent _hitEvent;
        [SerializeField] private GameEvent _brokenEvent;

        private Obstacle _obstacle;
        private Animator _animator;
        private bool _expectChange;
        private int _pending;

        private bool Instant => _config == null || _config.InstantMode || !isActiveAndEnabled;

        private void Awake()
        {
            _obstacle = GetComponent<Obstacle>();
            _animator = GetComponent<Animator>();
            _obstacle.Hit += OnHit;
            _obstacle.Broken += OnBroken;
            _obstacle.Changed += OnChanged;
        }

        private void OnDestroy()
        {
            if (_obstacle == null) return;
            _obstacle.Hit -= OnHit;
            _obstacle.Broken -= OnBroken;
            _obstacle.Changed -= OnChanged;
        }

        // Hiện lại (mở màn, hoàn tác sau khi đã vỡ) → dáng đứng yên, số đúng.
        private void OnEnable() => ResetPose();

        // Cells do LevelBuilder đặt sau Awake → kéo gốc VFX theo vùng ở Start.
        private void Start() => FitVfx();

        private void OnHit()
        {
            _expectChange = true;
            if (Instant) return;
            _pending++;
            StartCoroutine(PlayHit(_obstacle.Count));
        }

        private void OnBroken()
        {
            _expectChange = true;
            if (Instant) { gameObject.SetActive(false); return; }
            _pending++;
            // Booster phá: hình vỡ ngay; vỡ do xô đầy: chờ lúc xô hiện "Đầy!".
            StartCoroutine(PlayBreak(_obstacle.BreakingByForce ? 0f : _config.ObstacleHitDelay));
        }

        // Đổi do xô đầy → animation tự cập nhật số; đổi khác (dựng màn, hoàn tác) → huỷ animation, hiện ngay.
        private void OnChanged()
        {
            if (_expectChange)
            {
                _expectChange = false;
                if (_pending > 0) return;
                SetLabel(_obstacle.Count);
                return;
            }
            ResetPose();
        }

        private IEnumerator PlayHit(int count)
        {
            yield return new WaitForSeconds(_config.ObstacleHitDelay);
            _pending--;
            SetLabel(count);
            Trigger(HitTrigger);
            if (_hitVfx != null && _hitBurst > 0) _hitVfx.Emit(_hitBurst);
            if (_hitSound != null) _hitSound.Play();
            if (_hitEvent != null) _hitEvent.Raise();
        }

        private IEnumerator PlayBreak(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            SetLabel(0);
            Trigger(BreakTrigger);
            FitVfx();
            if (_breakVfx != null) _breakVfx.Play(true);
            if (_breakSound != null) _breakSound.Play();
            if (_brokenEvent != null) _brokenEvent.Raise();
            yield return new WaitForSeconds(_breakLinger);
            _pending--;
            gameObject.SetActive(false);
        }

        private void ResetPose()
        {
            StopAllCoroutines();
            _pending = 0;
            _expectChange = false;
            if (_breakVfx != null) _breakVfx.Clear(true);
            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.ResetTrigger(HitTrigger);
                _animator.ResetTrigger(BreakTrigger);
                _animator.Play(IdleState, 0, 0f);
                _animator.Update(0f);
            }
            if (_obstacle != null) SetLabel(_obstacle.Count);
        }

        /// <summary>Đặt gốc VFX giữa hình chữ nhật bao các ô, scale theo số ô mỗi chiều.</summary>
        private void FitVfx()
        {
            if (_vfxRoot == null || _obstacle == null) return;
            var cells = _obstacle.Cells;
            Vector2Int min = cells[0], max = cells[0];
            foreach (var c in cells)
            {
                min = Vector2Int.Min(min, c);
                max = Vector2Int.Max(max, c);
            }
            var size = max - min + Vector2Int.one;
            _vfxRoot.localPosition = new Vector3((min.x + max.x) * 0.5f, _vfxRoot.localPosition.y, (min.y + max.y) * 0.5f);
            _vfxRoot.localScale = new Vector3(size.x, 1f, size.y);
        }

        private void SetLabel(int count)
        {
            if (_label != null) _label.text = count > 0 ? count.ToString() : "";
        }

        private void Trigger(int id)
        {
            if (_animator != null && _animator.isActiveAndEnabled) _animator.SetTrigger(id);
        }
    }
}
