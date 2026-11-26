using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunnyFishing
{
    /// <summary>Khay booster: bật/tắt nút theo LevelSession.CanUseBooster, sáng nút đang chọn, hiện bong bóng chỉ dẫn + nền mờ.
    /// Huy hiệu = số lượt còn (Wallet), hết lượt hiện "+". Nút gọi Wallet.TapBooster(i) qua OnClick; script này không bắt click.</summary>
    public class BoosterBarView : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [Tooltip("Kho lượt booster. Trống = huy hiệu giữ nguyên (∞).")]
        [SerializeField] private Wallet _wallet;

        [Tooltip("Theo thứ tự booster trên LevelSession.")]
        [SerializeField] private BoosterSlotView[] _slots = new BoosterSlotView[0];

        [Header("Khi đang chọn booster")]
        [SerializeField] private GameObject _tip;
        [SerializeField] private TMP_Text _tipText;
        [Tooltip("Chỉ dẫn theo thứ tự booster.")]
        [SerializeField] private string[] _tips =
        {
            "Chạm một <b>đàn cá</b> để đưa lên xô, kể cả cá bị chặn hay bị băng.",
            "",
            "Chạm vào <b>đá, thùng hoặc băng</b> để phá.",
        };
        [Tooltip("Nền mờ nhẹ phủ màn chơi (không chặn chạm).")]
        [SerializeField] private GameObject _dim;

        private void OnEnable()
        {
            if (_session == null)
            {
                Debug.LogError("BoosterBarView chưa gán LevelSession.", this);
                return;
            }
            _session.Changed += Refresh;
            if (_wallet != null) _wallet.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_session != null) _session.Changed -= Refresh;
            if (_wallet != null) _wallet.Changed -= Refresh;
        }

        private void Refresh()
        {
            int active = _session.ActiveBooster;
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Show(i == active, active < 0 ? _session.CanUseBooster(i) : i == active);
                if (_wallet != null) _slots[i].ShowStock(_wallet.Stock(i));
            }
            bool choosing = active >= 0;
            if (_dim != null) _dim.SetActive(choosing);
            if (_tip == null) return;
            _tip.SetActive(choosing);
            if (choosing && active < _tips.Length) _tipText.text = _tips[active];
        }
    }

    /// <summary>Một nút booster trên khay.</summary>
    [System.Serializable]
    public class BoosterSlotView
    {
        [SerializeField] private Button _button;
        [Tooltip("Viền sáng khi đang chọn (có Animator lặp riêng).")]
        [SerializeField] private GameObject _selectedGlow;
        [Tooltip("Chữ trên huy hiệu: số lượt còn.")]
        [SerializeField] private TMP_Text _stock;
        [Tooltip("Nền huy hiệu: đổi màu khi hết lượt (bấm để mua).")]
        [SerializeField] private Graphic _stockBody;
        [SerializeField] private Color _stockHave = new Color(0.133f, 0.769f, 0.353f);
        [SerializeField] private Color _stockEmpty = new Color(1f, 0.541f, 0.11f);

        public void Show(bool selected, bool interactable)
        {
            if (_button != null) _button.interactable = interactable;
            if (_selectedGlow != null) _selectedGlow.SetActive(selected);
        }

        /// <summary>−1 = không giới hạn (Wallet tắt, test) → ∞.</summary>
        public void ShowStock(int stock)
        {
            if (_stock != null) _stock.text = stock < 0 ? "∞" : stock > 0 ? stock.ToString() : "+";
            if (_stockBody != null) _stockBody.color = stock == 0 ? _stockEmpty : _stockHave;
        }
    }
}
