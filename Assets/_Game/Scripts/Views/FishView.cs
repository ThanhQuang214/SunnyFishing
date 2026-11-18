using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình của cá. Khung giai đoạn 2A: áp material theo FishColor lên Visual để thấy ngay trong Editor.</summary>
    [RequireComponent(typeof(Fish))]
    public class FishView : ItemView
    {
        private Fish _fish;

        private void OnValidate()
        {
            if (!TryGetComponent(out _fish)) return;
            _fish.ColorChanged -= ApplyColor;
            _fish.ColorChanged += ApplyColor;
            ApplyColor();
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
