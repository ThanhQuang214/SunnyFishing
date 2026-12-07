using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Vào màn có thẻ hướng dẫn chưa xem (LevelData.Tutorials): mã có kịch bản → TutorialGuide dẫn bằng tương tác
    /// (ghi đã xem khi xong); mã còn lại → mở GuidePages với các thẻ đó, ghi đã xem ngay. ShowNew nối từ GameEventListener(EV_LevelStarted).</summary>
    public class TutorialTrigger : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private ProgressStore _progress;
        [SerializeField] private GuidePages _guide;
        [Tooltip("Hướng dẫn tương tác (PF_Tutorial). Trống = mọi thẻ mở popup.")]
        [SerializeField] private TutorialGuide _tutorial;

        private readonly List<string> _new = new List<string>();
        private readonly List<string> _guided = new List<string>();

        public void ShowNew()
        {
            // Vào màn mới / chơi lại: bỏ kịch bản đang dẫn dở (chưa ghi đã xem → lần sau dẫn lại).
            if (_tutorial != null) _tutorial.Stop();
            // Test tắt component: thẻ mở là dừng thời gian game.
            if (!isActiveAndEnabled || _session.Level == null) return;
            _new.Clear();
            _guided.Clear();
            foreach (var id in _session.Level.Tutorials) Sort(id);
            // shortcut: màn vừa có kịch bản vừa có popup thì popup dừng game, kịch bản chờ tới khi đóng; tách lượt nếu có màn như vậy.
            if (_guided.Count > 0) _tutorial.Run(_guided);
            if (_new.Count == 0) return;
            foreach (var id in _new) _progress.MarkTutorialSeen(id);
            _guide.Open(_new);
        }

        private void Sort(string id)
        {
            if (_progress.HasSeenTutorial(id)) return;
            if (_tutorial != null && _tutorial.Has(id)) _guided.Add(id);
            else if (_guide.HasPage(id)) _new.Add(id);
        }
    }
}
