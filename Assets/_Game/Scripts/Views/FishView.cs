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
        private FishArc _arc;
        private Collider[] _colliders;
        private FishAnim _anim;
        private BucketView _target;
        private int _targetSession;
        private Vector3 _visualPos;
        private Vector3 _visualScale = Vector3.one;
        private Coroutine _fly;
        private FishSlotView _slots;

        private void Awake()
        {
            _fish = GetComponent<Fish>();
            _current = GetComponentInParent<Current>();
            _board = GetComponentInParent<Board>();
            _colliders = GetComponents<Collider>();
            _anim = new FishAnim(Visual != null ? Visual.GetComponentInChildren<Renderer>(true) : null);
            _slots = GetComponent<FishSlotView>();
            if (Visual != null) { _visualPos = Visual.localPosition; _visualScale = Visual.localScale; }
            _fish.Taken += OnTaken;
            _fish.Returned += OnReturned;
            if (_current != null) _current.Rotated += Face;
        }

        private void OnDestroy()
        {
            if (_fish != null) { _fish.Taken -= OnTaken; _fish.Returned -= OnReturned; }
            if (_current != null) _current.Rotated -= Face;
        }

        // Cá nghỉ ở ô đợi vẫn bật GameObject nên OnEnable không chạy khi hoàn tác: hiện lại tại đây (rẻ: chỉ khi đang bay / hình ẩn).
        private void OnReturned() { if (Flying || (Visual != null && !Visual.gameObject.activeSelf)) ResetPose(); }

        // Hiện lại (mở màn, hoàn tác) → về dáng đứng yên.
        private void OnEnable() => ResetPose();

        private void OnValidate()
        {
            if (!TryGetComponent(out _fish)) return;
            _fish.ColorChanged -= ApplyColor;
            _fish.ColorChanged += ApplyColor;
            ApplyColor();
        }

        /// <summary>Có hình để diễn (không InstantMode, đang bật, có Visual).</summary>
        public bool Animated => _config != null && !_config.InstantMode && isActiveAndEnabled && Visual != null;

        private void OnTaken(Bucket bucket)
        {
            if (!Animated) { gameObject.SetActive(false); return; }
            // Cá đang nghỉ / bay tới ô đợi / bay qua ô đợi: FishSlotView lo đường bay.
            if (_slots != null && _slots.TryTake(bucket)) return;
            Expect(bucket);
            Run(FlyTo(bucket));
        }

        /// <summary>Chạy một chuỗi bay; thay chuỗi đang chạy (nếu có). Hoàn tác / bật lại cá sẽ dừng nó.</summary>
        public void Run(IEnumerator routine)
        {
            if (_fly != null) StopCoroutine(_fly);
            _fly = StartCoroutine(routine);
        }

        /// <summary>Báo xô sắp có cá bay tới (huy hiệu tính ngay); Arrive báo lại khi cá rơi vào.</summary>
        public void Expect(Bucket bucket)
        {
            _target = bucket.GetComponent<BucketView>();
            if (_target != null) _targetSession = _target.Expect();
        }

        /// <summary>Xô đích đã nhận được cá chưa (xô còn trên tàu: đã vào chỗ; xô đã rời: hình của nó đang đứng đầu hàng chỗ).</summary>
        public bool TargetReady => _target == null || _target.CanCatch(_targetSession);

        public bool Flying => _fly != null;

        // Hoàn tác giữa chừng (Load đặt lại OnBoard) → dừng mọi bước, về dáng cũ.
        public bool Undone => _fish.OnBoard;

        private IEnumerator FlyTo(Bucket bucket)
        {
            yield return Depart();
            if (!Undone) yield return Hop(BucketTop(bucket), _config.FlyTime, true);
            yield return Finish();
        }

        /// <summary>Bơi tới mép khung rồi lặn (chặng đầu của mọi đường bay). Dừng sớm nếu hoàn tác.</summary>
        public IEnumerator Depart()
        {
            SetFlying(true);
            yield return Tween(UnityEngine.Random.Range(0f, _config.SwimStartJitter), null);
            _anim.Swim();
            Play(_wake);
            yield return SwimToEdge();
            if (_wake != null) _wake.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (!Undone) yield return Dive();
        }

        public Vector3 BucketTop(Bucket bucket) => bucket.transform.position + Vector3.up * _bucketHeight;

        /// <summary>Kết chuyến bay vào xô: rơi vào xô, rồi ẩn (hoặc về dáng cũ nếu bị hoàn tác).</summary>
        public IEnumerator Finish()
        {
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

        /// <summary>Bay vòng cung từ chỗ đang đứng tới `to`; `leaving` = vừa bật lên khỏi mặt nước (phát tiếng).</summary>
        public IEnumerator Hop(Vector3 to, float time, bool leaving)
        {
            AimJet(to - transform.position);
            _arc ??= new FishArc(transform, Visual, _config);
            _arc.Begin(to, _visualScale);
            _anim.Fly();
            Play(_jet);
            Play(_trail);
            if (leaving && _takenEvent != null) _takenEvent.Raise();
            return Tween(time, _arc.Step);
        }

        /// <summary>Rơi xuống ô đợi: bắn nước, ẩn hình (cá mini của ô thay thế), chờ hạt tan hết.</summary>
        public IEnumerator Land()
        {
            Play(_ripple);
            return Splashdown(_splash);
        }

        /// <summary>Nghỉ ở `pos` (ô đợi): GameObject còn bật, hình / hạt / chạm tắt.</summary>
        public void Park(Vector3 pos)
        {
            transform.position = pos;
            SetFlying(false);
            foreach (var c in _colliders) c.enabled = false;
            if (Visual != null) Visual.gameObject.SetActive(false);
        }

        /// <summary>Rời chỗ nghỉ để bay tiếp: hiện hình tại `pos`, bật hạt.</summary>
        public void Unpark(Vector3 pos)
        {
            transform.position = pos;
            SetFlying(true);
            ShowVisual();
        }

        private IEnumerator Arrive()
        {
            if (_arrivedEvent != null) _arrivedEvent.Raise();
            // Xô còn trên tàu: nhún + trừ huy hiệu; xô đã rời tàu (đầy): BucketView chuyển cho hình "Đầy!".
            if (_target != null) _target.Catch(_targetSession);
            _target = null;
            return Splashdown(_arrive);
        }

        // Cá chạm đích (xô / ô đợi): ngừng vệt, bật hạt `fx`, ẩn hình, chờ hạt tan hết.
        private IEnumerator Splashdown(ParticleSystem fx)
        {
            if (_trail != null) _trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Play(fx);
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

        private static void Play(ParticleSystem ps) { if (ps != null) ps.Play(true); }

        private void SetFlying(bool flying)
        {
            // Cá đang bay không nhận chạm (không che cá khác / xô).
            foreach (var c in _colliders) c.enabled = !flying;
            if (_vfxRoot != null) _vfxRoot.SetActive(flying);
        }

        /// <summary>Về dáng đứng yên trên bàn (hoàn tác giữa chừng một chuỗi bay).</summary>
        public void ResetPose()
        {
            if (_fly != null) { StopCoroutine(_fly); _fly = null; }
            if (_colliders != null) SetFlying(false);
            if (Visual != null) ShowVisual();
            _anim.Reset();
            Face();
        }

        private void ShowVisual()
        {
            Visual.gameObject.SetActive(true);
            Visual.localPosition = _visualPos;
            Visual.localScale = _visualScale;
        }

        private void Face()
        {
            if (_current == null || Visual == null) return;
            var d = _current.DirAt(_fish.Origin);
            Visual.localRotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
        }

        // Chỉ đổi sharedMaterial, không đụng MaterialPropertyBlock của FishAnim.
        private void ApplyColor()
        {
            if (_fish == null || Visual == null || _fish.Color == null) return;
            var material = _fish.Color.Material;
            if (material == null) return;
            foreach (var r in Visual.GetComponentsInChildren<Renderer>(true))
                if (r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && r.sharedMaterial != material) r.sharedMaterial = material;
        }
    }
}
