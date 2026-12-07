using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunnyFishing
{
    /// <summary>HUD: tên màn, cá còn lại, lượt xoay, chữ banner hải lưu, số lần hoàn tác. Chỉ hiển thị; nút gọi LevelSession qua OnClick.</summary>
    public class HudView : MonoBehaviour
    {
        private static readonly int Receive = Animator.StringToHash("Receive");
        private static readonly int HintTrigger = Animator.StringToHash("Hint");

        [SerializeField] private LevelSession _session;

        [Header("Thanh trên")]
        [SerializeField] private TMP_Text _levelName;
        [SerializeField] private TMP_Text _fishCount;
        [Tooltip("Nảy khi số cá giảm (trigger Receive).")]
        [SerializeField] private Animator _fishCountAnimator;

        [Header("Lượt xoay (chỉ màn xoay)")]
        [SerializeField] private GameObject _turnChip;
        [SerializeField] private TMP_Text _turnText;
        [SerializeField] private Graphic _turnChipBody;
        [SerializeField] private Color _turnNormal = Color.white;
        [SerializeField] private Color _turnWarn = new Color(1f, 0.81f, 0.04f);
        [Tooltip("Còn từ chừng này lượt trở xuống thì chip đổi màu và lắc (trigger Hint).")]
        [SerializeField, Min(0)] private int _warnTurns = 2;
        [SerializeField] private Animator _turnChipAnimator;

        [Header("Banner hải lưu (Animator riêng nghe EV_CurrentChanged)")]
        [Tooltip("Mũi tên vẽ chỉ sang trái; xoay theo hướng thoát.")]
        [SerializeField] private RectTransform _bannerArrow;
        [SerializeField] private TMP_Text _bannerSubtitle;
        [Tooltip("Bánh lái trên đỉnh banner: clip Show quay theo chiều kim đồng hồ; lật ngang (bánh lái đối xứng) khi xoay ngược chiều.")]
        [SerializeField] private RectTransform _bannerHelm;
        [Tooltip("Theo thứ tự ExitDirection: Left, Up, Right, Down.")]
        [SerializeField] private string[] _directionTexts = { "Cá giờ bơi sang trái", "Cá giờ bơi lên trên", "Cá giờ bơi sang phải", "Cá giờ bơi xuống dưới" };

        [Header("Hoàn tác (dưới số cá)")]
        [SerializeField] private HelpButtonSlot _undo = new HelpButtonSlot();

        [Header("Chữ")]
        [SerializeField] private string _levelFormat = "Màn {0} · {1}";
        [SerializeField] private string _turnFormat = "Xoay sau {0} lượt";

        private int _lastFish = -1, _lastTurns = -1;

        private void OnEnable()
        {
            if (_session == null)
            {
                Debug.LogError("HudView chưa gán LevelSession.", this);
                return;
            }
            _session.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_session != null) _session.Changed -= Refresh;
        }

        private void Refresh()
        {
            var ctx = _session.Context;
            if (ctx == null) return;
            ShowLevelName();
            ShowFish(ctx.CountFishLeft());
            ShowTurns(ctx.Current);
            ShowDirection(ctx.Current.Direction);
            if (_bannerHelm != null) _bannerHelm.localScale = new Vector3(ctx.Current.LastClockwise ? 1f : -1f, 1f, 1f);
            _undo.Show(_session.UndoLeft, _session.Status != LevelStatus.Won);
        }

        private void ShowLevelName()
        {
            var data = _session.Level;
            if (data == null) return;
            _levelName.text = _session.LevelIndex >= 0
                ? string.Format(_levelFormat, _session.LevelIndex + 1, data.DisplayName)
                : data.DisplayName;
        }

        private void ShowFish(int fish)
        {
            _fishCount.text = fish.ToString();
            if (fish < _lastFish && _fishCountAnimator != null) _fishCountAnimator.SetTrigger(Receive);
            _lastFish = fish;
        }

        private void ShowTurns(Current current)
        {
            _turnChip.SetActive(current.Rotates);
            if (!current.Rotates) return;
            int turns = current.TurnsLeft;
            // Xoay mỗi nước: luôn còn 1 lượt → không báo động (màu thường, không lắc).
            bool warn = turns <= _warnTurns && !current.EveryTurn;
            _turnText.text = string.Format(_turnFormat, turns);
            _turnChipBody.color = warn ? _turnWarn : _turnNormal;
            if (warn && turns < _lastTurns && _turnChipAnimator != null) _turnChipAnimator.SetTrigger(HintTrigger);
            _lastTurns = turns;
        }

        private void ShowDirection(ExitDirection dir)
        {
            int i = (int)dir;
            if (_bannerArrow != null) _bannerArrow.localEulerAngles = new Vector3(0f, 0f, -90f * i);
            if (_bannerSubtitle != null && i < _directionTexts.Length) _bannerSubtitle.text = _directionTexts[i];
        }

    }

    /// <summary>Một nút trợ giúp có huy hiệu số lần còn lại.</summary>
    [System.Serializable]
    public class HelpButtonSlot
    {
        private static readonly int Receive = Animator.StringToHash("Receive");

        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _badge;
        [Tooltip("Nảy khi số lần giảm (trigger Receive).")]
        [SerializeField] private Animator _badgeAnimator;
        [Tooltip("Nền huy hiệu; hết lượt thì đổi sang màu Empty.")]
        [SerializeField] private Graphic _badgeBody;
        [SerializeField] private Color _badgeFull = new Color(1f, 0.2f, 0.275f);
        [SerializeField] private Color _badgeEmpty = new Color(0.58f, 0.686f, 0.776f);

        private int _last = -1;

        /// <summary>Hết lượt hoặc không được dùng lúc này → nút tắt (Animator nút chạy trạng thái Disabled).</summary>
        public void Show(int left, bool allowed)
        {
            if (_button == null) return;
            _badge.text = left.ToString();
            _button.interactable = allowed && left > 0;
            if (_badgeBody != null) _badgeBody.color = left > 0 ? _badgeFull : _badgeEmpty;
            if (left < _last && _badgeAnimator != null) _badgeAnimator.SetTrigger(Receive);
            _last = left;
        }
    }
}
