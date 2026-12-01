using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunnyFishing
{
    /// <summary>Bảng thắng: ruy-băng theo số sao, sao bật lần lượt (Animator trigger Show), ảnh tranh, thống kê.
    /// Show nối từ Signal SIG_ShowWinPanel của TL_Win; nút gọi Continue / Replay / OpenLevelSelect.</summary>
    public class WinView : MonoBehaviour
    {
        private static readonly int ShowTrigger = Animator.StringToHash("Show");

        [SerializeField] private LevelSession _session;
        [SerializeField] private PanelView _panel;
        [Tooltip("Popup Chọn màn: nút Chọn màn, và Màn sau ở màn cuối.")]
        [SerializeField] private PanelView _levelSelect;

        [Header("Nội dung")]
        [SerializeField] private TMP_Text _title;
        [Tooltip("Chữ ruy-băng theo số sao 1, 2, 3.")]
        [SerializeField] private string[] _titles = { "Hoàn thành!", "Giỏi lắm!", "Tuyệt vời!" };
        [SerializeField] private Image[] _stars = new Image[3];
        [SerializeField] private Sprite _starOn;
        [SerializeField] private Sprite _starOff;
        [Tooltip("AC_WinStars: trigger Show = sao bật lần lượt.")]
        [SerializeField] private Animator _starsAnimator;
        [SerializeField] private Image _picture;
        [SerializeField] private TMP_Text _caption;
        [SerializeField] private TMP_Text _stats;
        [SerializeField] private string _statsFormat = "{0} nước · {1} hoàn tác";
        [Tooltip("Xô xu sau ảnh + số xu thưởng; chỉ hiện ở màn trong catalog (màn lẻ không được xu).")]
        [SerializeField] private GameObject _reward;
        [SerializeField] private TMP_Text _rewardText;
        [SerializeField] private string _rewardFormat = "+{0}";

        [Header("Nút Màn sau")]
        [SerializeField] private TMP_Text _continueLabel;
        [SerializeField] private string _nextText = "Màn sau";
        [Tooltip("Màn cuối / màn lẻ: nút mở Chọn màn.")]
        [SerializeField] private string _selectText = "Chọn màn";

        private bool HasNext => _session.LevelIndex >= 0 && _session.LevelIndex + 1 < _session.LevelCount;

        public void Show()
        {
            int stars = _session.Stars;
            _title.text = _titles[Mathf.Clamp(stars - 1, 0, _titles.Length - 1)];
            for (int i = 0; i < _stars.Length; i++) _stars[i].sprite = i < stars ? _starOn : _starOff;
            _picture.sprite = _session.Level.Thumbnail;
            _caption.text = _session.Level.DisplayName;
            _stats.text = string.Format(_statsFormat, _session.Moves, _session.Config.UndoCount - _session.UndoLeft);
            _continueLabel.text = HasNext ? _nextText : _selectText;
            ShowReward();
            _panel.Show();
            _starsAnimator.SetTrigger(ShowTrigger);
        }

        private void ShowReward()
        {
            if (_reward == null) return;
            _reward.SetActive(_session.LevelIndex >= 0);
            _rewardText.text = string.Format(_rewardFormat, _session.Config.WinCoins);
        }

        public void Continue()
        {
            _panel.Hide();
            if (HasNext) _session.Next();
            else _levelSelect.Show();
        }

        public void Replay()
        {
            _panel.Hide();
            _session.Restart();
        }

        public void OpenLevelSelect()
        {
            _panel.Hide();
            _levelSelect.Show();
        }
    }
}
