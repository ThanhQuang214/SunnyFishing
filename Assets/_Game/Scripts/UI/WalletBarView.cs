using System.Collections;
using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Số xu + số mạng và giờ hồi mạng kế tiếp (HUD, bảng mua). Chỉ hiển thị; nút + nối OnClick
    /// tới Wallet.AddFreeCoins / ShopView.ShowLives. Đếm giờ theo thời gian thật (popup dừng Time.timeScale).</summary>
    public class WalletBarView : MonoBehaviour
    {
        [SerializeField] private Wallet _wallet;
        [Tooltip("Trống = không hiện xu.")]
        [SerializeField] private TMP_Text _coins;
        [Tooltip("Trống = không hiện mạng.")]
        [SerializeField] private TMP_Text _lives;
        [Tooltip("Giờ hồi mạng kế tiếp (mm:ss); đầy mạng hiện chữ Full.")]
        [SerializeField] private TMP_Text _timer;
        [SerializeField] private string _fullText = "Đầy";
        [Tooltip("Ẩn khi đầy mạng (nút + mua mạng). Trống = luôn hiện (pill giữ nguyên bề rộng).")]
        [SerializeField] private GameObject _livesPlus;

        [Header("Icon tim theo trạng thái (trống = không đổi)")]
        [SerializeField] private UnityEngine.UI.Image _livesIcon;
        [SerializeField] private Sprite _heartFull;
        [Tooltip("Chưa đầy, đang hồi (tim + đồng hồ).")]
        [SerializeField] private Sprite _heartRegen;
        [Tooltip("Hết mạng (tim xám).")]
        [SerializeField] private Sprite _heartEmpty;

        [Header("Số đổi (+50 khi thắng, −1 mạng khi thua…); trống = không hiện")]
        [SerializeField] private DeltaPopup _coinsDelta;
        [SerializeField] private DeltaPopup _livesDelta;
        [SerializeField] private Color _gainColor = new Color(1f, 0.81f, 0.04f);
        [SerializeField] private Color _lossColor = new Color(1f, 0.2f, 0.275f);

        private int _lastCoins = -1, _lastLives = -1;

        private void OnEnable()
        {
            if (_wallet == null)
            {
                Debug.LogError("WalletBarView chưa gán Wallet.", this);
                return;
            }
            _wallet.Changed += Refresh;
            Refresh();
            if (_lives != null) StartCoroutine(TickEverySecond());
        }

        private void OnDisable()
        {
            if (_wallet != null) _wallet.Changed -= Refresh;
        }

        private void Refresh()
        {
            int coins = _wallet.Coins, lives = _wallet.Lives;
            ShowDelta(_coinsDelta, _lastCoins, coins);
            ShowDelta(_livesDelta, _lastLives, lives);
            _lastCoins = coins;
            _lastLives = lives;
            if (_coins != null) _coins.text = coins.ToString("N0");
            if (_lives == null) return;
            _lives.text = lives.ToString();
            bool full = _wallet.LivesFull;
            if (_livesPlus != null) _livesPlus.SetActive(!full);
            if (_livesIcon != null) _livesIcon.sprite = full ? _heartFull : lives > 0 ? _heartRegen : _heartEmpty;
            if (_timer != null) _timer.text = full ? _fullText : Clock(_wallet.NextLifeIn);
        }

        private void ShowDelta(DeltaPopup popup, int last, int now)
        {
            if (popup == null || last < 0 || now == last) return;
            int d = now - last;
            popup.Play(d > 0 ? $"+{d}" : $"-{-d}", d > 0 ? _gainColor : _lossColor);
        }

        public static string Clock(System.TimeSpan t) => $"{(int)t.TotalMinutes:00}:{t.Seconds:00}";

        private IEnumerator TickEverySecond()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return wait;
                Refresh();
            }
        }
    }
}
