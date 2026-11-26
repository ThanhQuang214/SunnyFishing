using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunnyFishing
{
    /// <summary>Thẻ một màn trong Chọn màn: ảnh tranh, số màn, sao hoặc ổ khoá. Bấm → Clicked(chỉ số màn).</summary>
    public class LevelButton : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _thumbnail;
        [SerializeField] private TMP_Text _number;
        [SerializeField] private Image[] _stars = new Image[3];
        [SerializeField] private Sprite _starOn;
        [SerializeField] private Sprite _starOff;
        [Tooltip("Bật khi màn còn khoá.")]
        [SerializeField] private GameObject _lock;
        [Tooltip("Hàng sao, tắt khi màn còn khoá.")]
        [SerializeField] private GameObject _starRow;
        [Tooltip("Màu phủ lên ảnh tranh khi còn khoá (bóng tối).")]
        [SerializeField] private Color _lockedTint = new Color(0.1f, 0.2f, 0.35f, 1f);

        [Header("Độ khó (GAME_DESIGN luật 14), theo thứ tự Normal, Hard, SuperHard")]
        [SerializeField] private GameObject _difficulty;
        [SerializeField] private Image _difficultyBody;
        [SerializeField] private TMP_Text _difficultyText;
        [SerializeField] private string[] _difficultyTexts = { "", "Khó", "Siêu khó" };
        [SerializeField] private Color[] _difficultyColors = { Color.white, new Color(1f, 0.2f, 0.275f), new Color(0.55f, 0.36f, 0.96f) };

        private int _index;

        public event Action<int> Clicked;

        public void Init(int index)
        {
            _index = index;
            _number.text = (index + 1).ToString();
            _button.onClick.AddListener(() => Clicked?.Invoke(_index));
        }

        public void Show(Sprite thumbnail, int stars, bool unlocked)
        {
            _thumbnail.sprite = thumbnail;
            _thumbnail.enabled = thumbnail != null;
            _thumbnail.color = unlocked ? Color.white : _lockedTint;
            _button.interactable = unlocked;
            _lock.SetActive(!unlocked);
            _starRow.SetActive(unlocked);
            for (int i = 0; i < _stars.Length; i++) _stars[i].sprite = i < stars ? _starOn : _starOff;
        }

        public void ShowDifficulty(Difficulty d)
        {
            if (_difficulty == null) return;
            int i = (int)d;
            _difficulty.SetActive(d != Difficulty.Normal);
            if (_difficultyText != null && i < _difficultyTexts.Length) _difficultyText.text = _difficultyTexts[i];
            if (_difficultyBody != null && i < _difficultyColors.Length) _difficultyBody.color = _difficultyColors[i];
        }
    }
}
