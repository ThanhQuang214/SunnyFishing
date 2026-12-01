using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Popup Chọn màn: một LevelButton mỗi màn trong LevelCatalog (sinh lần đầu mở), sao và khoá từ ProgressStore.
    /// Refresh nối vào PanelView._shown; bấm thẻ → đóng popup, LevelSession.Load.</summary>
    public class LevelSelectView : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private ProgressStore _progress;
        [SerializeField] private PanelView _panel;
        [SerializeField] private LevelButton _buttonPrefab;
        [Tooltip("Content của ScrollRect (GridLayoutGroup).")]
        [SerializeField] private RectTransform _content;

        private readonly List<LevelButton> _buttons = new List<LevelButton>();

        public void Refresh()
        {
            if (_session == null || _progress == null)
            {
                Debug.LogError("LevelSelectView chưa gán LevelSession / ProgressStore.", this);
                return;
            }
            for (int i = _buttons.Count; i < _session.LevelCount; i++) _buttons.Add(CreateButton(i));
            for (int i = 0; i < _buttons.Count; i++)
            {
                _buttons[i].Show(_session.LevelAt(i).Thumbnail, _progress.StarsAt(i), _progress.IsUnlocked(i));
                _buttons[i].ShowDifficulty(LevelDifficulty.Of(_session.Config, i));
            }
        }

        private LevelButton CreateButton(int index)
        {
            var button = Instantiate(_buttonPrefab, _content);
            button.name = $"Level_{index + 1:00}";
            button.Init(index);
            button.Clicked += Play;
            return button;
        }

        private void Play(int index)
        {
            _panel.Hide();
            _session.Load(index);
        }
    }
}
