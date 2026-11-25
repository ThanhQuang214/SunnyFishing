using System.Collections;
using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình của xô/giỏ: dải băng (Visual/Band) mang màu cá, nước bên trong luôn xanh biển; huy hiệu = số cá còn cần
    /// (giỏ: số cá bên trong), tính cả cá đang bay tới (luật đã trừ ngay, hình trừ khi cá rơi vào). Lên tàu: trượt từ Ramp
    /// (đợi hình "Đầy!" của xô trước rời chỗ). Cá rơi vào: thân nhún (AC_Bucket "Receive"), huy hiệu nảy ("Pulse"),
    /// còn ≤ 2 thì nhịp liên tục ("Low"). Xô đầy rời tàu do BoatBucketsView diễn. Chọn giỏ: "Selected" / "Target" (SelectionView).</summary>
    [RequireComponent(typeof(Bucket))]
    public class BucketView : ItemView
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ReceiveTrigger = Animator.StringToHash("Receive");
        private static readonly int PulseTrigger = Animator.StringToHash("Pulse");
        private static readonly int LowBool = Animator.StringToHash("Low");
        private static readonly int SelectedBool = Animator.StringToHash("Selected");
        private static readonly int TargetBool = Animator.StringToHash("Target");

        [Tooltip("Huy hiệu số.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("Phần mang màu cá (dải băng Visual/Band quanh thân).")]
        [SerializeField] private Renderer[] _colorRenderers = new Renderer[0];

        [Tooltip("Cá mini bơi trong xô (Visual/PF_BucketFish): số con = cá đã ở trong (giỏ: cá còn lại), không tính cá đang bay tới.")]
        [SerializeField] private BucketFishView _fish;

        [Header("Chuyển động")]
        [Tooltip("Thời gian trượt lên tàu. Bật InstantMode → không diễn.")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Độ cao vòng cung khi trượt từ Ramp lên tàu (m).")]
        [SerializeField, Min(0f)] private float _arriveArc = 1.2f;

        [Tooltip("Cỡ lúc rời Ramp (Ramp thu nhỏ 0.55).")]
        [SerializeField, Range(0.1f, 1f)] private float _rampScale = 0.55f;

        [Tooltip("Huy hiệu còn ≤ số này thì nhịp liên tục.")]
        [SerializeField, Min(0)] private int _lowBadge = 2;

        [Tooltip("Phát khi xô trượt vào chỗ trên tàu xong (sau khung hình đầu, nên bot/gợi ý mô phỏng không phát).")]
        [SerializeField] private GameEvent _arrivedEvent;

        private Bucket _bucket;
        private Animator _animator;
        private MaterialPropertyBlock _block;
        private Coroutine _arrive;
        private int _shown = -1;

        /// <summary>Số cá đang bay tới xô (luật đã tính, hình chưa).</summary>
        public int Pending { get; private set; }

        /// <summary>Lượt có mặt trên tàu: tăng mỗi lần xô rời tàu / bị hoàn tác. Cá bay tới lượt cũ (xô đã đầy rời đi,
        /// đối tượng có thể đã được dùng lại cho xô mới) được chuyển cho hình "Đầy!" của lượt đó.</summary>
        public int Session { get; private set; }

        private bool Animate => _config != null && !_config.InstantMode && isActiveAndEnabled;

        private void Awake()
        {
            _bucket = GetComponent<Bucket>();
            _animator = GetComponent<Animator>();
            _block = new MaterialPropertyBlock();
            _bucket.Changed += Refresh;
            _bucket.Arrived += OnArrived;
        }

        private void OnDestroy()
        {
            if (_bucket == null) return;
            _bucket.Changed -= Refresh;
            _bucket.Arrived -= OnArrived;
        }

        private void OnEnable()
        {
            _shown = -1;
            Refresh();
        }

        // Cất xô / hoàn tác (Boat.Load ẩn rồi hiện lại) → bỏ mọi hình đang diễn.
        private void OnDisable()
        {
            Session++;
            Pending = 0;
            if (_arrive != null) StopCoroutine(_arrive);
            _arrive = null;
            ResetPose();
        }

        /// <summary>FishView gọi khi một cá bắt đầu bay tới xô này; trả về lượt để báo lại lúc cá rơi vào.</summary>
        public int Expect()
        {
            if (!Animate) return -1;
            Pending++;
            Refresh();
            return Session;
        }

        /// <summary>FishView gọi khi cá rơi vào xô (`session` = giá trị Expect trả về).</summary>
        public void Catch(int session)
        {
            if (session < 0) return;
            if (session != Session || !isActiveAndEnabled)
            {
                var boatView = GetComponentInParent<BoatBucketsView>(true);
                if (boatView != null) boatView.CatchDeparted(this, session);
                return;
            }
            if (Pending > 0) Pending--;
            Refresh();
            if (_animator != null && isActiveAndEnabled) _animator.SetTrigger(ReceiveTrigger);
        }

        /// <summary>SelectionView: giỏ đang được chọn (AC_Bucket lớp Select: nhấc lên, nhún lặp).</summary>
        public void SetSelected(bool on) => SetBool(SelectedBool, on);

        /// <summary>SelectionView: xô đổ vào được từ giỏ đang chọn (nhún nhẹ lặp).</summary>
        public void SetTarget(bool on) => SetBool(TargetBool, on);

        // Animator tắt (xô đã cất) tự về mặc định khi bật lại → bỏ qua.
        private void SetBool(int id, bool on)
        {
            if (_animator != null && _animator.isActiveAndEnabled) _animator.SetBool(id, on);
        }

        private void Refresh()
        {
            if (_bucket == null) return;
            int badge = _bucket.Badge + Pending;
            if (_label != null) _label.text = badge > 0 ? badge.ToString() : "";
            UpdateBadgeAnimation(badge);
            // Xô: Count (luật đã cộng cả cá đang bay) − Pending; giỏ: FishLeft (Count của giỏ luôn 0).
            if (_fish != null) _fish.Show(_bucket.Count + _bucket.FishLeft - Pending, _bucket.Color);
            if (_bucket.Color == null) return;
            _block.SetColor(BaseColor, _bucket.Color.Color);
            foreach (var r in _colorRenderers)
                if (r != null) r.SetPropertyBlock(_block);
        }

        private void UpdateBadgeAnimation(int badge)
        {
            bool changed = _shown >= 0 && badge != _shown;
            _shown = badge;
            if (_animator == null || !_animator.isActiveAndEnabled) return;
            _animator.SetBool(LowBool, badge > 0 && badge <= _lowBadge);
            if (changed) _animator.SetTrigger(PulseTrigger);
        }

        private void OnArrived()
        {
            if (!Animate) return;
            var boatView = GetComponentInParent<BoatBucketsView>();
            if (boatView == null || boatView.RampPoint == null) return;
            if (_arrive != null) StopCoroutine(_arrive);
            _arrive = StartCoroutine(Arrive(boatView, boatView.RampPoint.position));
        }

        // Ẩn tới khi chỗ trống thật (hình "Đầy!" của xô trước diễn xong), rồi bay vòng cung từ Ramp vào chỗ, lớn dần từ cỡ Ramp.
        private IEnumerator Arrive(BoatBucketsView boatView, Vector3 from)
        {
            SetVisible(false);
            while (boatView.IsSlotBusy(transform.parent)) yield return null;
            SetVisible(true);
            var start = transform.parent.InverseTransformPoint(from);
            float time = Mathf.Max(_config.BucketArriveTime, 1e-4f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                float e = 1f - (1f - t) * (1f - t);
                transform.localPosition = Vector3.Lerp(start, Vector3.zero, e) + Vector3.up * (_arriveArc * Mathf.Sin(t * Mathf.PI));
                transform.localScale = Vector3.one * Mathf.Lerp(_rampScale, 1f, e);
                yield return null;
            }
            ResetPose();
            _arrive = null;
            if (_arrivedEvent != null) _arrivedEvent.Raise();
        }

        private void ResetPose()
        {
            transform.localPosition = Vector3.zero;
            transform.localScale = Vector3.one;
            SetVisible(true);
        }

        private void SetVisible(bool visible)
        {
            if (Visual != null) Visual.gameObject.SetActive(visible);
            if (_label != null) _label.gameObject.SetActive(visible);
        }
    }
}
