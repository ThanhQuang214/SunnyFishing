using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Cho nhiều bản cùng prefab (hải âu) không chạy animation cùng nhịp: lúc bật, nhảy tới thời điểm
    /// ngẫu nhiên của trạng thái đầu và đặt tốc độ ngẫu nhiên trong khoảng.</summary>
    [RequireComponent(typeof(Animator))]
    public class RandomAnimatorStart : MonoBehaviour
    {
        [Tooltip("Khoảng tốc độ Animator (nhỏ nhất, lớn nhất).")]
        [SerializeField] private Vector2 _speedRange = new Vector2(0.85f, 1.15f);

        private void OnEnable()
        {
            var animator = GetComponent<Animator>();
            animator.speed = Random.Range(_speedRange.x, _speedRange.y);
            var state = animator.GetCurrentAnimatorStateInfo(0);
            animator.Play(state.fullPathHash, 0, Random.value);
        }
    }
}
