using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chạy kịch bản hướng dẫn tương tác (GAME_DESIGN luật 15): mỗi bước chỉ vào một vật, chờ nước đi / sự kiện / hết giờ.
    /// TutorialTrigger gọi Run/Stop; kênh sự kiện báo vào qua GameEventListener → Notify(kênh).</summary>
    public class TutorialGuide : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [Tooltip("Ghi thẻ đã xem khi xong kịch bản. Tắt component (test) = không ghi.")]
        [SerializeField] private ProgressStore _progress;
        [SerializeField] private TutorialHandView _view;
        [Tooltip("Chip lượt xoay trên HUD (PF_Hud/SafeArea/TurnChip) cho bước chỉ TurnChip.")]
        [SerializeField] private RectTransform _turnChip;
        [Tooltip("Kịch bản theo mã thẻ; mã không có ở đây thì TutorialTrigger mở popup như cũ.")]
        [SerializeField] private TutorialScript[] _scripts = new TutorialScript[0];

        private readonly List<TutorialScript> _queue = new List<TutorialScript>();
        private int _script, _step, _movesAtStep;
        private Component _target;
        private Coroutine _timer;
        private bool _tapped;
        private TutorialPoints _points;
        // Lỗ phụ chạm được của bước hiện tại: vật + chỉ số lỗ của nó trong TutorialHandView.
        private readonly List<(Component Target, int Spot)> _choices = new List<(Component Target, int Spot)>();

        public bool IsRunning => _script < _queue.Count;
        public TutorialStep CurrentStep => IsRunning ? _queue[_script].Steps[_step] : null;
        /// <summary>Vật bước hiện tại chỉ vào (test đọc).</summary>
        public Component Target => _target;
        /// <summary>Lỗ phụ chạm được của bước hiện tại (test đọc).</summary>
        public int ChoiceCount => _choices.Count;
        public Component Choice(int index) => _choices[index].Target;

        public bool Has(string id) => Find(id) != null;

        public void Run(IEnumerable<string> ids)
        {
            Stop();
            foreach (var id in ids)
            {
                var script = Find(id);
                if (script != null && script.Steps.Count > 0) _queue.Add(script);
            }
            if (_queue.Count == 0) return;
            _session.Changed += OnChanged;
            _step = -1;
            Advance();
        }

        public void Stop()
        {
            StopTimer();
            if (_session != null)
            {
                _session.Changed -= OnChanged;
                _session.TapGate = null;
            }
            if (_view != null) _view.Hide();
            _queue.Clear();
            _choices.Clear();
            _script = 0;
            _target = null;
        }

        /// <summary>GameEventListener gọi khi kênh của nó phát.</summary>
        public void Notify(GameEvent channel)
        {
            var step = CurrentStep;
            if (step != null && step.Until == TutorialUntil.Event && step.Event == channel) Advance();
        }

        /// <summary>Chạm vào chỗ tối (TutorialDim) hoặc vào lỗ ở bước tự hết giờ → qua bước sớm.</summary>
        public void SkipTimed()
        {
            var step = CurrentStep;
            if (step != null && step.Until == TutorialUntil.Seconds) Advance();
        }

        private void OnDisable() => Stop();

        private void OnChanged()
        {
            if (_session.Status == LevelStatus.Won)
            {
                FinishAll();
                return;
            }
            var step = CurrentStep;
            if (step == null) return;
            // Bước chữ tự hết giờ không khoá chạm: người chơi chạm bàn (chọn / đi nước) = ẩn sớm.
            bool done = (step.Until == TutorialUntil.Move && _session.Moves > _movesAtStep)
                || (step.Until == TutorialUntil.Tap && _tapped)
                || (step.Until == TutorialUntil.Seconds && !step.Gate);
            if (done) Advance();
        }

        private void Advance()
        {
            StopTimer();
            while (NextStep())
                if (TryBegin(CurrentStep)) return;
            Stop();
        }

        // Sang bước kế; hết bước của kịch bản thì ghi đã xem rồi sang kịch bản sau. false = hết.
        private bool NextStep()
        {
            _step++;
            while (IsRunning && _step >= _queue[_script].Steps.Count)
            {
                MarkSeen(_queue[_script]);
                _script++;
                _step = 0;
            }
            return IsRunning;
        }

        // Không tìm được vật để chỉ (vd. không còn nước) → bỏ bước.
        private bool TryBegin(TutorialStep step)
        {
            _movesAtStep = _session.Moves;
            _tapped = false;
            _target = Resolve(step.Point, step.Kind);
            if (_target == null) return false;
            _session.TapGate = step.Gate ? (System.Func<Component, Ray, Component>)Filter : null;
            _view.Show(_target.transform, step, TutorialPoints.BoardBottom(_session.Context.Board));
            _choices.Clear();
            foreach (var spot in step.Also)
            {
                var extra = Resolve(spot.Point, spot.Kind);
                if (extra == null) continue;
                int index = _view.AddSpot(extra.transform, spot.Size);
                if (spot.Tappable) _choices.Add((extra, index));
            }
            if (step.Until != TutorialUntil.Move && step.Seconds > 0f) _timer = StartCoroutine(Timeout(step.Seconds));
            return true;
        }

        private Component Resolve(TutorialPoint point, ObstacleKind kind)
        {
            _points ??= new TutorialPoints(_session, _turnChip);
            return _points.Resolve(point, kind);
        }

        // Bước bắt buộc: chạm trúng vật được chỉ (collider ở con hay cha), hoặc vào vòng sáng / bàn tay (che cá) = chạm vật đó; còn lại bỏ.
        private Component Filter(Component hit, Ray ray)
        {
            if (_target == null) return null;
            if (CurrentStep.Until == TutorialUntil.Seconds)
            {
                SkipTimed();
                return null;
            }
            var picked = Pick(hit, ray);
            if (picked != null) _tapped = true;
            return picked;
        }

        // Trúng vật chính / lỗ phụ chạm được (người chơi tự chọn, vd. xô hay đàn thả biển) → giữ chạm; trong lỗ chính hoặc bàn tay
        // → vật chính; trong lỗ của lỗ phụ chạm được → vật đó.
        private Component Pick(Component hit, Ray ray)
        {
            if (IsPart(hit, _target)) return hit;
            foreach (var c in _choices)
                if (IsPart(hit, c.Target)) return hit;
            if (_view.Covers(ray)) return _target;
            foreach (var c in _choices)
                if (_view.CoversSpot(c.Spot, ray)) return c.Target;
            return null;
        }

        private static bool IsPart(Component hit, Component target) =>
            hit != null && target != null && (hit.transform.IsChildOf(target.transform) || target.transform.IsChildOf(hit.transform));

        private void FinishAll()
        {
            for (int i = _script; i < _queue.Count; i++) MarkSeen(_queue[i]);
            Stop();
        }

        private void MarkSeen(TutorialScript script)
        {
            if (_progress != null && _progress.isActiveAndEnabled) _progress.MarkTutorialSeen(script.Id);
        }

        private IEnumerator Timeout(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            _timer = null;
            Advance();
        }

        private void StopTimer()
        {
            if (_timer == null) return;
            StopCoroutine(_timer);
            _timer = null;
        }

        private TutorialScript Find(string id)
        {
            foreach (var s in _scripts)
                if (s != null && s.Id == id) return s;
            return null;
        }
    }
}
