using System.Collections;
using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình các ô đợi cá (WaitArea/Wait_i): hiện ô theo FishQueue.SlotCount (ô mới do Tiếp tục phồng ra),
    /// cá mini = cá đã nằm trong ô (cá đang bay tới hiện khi rơi vào: FishSlotView báo Expect/Land như BucketView),
    /// nhãn "số/sức chứa" theo luật, nảy khi ô đầy. Mở màn / hoàn tác đặt ngay, không diễn. Chỉ hiển thị.</summary>
    public class FishQueueView : MonoBehaviour
    {
        private const int MaxMini = 5;
        private const string SlotPrefix = "Wait_";

        [Tooltip("Thời gian phồng ô mới và nhịp nảy. Bật InstantMode → đổi ngay, không diễn.")]
        [SerializeField] private GameConfig _config;

        private readonly BucketFishView[] _mini = new BucketFishView[FishQueue.MaxSlots];
        private readonly TMP_Text[] _labels = new TMP_Text[FishQueue.MaxSlots];
        private readonly Transform[] _roots = new Transform[FishQueue.MaxSlots];
        private readonly Vector3[] _scale = new Vector3[FishQueue.MaxSlots];
        private readonly int[] _pending = new int[FishQueue.MaxSlots];
        private readonly int[] _held = new int[FishQueue.MaxSlots];
        private readonly bool[] _full = new bool[FishQueue.MaxSlots];
        private FishQueue _queue;

        private bool Animate => _config != null && !_config.InstantMode && isActiveAndEnabled;

        private void Awake()
        {
            _queue = GetComponentInParent<FishQueue>();
            if (_queue == null)
            {
                Debug.LogError("FishQueueView phải nằm trong PF_Boat (cạnh FishQueue).", this);
                return;
            }
            foreach (Transform child in transform)
            {
                if (!child.name.StartsWith(SlotPrefix) || !int.TryParse(child.name.Substring(SlotPrefix.Length), out int i)) continue;
                if (i < 0 || i >= _roots.Length) continue;
                _roots[i] = child;
                _scale[i] = child.localScale;
                _mini[i] = child.GetComponentInChildren<BucketFishView>(true);
                _labels[i] = child.GetComponentInChildren<TMP_Text>(true);
            }
            _queue.Changed += OnChanged;
            _queue.Loaded += OnLoaded;
            Refresh(false);
        }

        private void OnDestroy()
        {
            if (_queue == null) return;
            _queue.Changed -= OnChanged;
            _queue.Loaded -= OnLoaded;
        }

        // Tắt giữa chừng một hình diễn → trả cỡ gốc.
        private void OnDisable() => Refresh(false);

        /// <summary>FishSlotView: một cá sắp bay vào ô `slot` (luật đã đếm, hình chưa). False khi không diễn.</summary>
        public bool Expect(int slot)
        {
            if (!Animate || slot < 0 || slot >= _pending.Length) return false;
            _pending[slot]++;
            Refresh(true);
            return true;
        }

        /// <summary>FishSlotView: cá vừa rơi vào ô `slot`.</summary>
        public void Land(int slot)
        {
            if (_pending[slot] > 0) _pending[slot]--;
            Refresh(true);
        }

        /// <summary>FishSlotView: cá của ô `slot` đã được giao xô nhưng chưa cất cánh (đợi xô vào chỗ) → vẫn hiện trong ô.</summary>
        public void Hold(int slot)
        {
            if (slot < 0 || slot >= _held.Length) return;
            _held[slot]++;
            Refresh(true);
        }

        /// <summary>FishSlotView: cá đã cất cánh (hoặc bị huỷ).</summary>
        public void Release(int slot)
        {
            if (slot < 0 || slot >= _held.Length || _held[slot] <= 0) return;
            _held[slot]--;
            Refresh(true);
        }

        private void OnLoaded()
        {
            // Loaded bắn cả khi bot/gợi ý Load mô phỏng: _pending/_held thuộc FishSlotView (tự trả ở Clear) → chỉ làm tươi.
            Refresh(false);
        }

        private void OnChanged() => Refresh(true);

        private void Refresh(bool animate)
        {
            if (_queue == null) return;
            animate &= Animate;
            for (int i = 0; i < _roots.Length; i++)
                if (_roots[i] != null) RefreshSlot(i, animate);
        }

        private void RefreshSlot(int i, bool animate)
        {
            var root = _roots[i];
            bool active = i < _queue.SlotCount;
            if (active && !root.gameObject.activeSelf && animate) StartCoroutine(Pop(root, _scale[i]));
            else if (!animate || !active) root.localScale = _scale[i];
            if (root.gameObject.activeSelf != active) root.gameObject.SetActive(active);
            if (!active) return;
            int count = _queue.FishIn(i).Count;
            var color = _queue.ColorOf(i);
            if (_mini[i] != null) _mini[i].Show(Mathf.Min(Mathf.Max(0, count - _pending[i] + _held[i]), MaxMini), color);
            if (_labels[i] != null) _labels[i].text = (count + _held[i]) + "/" + _queue.Capacity;
            bool full = count >= _queue.Capacity;
            if (full && !_full[i] && animate && _labels[i] != null) StartCoroutine(Pulse(_labels[i].transform));
            _full[i] = full;
        }

        // Phồng ra với ease-out-back (vượt rồi về).
        private IEnumerator Pop(Transform root, Vector3 scale)
        {
            root.localScale = Vector3.zero;
            yield return Tween(_config.SlotPopTime, t => root.localScale = scale * EaseOutBack(t));
            root.localScale = scale;
        }

        private IEnumerator Pulse(Transform label)
        {
            var scale = label.localScale;
            yield return Tween(_config.SlotPopTime, t => label.localScale = scale * (1f + 0.3f * Mathf.Sin(t * Mathf.PI)));
            label.localScale = scale;
        }

        private static IEnumerator Tween(float time, System.Action<float> step)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(time, 1e-4f))
            {
                step(t);
                yield return null;
            }
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            float u = t - 1f;
            return 1f + (c1 + 1f) * u * u * u + c1 * u * u;
        }
    }
}
