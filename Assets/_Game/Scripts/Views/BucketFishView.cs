using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Cá mini bơi vòng trên mặt nước trong xô/giỏ (PF_BucketFish): hiện bao nhiêu con theo số cá đang ở trong,
    /// tô màu cá. Mỗi con là một trục xoay có Animator (AC_BucketFish) riêng nên lệch nhịp. Chỉ hiển thị.</summary>
    public class BucketFishView : MonoBehaviour
    {
        [Tooltip("Các trục xoay, mỗi trục mang một cá mini; số con hiện tối đa = số phần tử.")]
        [SerializeField] private GameObject[] _swimmers = new GameObject[0];

        private Renderer[] _renderers;
        private FishColor _color;

        private void Awake() => CacheRenderers();

        /// <summary>Hiện `count` con (cắt về 0…số trục) màu `color`.</summary>
        public void Show(int count, FishColor color)
        {
            if (_renderers == null) CacheRenderers();
            if (color != _color) ApplyColor(color);
            for (int i = 0; i < _swimmers.Length; i++)
                if (_swimmers[i] != null && _swimmers[i].activeSelf != (i < count)) _swimmers[i].SetActive(i < count);
        }

        private void CacheRenderers()
        {
            _renderers = new Renderer[_swimmers.Length];
            for (int i = 0; i < _swimmers.Length; i++)
                if (_swimmers[i] != null) _renderers[i] = _swimmers[i].GetComponentInChildren<Renderer>(true);
        }

        private void ApplyColor(FishColor color)
        {
            _color = color;
            var material = color != null ? color.Material : null;
            if (material == null) return;
            foreach (var r in _renderers)
                if (r != null) r.sharedMaterial = material;
        }
    }
}
