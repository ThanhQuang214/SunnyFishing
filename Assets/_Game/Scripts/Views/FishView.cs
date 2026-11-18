using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình của cá: màu theo FishColor (thấy ngay trong Editor), quay theo hải lưu, ẩn khi vào xô.
    /// Giai đoạn 2B: chưa có animation bay (giai đoạn 4).</summary>
    [RequireComponent(typeof(Fish))]
    public class FishView : ItemView
    {
        private Fish _fish;
        private Current _current;

        private void Awake()
        {
            _fish = GetComponent<Fish>();
            _current = GetComponentInParent<Current>();
            _fish.Taken += OnTaken;
            if (_current != null) _current.Rotated += Face;
        }

        private void OnDestroy()
        {
            if (_fish != null) _fish.Taken -= OnTaken;
            if (_current != null) _current.Rotated -= Face;
        }

        private void OnEnable() => Face();

        private void OnValidate()
        {
            if (!TryGetComponent(out _fish)) return;
            _fish.ColorChanged -= ApplyColor;
            _fish.ColorChanged += ApplyColor;
            ApplyColor();
        }

        private void OnTaken(Bucket bucket) => gameObject.SetActive(false);

        private void Face()
        {
            if (_current == null || Visual == null) return;
            var d = _current.DirAt(_fish.Origin);
            Visual.localRotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
        }

        private void ApplyColor()
        {
            if (_fish == null || Visual == null || _fish.Color == null) return;
            var material = _fish.Color.Material;
            if (material == null) return;
            foreach (var r in Visual.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != material) r.sharedMaterial = material;
        }
    }
}
