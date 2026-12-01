using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunnyFishing
{
    /// <summary>Bảng thua (hết nước đi, GAME_DESIGN luật 12): hiện sau một nhịp để cá đang bay rơi vào xô xong.
    /// ShowLater nối từ GameEventListener(EV_LevelLost). Hai nút: Tiếp tục (trả xu, lấp đầy xô trên tàu, không mất mạng)
    /// và Chơi lại (mất 1 mạng; hết mạng thì bảng mua mạng mở đè lên, bảng thua giữ nguyên).</summary>
    public class LoseView : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private PanelView _panel;
        [SerializeField] private Wallet _wallet;
        [Tooltip("Chờ trước khi hiện (giây, theo thời gian game).")]
        [SerializeField, Min(0f)] private float _delay = 1.2f;
        [SerializeField] private Button _continueButton;
        [SerializeField] private TMP_Text _continuePrice;
        [Tooltip("Tim xám + \"-1\" sau hình minh hoạ; chỉ hiện khi Chơi lại sẽ mất mạng.")]
        [SerializeField] private GameObject _lifeLoss;

        private void OnEnable()
        {
            if (_wallet != null) _wallet.Changed += RefreshButtons;
        }

        private void OnDisable()
        {
            if (_wallet != null) _wallet.Changed -= RefreshButtons;
        }

        public void ShowLater()
        {
            CancelInvoke(nameof(ShowIfLost));
            Invoke(nameof(ShowIfLost), _delay);
        }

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

        // Trong lúc chờ người chơi có thể đã chơi lại.
        private void ShowIfLost()
        {
            if (_session.Status != LevelStatus.Lost) return;
            RefreshButtons();
            if (_lifeLoss != null) _lifeLoss.SetActive(_wallet != null && _wallet.RestartCostsLife);
            _panel.Show();
        }

        private void RefreshButtons()
        {
            if (_wallet == null) return;
            if (_continuePrice != null) _continuePrice.text = _wallet.RevivePrice.ToString("N0");
            if (_continueButton != null) _continueButton.interactable = _wallet.CanAfford(_wallet.RevivePrice) && _wallet.CanRevive;
        }
    }
}
