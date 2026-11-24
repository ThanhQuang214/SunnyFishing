using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Vào màn có thẻ hướng dẫn chưa xem (LevelData.Tutorials) → mở GuidePages với các thẻ đó, ghi đã xem.
    /// ShowNew nối từ GameEventListener(EV_LevelStarted).</summary>
    public class TutorialTrigger : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private ProgressStore _progress;
        [SerializeField] private GuidePages _guide;

        private readonly List<string> _new = new List<string>();

        public void ShowNew()
        {
            // Test tắt component: thẻ mở là dừng thời gian game.
            if (!isActiveAndEnabled || _session.Level == null) return;
            _new.Clear();
            foreach (var id in _session.Level.Tutorials)
                if (_guide.HasPage(id) && !_progress.HasSeenTutorial(id)) _new.Add(id);
            if (_new.Count == 0) return;
            foreach (var id in _new) _progress.MarkTutorialSeen(id);
            _guide.Open(_new);
        }
    }
}
