using System.Collections;
using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình một xô/giỏ vừa rời tàu (chỉ để xem, không có Bucket): đứng ở chỗ cũ, nguyên cỡ, tới khi mọi cá đang bay tới
    /// đã rơi vào (Catch) — hoặc hết giờ chờ phòng hờ — rồi diễn AC_BucketGhost "Full": nảy + chữ "Đầy!" + sao, giữ một nhịp,
    /// xoay một vòng, POP (Animation Event gọi Pop → VFX_Pop). Giỏ hết cá: không chữ, không sao. Dùng lại hình của QueueItemView.</summary>
    [RequireComponent(typeof(QueueItemView))]
    public class BucketGhostView : MonoBehaviour
    {
        private static readonly int FullTrigger = Animator.StringToHash("Full");

        /// <summary>Một lượt xô rời tàu: xô, view của nó và số cá còn đang bay tới.</summary>
        public readonly struct Visit
        {
            public readonly Bucket Bucket;
            public readonly BucketView View;
            public readonly int Pending;

            public Visit(Bucket bucket, BucketView view, int pending)
            {
                Bucket = bucket;
                View = view;
                Pending = pending;
            }
        }

        [Tooltip("Chữ trên đầu xô khi đầy.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("Chữ hiện khi xô đầy (font tạm chưa có dấu ✓).")]
        [SerializeField] private string _fullText = "Đầy!";

        [Tooltip("Sao toả ra lúc xô đầy (VFX_Stars to).")]
        [SerializeField] private ParticleSystem _stars;

        [Tooltip("Bụi nước + sao bung ra lúc POP (VFX_Pop).")]
        [SerializeField] private ParticleSystem _pop;

        [Tooltip("Giữ thêm sau POP để hạt kịp tan (giây).")]
        [SerializeField, Min(0f)] private float _linger = 0.4f;

        [Tooltip("Cá mini bơi trong xô (BucketLook/PF_BucketFish); thêm dần khi cá cuối rơi vào.")]
        [SerializeField] private BucketFishView _fish;

        [Tooltip("Phát lúc xô bắt đầu nảy \"Đầy!\" (rung camera, tàu chòng chành, sau này: tiếng, rung máy).")]
        [SerializeField] private GameEvent _filledEvent;

        private int _inside;
        private FishColor _fishColor;

        private QueueItemView _look;
        private Animator _animator;
        private Coroutine _run;
        private int _pending;

        /// <summary>Còn chiếm chỗ trên tàu (chờ cá hoặc đang diễn, chưa POP).</summary>
        public bool Busy { get; private set; }
        public BucketView Owner { get; private set; }
        public int Session { get; private set; }

        private void Awake()
        {
            _look = GetComponent<QueueItemView>();
            _animator = GetComponent<Animator>();
        }

        /// <summary>Diễn ở chỗ `slot`: chờ cá (tối đa `timeout` giây) rồi diễn "Full" trong `fullTime` giây.</summary>
        public void Play(Visit visit, Transform slot, float timeout, float fullTime)
        {
            transform.SetParent(slot, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            gameObject.SetActive(true);
            var b = visit.Bucket;
            _look.Show(b is Basket basket ? new QueueEntry(basket) : new QueueEntry(b.Color, b.Capacity));
            if (_label != null) _label.text = "";
            (Owner, Session, _pending, Busy) = (visit.View, visit.View != null ? visit.View.Session : -1, visit.Pending, true);
            (_inside, _fishColor) = (b.Count + b.FishLeft, b.Color);
            ShowFish();
            _run = StartCoroutine(Run(b.CountsAsFilled, timeout, fullTime));
        }

        /// <summary>Một cá đang bay tới vừa rơi vào.</summary>
        public void Catch()
        {
            _pending--;
            ShowFish();
        }

        private void ShowFish()
        {
            if (_fish != null) _fish.Show(_inside - _pending, _fishColor);
        }

        /// <summary>Animation Event của A_BucketGhost_Full lúc xô bung.</summary>
        public void Pop()
        {
            if (_pop != null) _pop.Play(true);
        }

        /// <summary>Huỷ ngay (hoàn tác).</summary>
        public void Stop()
        {
            if (_run != null) StopCoroutine(_run);
            _run = null;
            Busy = false;
            gameObject.SetActive(false);
        }

        private IEnumerator Run(bool filled, float timeout, float fullTime)
        {
            // Chờ ít nhất một khung hình: bot/gợi ý mô phỏng nước rồi hoàn tác ngay trong khung đó → không phát sự kiện giả.
            yield return null;
            for (float t = 0f; _pending > 0 && t < timeout; t += Time.deltaTime) yield return null;
            if (filled && _label != null) _label.text = _fullText;
            if (filled && _stars != null) _stars.Play(true);
            if (filled && _filledEvent != null) _filledEvent.Raise();
            if (_animator != null) _animator.SetTrigger(FullTrigger);
            yield return new WaitForSeconds(fullTime);
            Busy = false;
            yield return new WaitForSeconds(_linger);
            _run = null;
            gameObject.SetActive(false);
        }
    }
}
