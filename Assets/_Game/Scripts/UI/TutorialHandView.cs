using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình của hướng dẫn tương tác: lớp tối nhiều lỗ sáng (bước bắt buộc), bàn tay ở lỗ chính, bong bóng chữ.
    /// Lỗ = Hole_i (vòng tròn ghi stencil, viền mờ là con Feather dùng UI_Spotlight) + Erase_i (xoá stencil sau Dim).
    /// Bám theo vật mỗi khung (tàu lắc, camera vừa khung lúc mở màn). Chỉ hiển thị.</summary>
    public class TutorialHandView : MonoBehaviour
    {
        [Tooltip("Camera nhìn bàn chơi (đổi toạ độ vật → màn hình).")]
        [SerializeField] private Camera _camera;
        [Tooltip("RectTransform phủ cả canvas, tâm ở giữa; cha của các phần dưới (neo giữa).")]
        [SerializeField] private RectTransform _area;

        [Header("Lớp tối (bước bắt buộc)")]
        [Tooltip("Gốc lớp tối: Holes → Dim → Erasers.")]
        [SerializeField] private GameObject _shade;
        [Tooltip("Lỗ sáng (Hole_i, con Feather). Lỗ 0 = vật chính; còn lại = TutorialStep.Also.")]
        [SerializeField] private RectTransform[] _holes = new RectTransform[0];
        [Tooltip("Xoá stencil của từng lỗ (cùng thứ tự _holes), vẽ sau Dim.")]
        [SerializeField] private RectTransform[] _erasers = new RectTransform[0];
        [Tooltip("Phần lõi tròn (ghi stencil) / cạnh Feather: nhỏ hơn chỗ UI_Spotlight đặc hẳn (0.47) để không hở viền.")]
        [SerializeField, Range(0.1f, 1f)] private float _coreFraction = 0.44f;
        [Tooltip("Đường kính phần trong suốt của UI_Spotlight / cạnh ảnh.")]
        [SerializeField, Range(0.1f, 1f)] private float _holeFraction = 0.39f;
        [Tooltip("Bàn tay nhấp: gốc đặt ở vật, con Icon chạy Animator lặp.")]
        [SerializeField] private RectTransform _hand;
        [Tooltip("Hình bàn tay (con của Hand): chạm trúng nó = chạm vật được chỉ.")]
        [SerializeField] private RectTransform _handIcon;

        [Header("Bong bóng chữ")]
        [SerializeField] private RectTransform _bubble;
        [Tooltip("Thân bong bóng (đuôi ở dưới): lật dọc khi bong bóng nằm dưới vật để đuôi chỉ lên.")]
        [SerializeField] private RectTransform _bubbleBody;
        [SerializeField] private TMP_Text _bubbleText;
        [Tooltip("Khoảng hở giữa lỗ sáng và bong bóng (px).")]
        [SerializeField, Min(0f)] private float _bubbleGap = 40f;
        [Tooltip("Lề trái/phải giữ bong bóng trong màn hình (px).")]
        [SerializeField, Min(0f)] private float _margin = 40f;
        [Tooltip("OutsideBoard: dải dưới cùng dành cho khay booster (px từ mép dưới canvas) — bong bóng dưới bàn không lấn vào.")]
        [SerializeField, Min(0f)] private float _bottomReserve = 380f;
        [Tooltip("OutsideBoard khi dưới bàn hết chỗ: mép trên bong bóng cách mép trên canvas (px) — ngay dưới tên màn.")]
        [SerializeField, Min(0f)] private float _topReserve = 250f;

        private readonly List<Transform> _targets = new List<Transform>();
        private readonly List<Vector3> _offsets = new List<Vector3>();
        private readonly List<Vector2> _sizes = new List<Vector2>();
        // Lỗ của từng vật: vật chồng lên lỗ đã có thì gộp vào lỗ đó (stencil chỉ cho mỗi điểm thuộc một lỗ).
        private readonly List<int> _holeOf = new List<int>();
        private int _holeCount;
        private float _radius;
        private TutorialSide _side;
        private Vector3 _boardBottom;

        private void Awake() => Hide();

        /// <summary>Vật chính (lỗ 0, bàn tay, bong bóng). `boardBottom`: điểm thế giới ở mép dưới bàn (Side = OutsideBoard).</summary>
        public void Show(Transform target, TutorialStep step, Vector3 boardBottom)
        {
            ClearSpots();
            _radius = step.Radius;
            _side = step.Side;
            _boardBottom = boardBottom;
            _shade.SetActive(step.Gate);
            _hand.gameObject.SetActive(step.Gate && step.WaitsForTap);
            _bubble.gameObject.SetActive(step.Text.Length > 0);
            _bubbleText.text = step.Text;
            // Cỡ bong bóng (ContentSizeFitter) chỉ cập nhật trước khi vẽ → tính ngay để khung đầu không đặt lệch.
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
            // Bước gợi ý (tàu, Ramp) đặt bong bóng theo gốc vật; bước bắt buộc lấy tâm khối hình (thùng gốc ở ô dưới trái).
            AddSpot(target, new Vector2(2f * _radius, 2f * _radius), step.Gate);
            enabled = true;
            Follow();
        }

        /// <summary>Lỗ sáng phụ (gọi sau Show); trả chỉ số vật (cho CoversSpot). Chồng lỗ đã có / hết lỗ dựng sẵn thì gộp.</summary>
        public int AddSpot(Transform target, Vector2 size, bool center = true)
        {
            _targets.Add(target);
            _offsets.Add(center && !(target is RectTransform) ? CenterOffset(target) : Vector3.zero);
            _sizes.Add(size);
            int spot = _targets.Count - 1;
            int hole = OverlappingHole(spot);
            if (hole < 0 && _holeCount >= _holes.Length) hole = _holeCount - 1;
            if (hole < 0)
            {
                hole = _holeCount++;
                _holes[hole].gameObject.SetActive(true);
                _erasers[hole].gameObject.SetActive(true);
            }
            _holeOf.Add(hole);
            Follow();
            return spot;
        }

        public void Hide()
        {
            ClearSpots();
            enabled = false;
            _shade.SetActive(false);
            _hand.gameObject.SetActive(false);
            _bubble.gameObject.SetActive(false);
        }

        /// <summary>Tia chạm rơi vào lỗ chính hoặc trúng bàn tay (bàn tay che cá nên chạm vào nó phải được tính).</summary>
        public bool Covers(Ray ray)
        {
            if (_targets.Count == 0 || _camera == null) return false;
            // shortcut: gốc tia = điểm chạm trên màn hình chỉ đúng với camera trực giao (camera game); đổi camera phối cảnh thì truyền toạ độ chạm.
            Vector2 screen = _camera.WorldToScreenPoint(ray.origin);
            return OnHand(screen) || (_holeOf.Count > 0 && InHole(_holeOf[0], screen));
        }

        /// <summary>Tia chạm rơi vào lỗ chứa vật thứ `spot` (lỗ phụ chạm được).</summary>
        public bool CoversSpot(int spot, Ray ray)
        {
            if (spot < 0 || spot >= _holeOf.Count || _camera == null) return false;
            return InHole(_holeOf[spot], _camera.WorldToScreenPoint(ray.origin));
        }

        /// <summary>TutorialDim: điểm màn hình lọt qua lớp tối (trong một lỗ hoặc trên bàn tay) → chạm xuống bàn.</summary>
        public bool Passes(Vector2 screen)
        {
            if (OnHand(screen)) return true;
            for (int i = 0; i < _holeCount; i++)
                if (InHole(i, screen)) return true;
            return false;
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (_targets.Count == 0 || _camera == null) return;
            for (int h = 0; h < _holeCount; h++) FitHole(h);
            var main = PositionOf(0);
            _hand.anchoredPosition = main;
            PlaceBubble(main);
        }

        // Vật trên HUD (canvas Overlay): vị trí đã là toạ độ màn hình.
        private Vector2 PositionOf(int i)
        {
            var t = _targets[i];
            if (t == null) return Vector2.zero;
            return ToLocal(t is RectTransform ? t.position : _camera.WorldToScreenPoint(t.position + _offsets[i]));
        }

        private Rect SpotRect(int i) => new Rect(PositionOf(i) - _sizes[i] * 0.5f, _sizes[i]);

        // Vật mới chồng lên lỗ nào đã có (so khung chữ nhật của lỗ thấy được).
        private int OverlappingHole(int spot)
        {
            var r = SpotRect(spot);
            for (int s = 0; s < spot; s++)
                if (SpotRect(s).Overlaps(r)) return _holeOf[s];
            return -1;
        }

        // Lỗ bao mọi vật của nó: một vật = đúng cỡ vật; nhiều vật = bầu dục quanh khung chung (×1.2: đủ bao các vòng
        // của vật nằm cạnh nhau, không lan sang vật bên cạnh như bầu dục ngoại tiếp ×√2).
        private void FitHole(int hole)
        {
            Rect box = default;
            int n = 0;
            for (int i = 0; i < _targets.Count; i++)
            {
                if (_holeOf[i] != hole) continue;
                box = n++ == 0 ? SpotRect(i) : Union(box, SpotRect(i));
            }
            _holes[hole].anchoredPosition = _erasers[hole].anchoredPosition = box.center;
            SizeHole(hole, n > 1 ? box.size * 1.2f : box.size);
        }

        private static Rect Union(Rect a, Rect b) =>
            Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        // Lõi tròn (ghi stencil) nhỏ hơn Feather; phần trong suốt của Feather = cỡ lỗ người chơi thấy.
        private void SizeHole(int i, Vector2 size)
        {
            var feather = size / _holeFraction;
            var core = feather * _coreFraction;
            _holes[i].sizeDelta = core;
            _erasers[i].sizeDelta = core;
            ((RectTransform)_holes[i].GetChild(0)).sizeDelta = feather;
        }

        // Trong lỗ thấy được (bầu dục theo cỡ lỗ).
        private bool InHole(int i, Vector2 screen)
        {
            var d = ToLocal(screen) - _holes[i].anchoredPosition;
            var half = _holes[i].sizeDelta / _coreFraction * _holeFraction * 0.5f;
            return (d.x * d.x) / (half.x * half.x) + (d.y * d.y) / (half.y * half.y) <= 1f;
        }

        private bool OnHand(Vector2 screen) =>
            _hand.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(_handIcon, screen, null);

        private void ClearSpots()
        {
            _targets.Clear();
            _offsets.Clear();
            _sizes.Clear();
            _holeOf.Clear();
            _holeCount = 0;
            foreach (var h in _holes) h.gameObject.SetActive(false);
            foreach (var e in _erasers) e.gameObject.SetActive(false);
        }

        // Phía trên / bên phải: đuôi (góc dưới trái) chỉ xuống; phía dưới: lật thân để đuôi chỉ lên.
        private void PlaceBubble(Vector2 at)
        {
            var size = _bubble.rect.size;
            bool below = _side == TutorialSide.Below || (_side == TutorialSide.Auto && at.y >= 0f);
            float dy = _radius + _bubbleGap + size.y * 0.5f;
            var pos = new Vector2(at.x, at.y + (below ? -dy : dy));
            if (_side == TutorialSide.Right) pos = new Vector2(at.x + _radius + _bubbleGap + size.x * 0.5f, at.y + size.y * 0.5f);
            if (_side == TutorialSide.OutsideBoard) pos = new Vector2(at.x, OutsideBoardY(size.y, out below));
            float maxX = Mathf.Max(0f, _area.rect.width * 0.5f - size.x * 0.5f - _margin);
            _bubble.anchoredPosition = new Vector2(Mathf.Clamp(pos.x, -maxX, maxX), pos.y);
            if (_bubbleBody != null) _bubbleBody.localScale = new Vector3(1f, below ? -1f : 1f, 1f);
        }

        // Ngay dưới mép dưới bàn nếu còn chỗ trên khay booster, không thì dưới tên màn (đuôi chỉ xuống).
        private float OutsideBoardY(float height, out bool below)
        {
            float half = _area.rect.height * 0.5f;
            float underBoard = ToLocal(_camera.WorldToScreenPoint(_boardBottom)).y - height * 0.5f;
            below = underBoard - height * 0.5f >= -half + _bottomReserve;
            return below ? underBoard : half - _topReserve - height * 0.5f;
        }

        // Tâm khối hình của vật: thùng nhiều ô có gốc ở ô dưới trái, băng phủ nhiều ô. Chỉ MeshRenderer (bỏ hạt).
        private static Vector3 CenterOffset(Transform target)
        {
            var renderers = target.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) return Vector3.zero;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds.center - target.position;
        }

        private Vector2 ToLocal(Vector3 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, screen, null, out var local);
            return local;
        }
    }
}
