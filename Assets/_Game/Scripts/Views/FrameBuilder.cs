using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Khung gỗ quanh lưới (con Frame của LV_Base), dựng khi Board tính xong Bounds (ARCHITECTURE 5.1):
    /// rộng tối thiểu 15 ô (phao câu của tàu rơi trong khung), cạnh cách tâm ô ngoài cùng 0.575,
    /// mỗi cạnh = thanh 4 m (3 kiểu xoay vòng) + bù thanh 1 m, cột góc, đồ trang trí dưới cạnh S.</summary>
    public class FrameBuilder : MonoBehaviour
    {
        private const float EdgeOffset = 0.575f;
        private const float Inset = 0.08f;

        [Header("Mesh (SM_GridFrame_*, SM_Starfish, SM_Buoy)")]
        [SerializeField] private Mesh _corner;
        [SerializeField] private Mesh _rail;
        [Tooltip("Thanh 4 m theo thứ tự: Rail4, Rail4Weed, Rail4Star.")]
        [SerializeField] private Mesh[] _rail4 = new Mesh[3];
        [SerializeField] private Mesh _starfish;
        [SerializeField] private Mesh _buoy;
        [SerializeField] private Material _material;

        [Tooltip("Bề ngang khung tối thiểu tính theo số ô.")]
        [SerializeField, Min(1)] private int _minCells = 15;

        private Board _board;

        /// <summary>Hình chữ nhật mép trong khung (x, z theo toạ độ LV_Base); có sau khi Built.</summary>
        public Rect Area { get; private set; }
        public bool IsBuilt { get; private set; }

        /// <summary>Khung vừa dựng xong (CurrentView đặt dải mũi tên theo mép).</summary>
        public event System.Action Built;

        private void Awake()
        {
            _board = GetComponentInParent<Board>();
            if (_board != null) _board.Initialized += Build;
        }

        private void OnDestroy()
        {
            if (_board != null) _board.Initialized -= Build;
        }

        private void Build()
        {
            var b = _board.Bounds;
            float half = Mathf.Max(b.width, _minCells) * 0.5f - 0.5f + EdgeOffset;
            float cx = b.xMin + (b.width - 1) * 0.5f;
            float left = cx - half, right = cx + half;
            float bottom = b.yMin - EdgeOffset, top = b.yMax - 1 + EdgeOffset;
            BuildCorners(left, right, bottom, top);
            BuildEdge("S", new Vector3(left, 0, bottom), Vector3.right, right - left, 180f, 0);
            BuildEdge("N", new Vector3(right, 0, top), Vector3.left, right - left, 0f, 1);
            BuildEdge("W", new Vector3(left, 0, top), Vector3.back, top - bottom, 270f, 2);
            BuildEdge("E", new Vector3(right, 0, bottom), Vector3.forward, top - bottom, 90f, 0);
            BuildDecor(left, right, bottom);
            Area = Rect.MinMaxRect(left, bottom, right, top);
            IsBuilt = true;
            Built?.Invoke();
        }

        private void BuildCorners(float l, float r, float b, float t)
        {
            Piece("Corner_SW", _corner, new Vector3(l, 0, b), 0f, 1f);
            Piece("Corner_SE", _corner, new Vector3(r, 0, b), 90f, 1f);
            Piece("Corner_NE", _corner, new Vector3(r, 0, t), 180f, 1f);
            Piece("Corner_NW", _corner, new Vector3(l, 0, t), 270f, 1f);
        }

        // Từ góc `start` đi theo `dir`: các thanh 4 m (kiểu xoay vòng từ `firstStyle`), phần lẻ bù thanh 1 m.
        private void BuildEdge(string side, Vector3 start, Vector3 dir, float length, float yaw, int firstStyle)
        {
            int fill = Mathf.RoundToInt(length - 2 * Inset);
            int long4 = fill / 4;
            float at = Inset;
            for (int i = 0; i < long4; i++, at += 4f)
                Piece($"Rail_{side}_{i}", _rail4[(firstStyle + i) % _rail4.Length], start + dir * (at + 2f), yaw, 1f);
            for (int i = long4; i < long4 + fill % 4; i++, at += 1f)
                Piece($"Rail_{side}_{i}", _rail, start + dir * (at + 0.5f), yaw, 1f);
        }

        // Đồ trang trí rải dưới cạnh S; ngẫu nhiên theo cỡ lưới để mỗi màn khác nhau nhưng cố định.
        private void BuildDecor(float left, float right, float bottom)
        {
            var rng = new System.Random(_board.Bounds.width * 31 + _board.Bounds.height);
            Decor("Decor_Starfish_0", _starfish, left + 0.8f, bottom - 1.1f, rng);
            Decor("Decor_Buoy_1", _buoy, left + 2.3f, bottom - 1.45f, rng);
            Decor("Decor_Starfish_2", _starfish, right - 1.0f, bottom - 1.1f, rng);
            Decor("Decor_Starfish_3", _starfish, right - 2.6f, bottom - 1.5f, rng);
        }

        private void Decor(string name, Mesh mesh, float x, float z, System.Random rng)
        {
            float jitter = (float)rng.NextDouble() * 0.3f - 0.15f;
            float scale = 0.8f + (float)rng.NextDouble() * 0.3f;
            Piece(name, mesh, new Vector3(x + jitter, 0f, z + jitter), (float)rng.NextDouble() * 360f, scale);
        }

        private void Piece(string name, Mesh mesh, Vector3 pos, float yaw, float scale)
        {
            if (mesh == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
