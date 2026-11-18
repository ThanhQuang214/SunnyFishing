using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Hình của xô/giỏ: dải băng (Visual/Band) mang màu cá, nước bên trong luôn xanh biển;
    /// huy hiệu số cá còn cần (giỏ: số cá bên trong).
    /// Giai đoạn 2B: chưa có animation nhún/đầy (giai đoạn 4).</summary>
    [RequireComponent(typeof(Bucket))]
    public class BucketView : ItemView
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("Huy hiệu số.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("Phần mang màu cá (dải băng Visual/Band quanh thân).")]
        [SerializeField] private Renderer[] _colorRenderers = new Renderer[0];

        private Bucket _bucket;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _bucket = GetComponent<Bucket>();
            _block = new MaterialPropertyBlock();
            _bucket.Changed += Refresh;
        }

        private void OnDestroy()
        {
            if (_bucket != null) _bucket.Changed -= Refresh;
        }

        private void OnEnable() => Refresh();

        private void Refresh()
        {
            if (_bucket == null) return;
            if (_label != null) _label.text = _bucket.Badge > 0 ? _bucket.Badge.ToString() : "";
            if (_bucket.Color == null) return;
            _block.SetColor(BaseColor, _bucket.Color.Color);
            foreach (var r in _colorRenderers)
                if (r != null) r.SetPropertyBlock(_block);
        }
    }
}
