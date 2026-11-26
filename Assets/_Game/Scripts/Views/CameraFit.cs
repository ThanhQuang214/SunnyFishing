using UnityEngine;

namespace SunnyFishing
{
    /// <summary>
    /// Camera orthographic tự vừa khung lưới + tàu của màn đang chơi (lưới tới 22×22).
    /// Gọi Fit() từ GameEventListener của EV_LevelStarted. Giữ góc nghiêng và độ sâu camera, chỉ đổi cỡ + dời ngang/dọc.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFit : MonoBehaviour
    {
        [Header("Nội dung cần thấy")]
        [Tooltip("Gốc chứa màn đang chơi (khung, cá, vật cản).")]
        [SerializeField] private Transform _levelRoot;
        [Tooltip("Gốc chứa tàu (thân, cần câu, phao).")]
        [SerializeField] private Transform _boatRoot;

        [Header("Khoảng trống")]
        [Tooltip("Lề quanh nội dung (m, theo khung nhìn camera).")]
        [SerializeField, Min(0f)] private float _padding = 0.5f;
        [Tooltip("Phần chiều cao màn hình dành cho HUD ở trên (0–0.4).")]
        [SerializeField, Range(0f, 0.4f)] private float _topReserve = 0.08f;
        [Tooltip("Phần chiều cao màn hình dành cho nút trợ giúp ở dưới (0–0.4).")]
        [SerializeField, Range(0f, 0.4f)] private float _bottomReserve = 0.14f;

        [Header("Đi theo khung nhìn")]
        [Tooltip("Đặt về điểm mặt nước ở giữa vùng chơi sau mỗi lần Fit, scale theo cỡ camera / cỡ nhỏ nhất (hải âu, vệt gió).")]
        [SerializeField] private Transform[] _followers;

        [Header("Giới hạn")]
        [Tooltip("Cỡ nhỏ nhất: màn ≤ 15 cột giữ cỡ này để cá to đều giữa các màn.")]
        [SerializeField, Min(1f)] private float _minSize = 14.5f;

        private Camera _camera;

        /// <summary>Sau mỗi lần Fit: khung chữ nhật nội dung (tàu + màn) theo trục camera (chỉ xoay, không dời) — SceneryView đặt bờ sát mép.</summary>
        public event System.Action<Vector2, Vector2> Fitted;

        private void Awake() => _camera = GetComponent<Camera>();

        /// <summary>Gọi khi mở màn (UnityEvent). Màn cũ đã bị ẩn nên chỉ tính renderer đang hiện (trừ hạt).</summary>
        public void Fit()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            Quaternion toView = Quaternion.Inverse(transform.rotation);
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            Encapsulate(_levelRoot, toView, ref min, ref max);
            Encapsulate(_boatRoot, toView, ref min, ref max);
            if (min.x > max.x)
            {
                Debug.LogError("CameraFit: không có renderer nào để canh.", this);
                return;
            }
            float size = SizeFor(max - min);
            Place((min + max) * 0.5f, size, toView);
            _camera.orthographicSize = size;
            MoveFollowers(size);
            Fitted?.Invoke(min, max);
        }

        // Điểm mặt nước (y = 0) mà tâm màn hình nhìn xuống; khung nhìn to hơn → đường bay to theo.
        private void MoveFollowers(float size)
        {
            if (_followers == null) return;
            var ray = new Ray(transform.position, transform.forward);
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return;
            var centre = ray.GetPoint(-ray.origin.y / ray.direction.y);
            foreach (var f in _followers)
            {
                if (f == null) continue;
                f.position = new Vector3(centre.x, f.position.y, centre.z);
                f.localScale = Vector3.one * (size / _minSize);
            }
        }

        private float SizeFor(Vector2 extent)
        {
            float usable = 1f - _topReserve - _bottomReserve;
            float byHeight = (extent.y * 0.5f + _padding) / usable;
            float byWidth = (extent.x * 0.5f + _padding) / _camera.aspect;
            return Mathf.Max(_minSize, byHeight, byWidth);
        }

        // Tâm nội dung rơi vào giữa vùng còn lại sau khi trừ HUD (trên) và nút (dưới).
        private void Place(Vector2 centre, float size, Quaternion toView)
        {
            float depth = (toView * transform.position).z;
            float y = centre.y - size * (_bottomReserve - _topReserve);
            transform.position = transform.rotation * new Vector3(centre.x, y, depth);
        }

        private static void Encapsulate(Transform root, Quaternion toView, ref Vector2 min, ref Vector2 max)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(false))
            {
                // Hạt (vòng sóng quanh tàu, gợn…) không phải nội dung cần thấy — bounds của chúng to và đổi theo thời gian.
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                Bounds b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = toView * Corner(b, i);
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
            }
        }

        private static Vector3 Corner(Bounds b, int i) => new Vector3(
            (i & 1) == 0 ? b.min.x : b.max.x,
            (i & 2) == 0 ? b.min.y : b.max.y,
            (i & 4) == 0 ? b.min.z : b.max.z);
    }
}
