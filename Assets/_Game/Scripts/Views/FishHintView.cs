using System.Collections;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Gợi ý trên một đàn: một nhịp gợn nước quanh cá khi đàn này nhận được cá thả ra biển từ giỏ đang chọn
    /// (SelectionView gọi qua FishView.Hint). Tách khỏi FishView để FishView không quá dài. Chỉ hiển thị.</summary>
    [RequireComponent(typeof(FishView))]
    public class FishHintView : MonoBehaviour
    {
        [Tooltip("Gợn 2 vòng trên mặt nước (cùng VFX_Ripple của FishView).")]
        [SerializeField] private ParticleSystem _ripple;

        [Tooltip("Con VFX của FishView: tắt sẵn, bật trong lúc gợn.")]
        [SerializeField] private GameObject _vfxRoot;

        private FishView _view;
        private Coroutine _hint;

        private void Awake() => _view = GetComponent<FishView>();

        /// <summary>Gợn một nhịp (bỏ qua khi cá đang bay).</summary>
        public void Play()
        {
            if (_view.Flying || _ripple == null || _vfxRoot == null || !isActiveAndEnabled) return;
            if (_hint != null) StopCoroutine(_hint);
            _hint = StartCoroutine(Ripple());
        }

        private IEnumerator Ripple()
        {
            _vfxRoot.SetActive(true);
            _ripple.Play(true);
            var main = _ripple.main;
            yield return new WaitForSeconds(main.duration + main.startLifetime.constantMax);
            _hint = null;
            // Đang bay thì VFX thuộc về chuyến bay, để FishView tắt.
            if (!_view.Flying) _vfxRoot.SetActive(false);
        }
    }
}
