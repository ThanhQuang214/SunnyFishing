using System;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Ô mục tiêu (GAME_DESIGN luật 13): chỉ nhận cá thả từ giỏ đúng màu; cá đúng màu rơi vào → sáng vĩnh viễn.
    /// Còn ô chưa sáng thì chưa thắng (FillTargets). Hoàn tác trả lại trạng thái sáng.</summary>
    public class TargetCell : Zone
    {
        [Tooltip("Màu cá cần thả vào ô.")]
        [SerializeField] private FishColor _color;

        private bool _lit;

        public FishColor Color => _color;
        public bool Lit => _lit;

        /// <summary>Vừa sáng do cá rơi vào (phát trước Changed). View diễn hiệu ứng.</summary>
        public event Action LitUp;

        /// <summary>Trạng thái đổi (sáng, dựng màn, hoàn tác).</summary>
        public event Action Changed;

        /// <summary>LevelBuilder đặt màu từ LevelData.</summary>
        public void SetColor(FishColor color)
        {
            _color = color;
            Changed?.Invoke();
        }

        public override int DropRank(FishColor color)
        {
            if (color != _color) return -1;
            return _lit ? 0 : 1;
        }

        public override void OnFishDropped(Fish fish)
        {
            if (_lit || fish.Color != _color) return;
            _lit = true;
            LitUp?.Invoke();
            Changed?.Invoke();
        }

        public override bool GoalPending => OnBoard && !_lit;

        public override object Save() => new TargetState(base.Save(), _lit);

        public override void Load(object state)
        {
            var s = (TargetState)state;
            base.Load(s.Base);
            _lit = s.Lit;
            Changed?.Invoke();
        }

        private readonly struct TargetState
        {
            public readonly object Base;
            public readonly bool Lit;

            public TargetState(object b, bool lit)
            {
                Base = b;
                Lit = lit;
            }
        }
    }
}
