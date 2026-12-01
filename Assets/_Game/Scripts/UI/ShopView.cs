using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunnyFishing
{
    /// <summary>Bảng mua (GAME_DESIGN luật 12): 1 lượt booster khi hết lượt, hoặc 1 mạng (hết mạng / nút + cạnh số mạng).
    /// Mở khi Wallet.BoosterShopRequested / LevelSession.NeedLives; nút Mua gọi Buy, nút đóng gọi PanelView.Hide.</summary>
    public class ShopView : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private Wallet _wallet;
        [SerializeField] private PanelView _panel;

        [Header("Khung")]
        [SerializeField] private TMP_Text _title;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private TMP_Text _price;
        [SerializeField] private Button _buy;

        [Header("Booster (thứ tự khay)")]
        [SerializeField] private string[] _boosterNames = { "Chọn cá", "Bánh lái", "Phá vật cản" };
        [SerializeField] private Sprite[] _boosterIcons = new Sprite[0];
        [SerializeField] private string _boosterMessage = "Hết lượt! Mua thêm 1 lượt?";

        [Header("Mạng")]
        [SerializeField] private string _lifeTitle = "Thêm mạng";
        [SerializeField] private Sprite _lifeIcon;
        [Tooltip("{0} mạng hiện có, {1} tối đa, {2} giờ hồi mạng kế tiếp.")]
        [SerializeField] private string _lifeMessage = "Còn {0}/{1} mạng\nMạng kế tiếp sau {2}";
        [SerializeField] private string _lifeFullMessage = "Mạng đã đầy";

        private int _booster = -1; // −1 = đang bán mạng
        private Coroutine _tick;

        private void OnEnable()
        {
            if (_session == null || _wallet == null || _panel == null)
            {
                Debug.LogError("ShopView chưa gán LevelSession / Wallet / PanelView.", this);
                return;
            }
            _session.NeedLives += ShowLives;
            _wallet.BoosterShopRequested += ShowBooster;
            _wallet.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (_session != null) _session.NeedLives -= ShowLives;
            if (_wallet == null) return;
            _wallet.BoosterShopRequested -= ShowBooster;
            _wallet.Changed -= Refresh;
        }

        public void ShowLives() => Open(-1);

        public void ShowBooster(int index) => Open(index);

        public void Buy()
        {
            bool bought = _booster < 0 ? _wallet.BuyLife() : _wallet.BuyBooster(_booster);
            if (bought) _panel.Hide();
        }

        private void Open(int booster)
        {
            _booster = booster;
            Refresh();
            _panel.Show();
            if (_tick != null) StopCoroutine(_tick);
            _tick = StartCoroutine(TickWhileOpen());
        }

        private void Refresh()
        {
            if (_booster >= 0) ShowBoosterText();
            else ShowLifeText();
        }

        private void ShowBoosterText()
        {
            int price = _wallet.PriceOf(_booster);
            _title.text = _booster < _boosterNames.Length ? _boosterNames[_booster] : "";
            if (_booster < _boosterIcons.Length) _icon.sprite = _boosterIcons[_booster];
            _message.text = _boosterMessage;
            _price.text = price.ToString("N0");
            _buy.interactable = _wallet.CanAfford(price);
        }

        private void ShowLifeText()
        {
            bool full = _wallet.LivesFull;
            _title.text = _lifeTitle;
            _icon.sprite = _lifeIcon;
            _message.text = full ? _lifeFullMessage
                : string.Format(_lifeMessage, _wallet.Lives, _wallet.MaxLives, WalletBarView.Clock(_wallet.NextLifeIn));
            _price.text = _wallet.LifePrice.ToString("N0");
            _buy.interactable = !full && _wallet.CanAfford(_wallet.LifePrice);
        }

        private IEnumerator TickWhileOpen()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (_panel.IsOpen)
            {
                yield return wait;
                Refresh();
            }
            _tick = null;
        }
    }
}
