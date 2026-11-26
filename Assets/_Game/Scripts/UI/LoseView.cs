using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Bảng thua (hết nước đi): hiện sau một nhịp để cá đang bay rơi vào xô xong.
    /// ShowLater nối từ GameEventListener(EV_LevelLost); nút gọi Undo / Restart, nút Dùng booster gọi PanelView.Hide.</summary>
    public class LoseView : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private PanelView _panel;
        [Tooltip("Chờ trước khi hiện (giây, theo thời gian game).")]
        [SerializeField, Min(0f)] private float _delay = 1.2f;
        [Tooltip("Ẩn khi hết lượt hoàn tác.")]
        [SerializeField] private GameObject _undoButton;
        [Tooltip("Tim xám + \"-1\" sau hình minh hoạ; chỉ hiện khi lần thua này trừ mạng.")]
        [SerializeField] private GameObject _lifeLoss;
        [SerializeField] private Wallet _wallet;

        public void ShowLater()
        {
            CancelInvoke(nameof(ShowIfLost));
            Invoke(nameof(ShowIfLost), _delay);
        }

        public void Undo()
        {
            _panel.Hide();
            _session.Undo();
        }

        public void Restart()
        {
            _panel.Hide();
            _session.Restart();
        }

        // Trong lúc chờ người chơi có thể đã hoàn tác, dùng booster hoặc chơi lại.
        private void ShowIfLost()
        {
            if (_session.Status != LevelStatus.Lost) return;
            _undoButton.SetActive(_session.UndoLeft > 0);
            if (_lifeLoss != null) _lifeLoss.SetActive(_wallet != null && _wallet.LastLossCostLife);
            _panel.Show();
        }
    }
}
