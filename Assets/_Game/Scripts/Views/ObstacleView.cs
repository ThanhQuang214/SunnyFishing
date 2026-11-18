using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình của vật cản: số đếm, ẩn khi vỡ/tan. Giai đoạn 2B: chưa có animation Hit/Break (giai đoạn 4).</summary>
    [RequireComponent(typeof(Obstacle))]
    public class ObstacleView : ItemView
    {
        [Tooltip("Số đếm (để trống nếu vật cản không có số, ví dụ đá).")]
        [SerializeField] private TMP_Text _label;

        private Obstacle _obstacle;

        private void Awake()
        {
            _obstacle = GetComponent<Obstacle>();
            _obstacle.Changed += Refresh;
            _obstacle.Broken += OnBroken;
        }

        private void OnDestroy()
        {
            if (_obstacle == null) return;
            _obstacle.Changed -= Refresh;
            _obstacle.Broken -= OnBroken;
        }

        private void OnEnable() => Refresh();

        private void Refresh()
        {
            if (_label != null && _obstacle != null) _label.text = _obstacle.Count > 0 ? _obstacle.Count.ToString() : "";
        }

        private void OnBroken() => gameObject.SetActive(false);
    }
}
