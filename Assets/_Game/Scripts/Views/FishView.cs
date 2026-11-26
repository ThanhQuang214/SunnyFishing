using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunnyFishing
{
    /// <summary>Hình của cá: màu theo FishColor (thấy ngay trong Editor), quay theo hải lưu,
    /// khi bị lấy thì bơi uốn lượn tới mép khung (FishSwim) → lặn → bật lên → bay vòng vào xô (FlyTo) rồi ẩn.</summary>
    [RequireComponent(typeof(Fish))]
    public class FishView : ItemView
    {
        private static readonly int SwimTrigger = Animator.StringToHash("Swim");
        private static readonly int FlyTrigger = Animator.StringToHash("Fly");
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int SwimState = Animator.StringToHash("Swim");
        private static readonly int IdleBoostState = Animator.StringToHash("IdleBoost");
        private const int IdleBoostLayer = 1;

        [Header("Bay vào xô")]
        [Tooltip("Thời gian và đường cong bay. Bật InstantMode → cá ẩn ngay, không bay.")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Con VFX: tắt sẵn để cá đứng yên không tốn gì, bật khi bắt đầu bay.")]
        [SerializeField] private GameObject _vfxRoot;

        [Tooltip("Gợn + giọt nước theo quãng đường khi cá lướt tới mép khung (VFX_SwimWake).")]
        [SerializeField] private ParticleSystem _wake;

        [Tooltip("Bắn nước lúc lặn (VFX_Splash).")]
        [SerializeField] private ParticleSystem _splash;

        [Tooltip("Gợn 2 vòng trên mặt nước lúc lặn (VFX_Ripple, SG_Ripple); hạt ở không gian thế giới nên ở lại chỗ lặn.")]
        [SerializeField] private ParticleSystem _ripple;

        [Tooltip("Tia nước lúc bật lên, bắn theo hướng bay (VFX_Jet).")]
        [SerializeField] private ParticleSystem _jet;

        [Tooltip("Vệt giọt nước + sao nhỏ khi bay (VFX_Trail).")]
        [SerializeField] private ParticleSystem _trail;

        [Tooltip("Sao bật ra khi cá rơi vào xô (VFX_Stars).")]
        [SerializeField] private ParticleSystem _arrive;

        [Header("Sự kiện")]
        [Tooltip("Phát lúc cá bật lên khỏi mặt nước (EV_FishTaken → tiếng nước).")]
        [SerializeField] private GameEvent _takenEvent;

        [Tooltip("Phát lúc cá rơi vào xô (EV_FishArrived → tiếng tõm).")]
        [SerializeField] private GameEvent _arrivedEvent;

        [Header("Dáng bay")]
        [Tooltip("Độ sâu lặn nhẹ (m).")]
        [SerializeField, Min(0f)] private float _diveDepth = 0.25f;

        [Tooltip("Điểm rơi cao hơn gốc xô (m) — ngang mặt nước trong xô.")]
        [SerializeField] private float _bucketHeight = 1f;

        [Tooltip("Chờ hạt tan hết rồi mới ẩn cá (giây).")]
        [SerializeField, Min(0f)] private float _vfxLinger = 0.7f;

        private Fish _fish;
        private Current _current;
        private Board _board;
        private FishSwim _swim;
        private Collider[] _colliders;
        private Animator _animator;
        private BucketView _target;
        private int _targetSession;
        private Vector3 _visualPos;
        private Vector3 _visualScale = Vector3.one;
        private Coroutine _fly;
        private Coroutine _hint;

        private void Awake()
        {
            _fish = GetComponent<Fish>();
            _current = GetComponentInParent<Current>();
            _board = GetComponentInParent<Board>();
            _colliders = GetComponents<Collider>();
            _animator = GetComponentInChildren<Animator>(true);
            if (Visual != null) { _visualPos = Visual.localPosition; _visualScale = Visual.localScale; }
            _fish.Taken += OnTaken;
            if (_current != null) _current.Rotated += Face;
        }

        private void OnDestroy()
        {
            if (_fish != null) _fish.Taken -= OnTaken;
            if (_current != null) _current.Rotated -= Face;
        }

        // Hiện lại (mở màn, hoàn tác) → về dáng đứng yên.
        private void OnEnable() => ResetPose();

        private void OnValidate()
        {
            if (!TryGetComponent(out _fish)) return;
            _fish.ColorChanged -= ApplyColor;
            _fish.ColorChanged += ApplyColor;
            ApplyColor();
        }

        private void OnTaken(Bucket bucket)
        {
            if (_config == null || _config.InstantMode || !isActiveAndEnabled || Visual == null)
            {
                gameObject.SetActive(false);
                return;
            }
            if (_fly != null) StopCoroutine(_fly);
            _target = bucket.GetComponent<BucketView>();
            if (_target != null) _targetSession = _target.Expect();
            _fly = StartCoroutine(FlyTo(bucket));
        }

        /// <summary>SelectionView: đàn này nhận được cá thả ra biển từ giỏ đang chọn → một nhịp gợn nước quanh cá.</summary>
        public void Hint()
        {
            if (_fly != null || _ripple == null || _vfxRoot == null || !isActiveAndEnabled) return;
            if (_hint != null) StopCoroutine(_hint);
            _hint = StartCoroutine(HintRipple());
        }

        private IEnumerator HintRipple()
        {
            _vfxRoot.SetActive(true);
            Play(_ripple);
            var main = _ripple.main;
            yield return new WaitForSeconds(main.duration + main.startLifetime.constantMax);
            _hint = null;
            // Đang bay thì VFX/ thuộc về chuyến bay, để SetFlying tắt.
            if (_fly == null) _vfxRoot.SetActive(false);
        }

        // Hoàn tác giữa chừng (Load đặt lại OnBoard) → dừng mọi bước, về dáng cũ.
        private bool Undone => _fish.OnBoard;

        private IEnumerator FlyTo(Bucket bucket)
        {
            SetFlying(true);
            yield return Tween(UnityEngine.Random.Range(0f, _config.SwimStartJitter), null);
            // Vào Swim ở pha ngẫu nhiên để cả đàn không quẫy đuôi cùng nhịp.
            if (_animator != null && _animator.isActiveAndEnabled) _animator.CrossFade(SwimState, 0.05f, 0, UnityEngine.Random.value);
            Play(_wake);
            yield return SwimToEdge();
            if (_wake != null) _wake.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (!Undone) yield return Dive();
            if (!Undone) yield return Fly(bucket);
            if (!Undone) yield return Arrive();
            _fly = null;
            if (Undone) ResetPose();
            else gameObject.SetActive(false);
        }

        private IEnumerator SwimToEdge()
        {
            if (_board == null || _current == null) return Tween(0f, null);
            _swim ??= new FishSwim(transform, Visual, _board, _config);
            _swim.Begin(_fish.Origin, _current.DirAt(_fish.Origin));
            return Tween(_swim.Duration, t => { if (_swim.Step(t, _visualPos)) Play(_ripple); });
        }

        private IEnumerator Dive()
        {
            Play(_splash);
            Play(_ripple);
            return Tween(_config.DiveTime, t =>
                Visual.localPosition = _visualPos + Vector3.down * (_diveDepth * Mathf.Sin(t * Mathf.PI)));
        }

        private IEnumerator Fly(Bucket bucket)
        {
            var from = transform.position;
            var target = bucket.transform;
            AimJet(target.position - from);
            Trigger(FlyTrigger);
            Play(_jet);
            Play(_trail);
            if (_takenEvent != null) _takenEvent.Raise();
            return Tween(_config.FlyTime, t => FlyStep(from, target.position + Vector3.up * _bucketHeight, t));
        }

        private void FlyStep(Vector3 from, Vector3 to, float t)
        {
            var before = transform.position;
            transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (_config.FlyHeight.Evaluate(t) * _config.FlyPeak);
            Visual.localScale = _visualScale * _config.FlyScale.Evaluate(t);
            var step = transform.position - before;
            if (step.sqrMagnitude > 1e-6f) Visual.rotation = Quaternion.LookRotation(step);
        }

        private IEnumerator Arrive()
        {
            if (_trail != null) _trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Play(_arrive);
            if (_arrivedEvent != null) _arrivedEvent.Raise();
            // Xô còn trên tàu: nhún + trừ huy hiệu; xô đã rời tàu (đầy): BucketView chuyển cho hình "Đầy!".
            if (_target != null) _target.Catch(_targetSession);
            _target = null;
            Visual.gameObject.SetActive(false);
            return Tween(_vfxLinger, null);
        }

        /// <summary>Chạy step(t) với t 0→1 trong time giây; dừng sớm nếu cá được hoàn tác.</summary>
        private IEnumerator Tween(float time, Action<float> step)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(time, 1e-4f))
            {
                if (Undone) yield break;
                step?.Invoke(t);
                yield return null;
            }
            if (!Undone) step?.Invoke(1f);
        }

        private void AimJet(Vector3 toBucket)
        {
            if (_jet == null) return;
            toBucket.y = 0f;
            _jet.transform.rotation = Quaternion.LookRotation(toBucket.normalized + Vector3.up * 1.2f);
        }

        private void Trigger(int id)
        {
            if (_animator != null) _animator.SetTrigger(id);
        }

        // Về Idle ở thời điểm ngẫu nhiên trong vòng lặp để cả đàn không quẫy đuôi cùng nhịp; lớp cộng IdleBoost
        // (phóng biên độ Idle) phải cùng thời điểm, lệch pha thì đuôi bị triệt tiêu.
        private void ResetAnimator()
        {
            if (_animator == null || !_animator.isActiveAndEnabled) return;
            _animator.ResetTrigger(SwimTrigger);
            _animator.ResetTrigger(FlyTrigger);
            float phase = UnityEngine.Random.value;
            _animator.Play(IdleState, 0, phase);
            if (_animator.layerCount > IdleBoostLayer) _animator.Play(IdleBoostState, IdleBoostLayer, phase);
        }

        private static void Play(ParticleSystem ps)
        {
            if (ps != null) ps.Play(true);
        }

        private void SetFlying(bool flying)
        {
            // Cá đang bay không nhận chạm (không che cá khác / xô).
            foreach (var c in _colliders) c.enabled = !flying;
            if (_vfxRoot != null) _vfxRoot.SetActive(flying);
        }

        private void ResetPose()
        {
            if (_fly != null) { StopCoroutine(_fly); _fly = null; }
            if (_colliders != null) SetFlying(false);
            if (Visual != null)
            {
                Visual.gameObject.SetActive(true);
                Visual.localPosition = _visualPos;
                Visual.localScale = _visualScale;
            }
            ResetAnimator();
            Face();
        }

        private void Face()
        {
            if (_current == null || Visual == null) return;
            var d = _current.DirAt(_fish.Origin);
            Visual.localRotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
        }

        private void ApplyColor()
        {
            if (_fish == null || Visual == null || _fish.Color == null) return;
            var material = _fish.Color.Material;
            if (material == null) return;
            // ShadowProxy (Shadows Only) giữ M_Prop chung: không cần màu, không tạo override trên variant.
            foreach (var r in Visual.GetComponentsInChildren<Renderer>(true))
                if (r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && r.sharedMaterial != material) r.sharedMaterial = material;
        }
    }
}
