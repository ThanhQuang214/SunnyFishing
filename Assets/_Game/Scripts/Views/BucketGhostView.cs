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

        /// <summary>Một lượt xô rời tàu: xô, view của nó, số cá còn đang bay tới và mức combo của nước vừa đi.</summary>
        public readonly struct Visit
        {
            public readonly Bucket Bucket;
            public readonly BucketView View;
            public readonly int Pending;
            public readonly int Combo;

            public Visit(Bucket bucket, BucketView view, int pending, int combo)
            {
                Bucket = bucket;
                View = view;
                Pending = pending;
                Combo = combo;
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

        [Header("Combo")]
        [Tooltip("Phát khi xô đầy đúng lúc combo đạt _comboSoundLevel (tiếng combo + nhịp zoom mạnh); combo cao hơn không phát lại.")]
        [SerializeField] private GameEvent _comboEvent;

        [Tooltip("Âm thanh combo chỉ tăng tới mức này (tiếng xô đầy cao dần tới đây rồi giữ nguyên).")]
        [SerializeField, Min(2)] private int _comboSoundLevel = 2;

        [Tooltip("Tiếng lúc POP (Animation Event Pop).")]
        [SerializeField] private RandomSound _popSound;

        [Tooltip("Tiếng xô đầy; combo n cao hơn n − 1 bán cung.")]
        [SerializeField] private RandomSound _fullSound;

        [Tooltip("Sao bắn thêm cho mỗi mức combo trên 1 (hiệu ứng mạnh dần).")]
        [SerializeField, Min(0)] private int _comboStars = 6;

        private int _inside;
        private FishColor _fishColor;

        private QueueItemView _look;
        private Animator _animator;
        private Coroutine _run;
        private int _pending;
        private int _combo;
        private BoatBucketsView _boat;

        /// <summary>Còn chiếm chỗ trên tàu (chờ cá hoặc đang diễn, chưa POP).</summary>
        public bool Busy { get; private set; }
        public int Seq { get; private set; }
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
            (_inside, _fishColor, _combo) = (b.Count + b.FishLeft, b.Color, visit.Combo);
            ShowFish();
            SetHidden(_boat != null && !_boat.IsFront(this));
            _run = StartCoroutine(Run(b.CountsAsFilled, timeout, fullTime));
        }

        /// <summary>BoatBucketsView gọi trước Play: số thứ tự để xếp hàng theo chỗ (hình sinh trước diễn trước).</summary>
        public void Join(BoatBucketsView boat, int seq) => (_boat, Seq) = (boat, seq);

        // Hình xếp hàng ẩn bằng cỡ 0 (vẫn Busy để xô sau đợi); Animator tắt để không ghi đè cỡ.
        private void SetHidden(bool hidden)
        {
            transform.localScale = hidden ? Vector3.zero : Vector3.one;
            if (_animator != null) _animator.enabled = !hidden;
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
            if (_popSound != null) _popSound.Play();
        }

        /// <summary>Huỷ ngay (hoàn tác).</summary>
        public void Stop()
        {
            if (_run != null) StopCoroutine(_run);
            _run = null;
            Busy = false;
            gameObject.SetActive(false);
        }

        private void ShowFull()
        {
            bool combo = _combo >= 2;
            if (_label != null) _label.text = combo ? $"{_fullText}\nx{_combo}" : _fullText;
            if (_stars != null) _stars.Play(true);
            if (_stars != null && combo) _stars.Emit(_comboStars * (_combo - 1));
            // Tiếng chỉ tăng tới _comboSoundLevel; combo dài hơn giữ nguyên tiếng, không phát tiếng combo lần nữa (đỡ dồn dập).
            if (_fullSound != null) _fullSound.PlayStep(Mathf.Clamp(_combo, 1, _comboSoundLevel) - 1);
            if (_filledEvent != null) _filledEvent.Raise();
            if (_combo == _comboSoundLevel && _comboEvent != null) _comboEvent.Raise();
        }

        private IEnumerator Run(bool filled, float timeout, float fullTime)
        {
            // Chờ ít nhất một khung hình: bot/gợi ý mô phỏng nước rồi hoàn tác ngay trong khung đó → không phát sự kiện giả.
            yield return null;
            // Hình cũ hơn ở cùng chỗ còn diễn → đứng ẩn đợi; giờ chờ cá chỉ tính từ lúc tới lượt.
            while (_boat != null && !_boat.IsFront(this)) yield return null;
            SetHidden(false);
            for (float t = 0f; _pending > 0 && t < timeout; t += Time.deltaTime) yield return null;
            if (filled) ShowFull();
            if (_animator != null) _animator.SetTrigger(FullTrigger);
            yield return new WaitForSeconds(fullTime);
            Busy = false;
            yield return new WaitForSeconds(_linger);
            _run = null;
            gameObject.SetActive(false);
        }
    }
}
