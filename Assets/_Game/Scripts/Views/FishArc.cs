using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Đường bay vòng cung của một cá từ chỗ đứng tới đích (FishView.Hop dùng): nội suy thẳng + độ cao theo
    /// đường cong GameConfig, thu nhỏ dần, đầu cá quay theo hướng bay.</summary>
    public class FishArc
    {
        private readonly Transform _root;
        private readonly Transform _visual;
        private readonly GameConfig _config;
        private Vector3 _from;
        private Vector3 _to;
        private Vector3 _scale;

        public FishArc(Transform root, Transform visual, GameConfig config)
        {
            _root = root;
            _visual = visual;
            _config = config;
        }

        /// <summary>Bay từ vị trí hiện tại tới `to`; `scale` = cỡ hình lúc đứng yên.</summary>
        public void Begin(Vector3 to, Vector3 scale)
        {
            _from = _root.position;
            _to = to;
            _scale = scale;
        }

        /// <summary>Đặt cá ở tiến độ t (0→1).</summary>
        public void Step(float t)
        {
            var before = _root.position;
            _root.position = Vector3.Lerp(_from, _to, t) + Vector3.up * (_config.FlyHeight.Evaluate(t) * _config.FlyPeak);
            _visual.localScale = _scale * _config.FlyScale.Evaluate(t);
            var step = _root.position - before;
            if (step.sqrMagnitude > 1e-6f) _visual.rotation = Quaternion.LookRotation(step);
        }
    }
}
