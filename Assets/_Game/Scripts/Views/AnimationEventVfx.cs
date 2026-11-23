using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Cho Animation Event bật hạt: đặt cùng GameObject với Animator, event gọi PlayVfx(chỉ số).
    /// Dùng khi clip cần hạt đúng khung hình (phao câu chìm → gợn nước).</summary>
    public class AnimationEventVfx : MonoBehaviour
    {
        [Tooltip("Hạt theo chỉ số mà Animation Event truyền vào.")]
        [SerializeField] private ParticleSystem[] _vfx;

        /// <summary>Gọi từ Animation Event.</summary>
        public void PlayVfx(int index)
        {
            if (_vfx == null || index < 0 || index >= _vfx.Length || _vfx[index] == null)
            {
                Debug.LogError($"AnimationEventVfx: không có hạt số {index}.", this);
                return;
            }
            _vfx[index].Play(true);
        }
    }
}
