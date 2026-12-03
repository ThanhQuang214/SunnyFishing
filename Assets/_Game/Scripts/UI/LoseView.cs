using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunnyFishing
{
    /// <summary>Bảng thua (hết nước đi, GAME_DESIGN luật 12): chờ cá đang bay rơi vào xô → ruy-băng "Hết nước đi!" hiện một mình
    /// (bàn không bị phủ tối, người chơi nhìn lại nước sai) → sau _panelDelay mới hiện bảng. ShowLater nối từ GameEventListener(EV_LevelLost).
    /// Ba nút: Hoàn tác (còn lượt), Tiếp tục (trả xu, lấp đầy xô trên tàu, không mất mạng), Chơi lại (mất 1 mạng; hết mạng thì bảng mua mạng mở đè lên).</summary>
    public class LoseView : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private PanelView _panel;
        [Tooltip("Ruy-băng (PanelView không dừng game; CanvasGroup bỏ qua nhóm cha nên hiện được khi bảng còn ẩn).")]
        [SerializeField] private PanelView _ribbon;
        [SerializeField] private Wallet _wallet;
        [Tooltip("Chờ trước khi hiện ruy-băng (giây, theo thời gian game) để cá đang bay rơi vào xô xong.")]
        [SerializeField, Min(0f)] private float _delay = 1.2f;
        [Tooltip("Ruy-băng hiện một mình bao lâu rồi mới hiện bảng (giây): đủ để thấy nước đi sai.")]
        [SerializeField, Min(0f)] private float _panelDelay = 2f;
        [SerializeField] private Button _continueButton;
        [SerializeField] private TMP_Text _continuePrice;
        [SerializeField] private Button _undoButton;
        [SerializeField] private TMP_Text _undoLabel;
        [Tooltip("{0} = số lượt hoàn tác còn lại.")]
        [SerializeField] private string _undoFormat = "Hoàn tác ({0})";
        [Tooltip("Tim xám + \"-1\" sau hình minh hoạ; chỉ hiện khi Chơi lại sẽ mất mạng.")]
        [SerializeField] private GameObject _lifeLoss;

        private void OnEnable()
        {
            if (_wallet != null) _wallet.Changed += RefreshButtons;
            _session.Changed += OnSessionChanged;
        }

        private void OnDisable()
        {
            if (_wallet != null) _wallet.Changed -= RefreshButtons;
            _session.Changed -= OnSessionChanged;
        }

        public void ShowLater()
        {
            CancelInvoke();
            Invoke(nameof(ShowRibbon), _delay);
        }

        public void Undo() => _session.Undo();

        public void Continue()
        {
            if (_wallet != null && _wallet.Revive()) _panel.Hide();
        }

        public void Restart()
        {
            if (_wallet != null) _wallet.PayRestart();
            if (_wallet == null || _wallet.HasLife) _panel.Hide();
            _session.Restart();
        }

        // Trong lúc chờ người chơi có thể đã hoàn tác / chơi lại trên HUD.
        private void ShowRibbon()
        {
            if (_session.Status != LevelStatus.Lost) return;
            if (_ribbon != null) _ribbon.Show();
            Invoke(nameof(ShowIfLost), _panelDelay);
        }

        private void ShowIfLost()
        {
            if (_session.Status != LevelStatus.Lost) return;
            RefreshButtons();
            if (_lifeLoss != null) _lifeLoss.SetActive(_wallet != null && _wallet.RestartCostsLife);
            _panel.Show();
        }

        // Hết thua (hoàn tác, chơi lại, tiếp tục, booster) → cất ruy-băng và bảng, huỷ lượt hiện đang chờ.
        private void OnSessionChanged()
        {
            if (_session.Status == LevelStatus.Lost) return;
            CancelInvoke();
            _panel.Hide();
            if (_ribbon != null) _ribbon.Hide();
        }

        private void RefreshButtons()
        {
            if (_undoButton != null) _undoButton.interactable = _session.UndoLeft > 0;
            if (_undoLabel != null) _undoLabel.text = string.Format(_undoFormat, _session.UndoLeft);
            if (_wallet == null) return;
            if (_continuePrice != null) _continuePrice.text = _wallet.RevivePrice.ToString("N0");
            if (_continueButton != null) _continueButton.interactable = _wallet.CanAfford(_wallet.RevivePrice) && _wallet.CanRevive;
        }
    }
}
