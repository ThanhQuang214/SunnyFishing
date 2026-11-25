using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Mặt nạ "chỗ có vật nổi" cho SG_Water (WaterSurface.hlsl: viền bọt + hơi tối quanh cá, thùng, băng, đá): mỗi ô
    /// lưới vài điểm ảnh, dựng lại sau mỗi nước / hoàn tác / sinh màn (LevelSession.Changed) và đổi mờ dần cho kịp cá bơi đi.
    /// Đặt qua MaterialPropertyBlock lên mặt nước (không đổi material, không dùng biến toàn cục).</summary>
    public class WaterContactView : MonoBehaviour
    {
        private static readonly int MaskId = Shader.PropertyToID("_ContactMask");
        private static readonly int RectId = Shader.PropertyToID("_ContactRect");

        [Tooltip("Phiên chơi (PF_Systems trong scene).")]
        [SerializeField] private LevelSession _session;

        [Tooltip("Số điểm ảnh mặt nạ trên một ô lưới.")]
        [SerializeField, Range(1, 8)] private int _texelsPerCell = 4;

        [Tooltip("Thời gian viền bọt đổi chỗ (giây) — khớp lúc cá bơi đi / lặn.")]
        [SerializeField, Min(0f)] private float _fadeTime = 0.35f;

        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private Texture2D _texture;
        private byte[] _shown, _from, _to;
        private RectInt _bounds;
        private Coroutine _fade;

        private void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if (_session != null) _session.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (_session != null) _session.Changed -= Refresh;
        }

        private void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }

        private void Refresh()
        {
            var ctx = _session.Context;
            if (ctx == null || ctx.Board == null || _renderer == null) return;
            bool fresh = _texture == null || !ctx.Board.Bounds.Equals(_bounds);
            if (fresh) Allocate(ctx.Board);
            Fill(ctx.Board);
            if (_fade != null) StopCoroutine(_fade);
            bool instant = fresh || _fadeTime <= 0f || _session.Config.InstantMode || !isActiveAndEnabled;
            _fade = instant ? null : StartCoroutine(Fade());
            if (instant) Show(1f);
        }

        // Mặt nạ phủ lưới + 1 ô viền mỗi phía (bọt quanh vật ở mép lưới không bị cắt).
        private void Allocate(Board board)
        {
            _bounds = board.Bounds;
            int w = (_bounds.width + 2) * _texelsPerCell, h = (_bounds.height + 2) * _texelsPerCell;
            if (_texture != null) Destroy(_texture);
            _texture = new Texture2D(w, h, TextureFormat.R8, false)
            {
                name = "WaterContactMask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            (_shown, _from, _to) = (new byte[w * h], new byte[w * h], new byte[w * h]);
            float cell = board.transform.lossyScale.x;
            var corner = board.WorldOf(_bounds.min - Vector2Int.one) - new Vector3(cell, 0f, cell) * 0.5f;
            _renderer.GetPropertyBlock(_block);
            _block.SetTexture(MaskId, _texture);
            _block.SetVector(RectId, new Vector4(corner.x, corner.z, 1f / ((_bounds.width + 2) * cell), 1f / ((_bounds.height + 2) * cell)));
            _renderer.SetPropertyBlock(_block);
        }

        private void Fill(Board board)
        {
            System.Array.Copy(_shown, _from, _shown.Length);
            System.Array.Clear(_to, 0, _to.Length);
            foreach (var item in board.Items)
            {
                if (!item.OnBoard || !item.BlocksCell) continue;
                for (int i = 0; i < item.Cells.Length; i++) FillCell(item.Cell(i));
            }
        }

        private void FillCell(Vector2Int cell)
        {
            int k = _texelsPerCell, stride = _texture.width;
            int x0 = (cell.x - _bounds.xMin + 1) * k, y0 = (cell.y - _bounds.yMin + 1) * k;
            if (x0 < 0 || y0 < 0 || x0 + k > stride || y0 + k > _texture.height) return;
            for (int y = y0; y < y0 + k; y++)
                for (int x = x0; x < x0 + k; x++) _to[y * stride + x] = 255;
        }

        private IEnumerator Fade()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / _fadeTime)
            {
                Show(t);
                yield return null;
            }
            Show(1f);
            _fade = null;
        }

        private void Show(float t)
        {
            for (int i = 0; i < _shown.Length; i++) _shown[i] = (byte)Mathf.Lerp(_from[i], _to[i], t);
            _texture.SetPixelData(_shown, 0);
            _texture.Apply(false);
        }
    }
}
