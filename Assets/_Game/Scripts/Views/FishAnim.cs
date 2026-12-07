using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Điều khiển Animator của cá (AC_Fish) cho FishView: bay, bơi, về dáng đứng yên. Chỉ hiển thị.</summary>
    public class FishAnim
    {
        private static readonly int SwimTrigger = Animator.StringToHash("Swim");
        private static readonly int FlyTrigger = Animator.StringToHash("Fly");
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int SwimState = Animator.StringToHash("Swim");
        private static readonly int IdleBoostState = Animator.StringToHash("IdleBoost");
        private const int IdleBoostLayer = 1;

        private readonly Animator _animator;

        public FishAnim(Animator animator) => _animator = animator;

        private bool Ready => _animator != null && _animator.isActiveAndEnabled;

        public void Fly()
        {
            if (_animator != null) _animator.SetTrigger(FlyTrigger);
        }

        // Vào Swim ở pha ngẫu nhiên để cả đàn không quẫy đuôi cùng nhịp.
        public void Swim()
        {
            if (Ready) _animator.CrossFade(SwimState, 0.05f, 0, Random.value);
        }

        // Về Idle ở thời điểm ngẫu nhiên trong vòng lặp để cả đàn không quẫy đuôi cùng nhịp; lớp cộng IdleBoost
        // (phóng biên độ Idle) phải cùng thời điểm, lệch pha thì đuôi bị triệt tiêu.
        public void Reset()
        {
            if (!Ready) return;
            _animator.ResetTrigger(SwimTrigger);
            _animator.ResetTrigger(FlyTrigger);
            float phase = Random.value;
            _animator.Play(IdleState, 0, phase);
            if (_animator.layerCount > IdleBoostLayer) _animator.Play(IdleBoostState, IdleBoostLayer, phase);
        }
    }
}
