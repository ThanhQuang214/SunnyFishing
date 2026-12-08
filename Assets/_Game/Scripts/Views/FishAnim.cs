using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Tăng độ quẫy đuôi của cá (shader SG_Fish, thuộc tính _WagBoost) qua MaterialPropertyBlock: bay, bơi, về nghỉ.
    /// Cá nghỉ không mang block để chung material, giữ SRP Batcher. Chỉ hiển thị.</summary>
    public class FishAnim
    {
        private static readonly int WagBoost = Shader.PropertyToID("_WagBoost");
        private const float SwimBoost = 0.6f;
        private const float FlyBoost = 1f;

        private readonly Renderer _renderer;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public FishAnim(Renderer renderer) => _renderer = renderer;

        public void Fly() => SetBoost(FlyBoost);

        public void Swim() => SetBoost(SwimBoost);

        // Xoá block (không đặt boost 0) để cá nghỉ quay lại batch chung.
        public void Reset()
        {
            if (_renderer != null) _renderer.SetPropertyBlock(null);
        }

        private void SetBoost(float value)
        {
            if (_renderer == null) return;
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(WagBoost, value);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
