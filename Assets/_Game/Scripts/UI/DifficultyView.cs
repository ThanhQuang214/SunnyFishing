using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunnyFishing
{
    /// <summary>Độ khó màn trên HUD (GAME_DESIGN luật 14): màu ruy-băng tên màn, nhãn KHÓ / SIÊU KHÓ, chữ "Màn khó!" bật lúc vào màn.
    /// OnLevelStarted nối từ GameEventListener(EV_LevelStarted). Mảng theo thứ tự Difficulty: Normal, Hard, SuperHard.</summary>
    public class DifficultyView : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private Image _ribbon;
        [SerializeField] private Color[] _ribbonColors = { new Color(0.12f, 0.49f, 1f), new Color(1f, 0.2f, 0.275f), new Color(0.55f, 0.36f, 0.96f) };
        [Tooltip("Nhãn nhỏ cạnh ruy-băng; ẩn ở màn thường.")]
        [SerializeField] private GameObject _tag;
        [SerializeField] private TMP_Text _tagText;
        [SerializeField] private string[] _tagTexts = { "", "KHÓ", "SIÊU KHÓ" };
        [SerializeField] private DeltaPopup _announce;
        [SerializeField] private string[] _announceTexts = { "", "Màn khó!", "Siêu khó!" };

        public void OnLevelStarted()
        {
            var d = LevelDifficulty.Of(_session.Config, _session.LevelIndex);
            int i = (int)d;
            if (_ribbon != null && i < _ribbonColors.Length) _ribbon.color = _ribbonColors[i];
            if (_tag != null) _tag.SetActive(d != Difficulty.Normal);
            if (_tagText != null && i < _tagTexts.Length) _tagText.text = _tagTexts[i];
            if (_announce != null && d != Difficulty.Normal && i < _announceTexts.Length)
                _announce.Play(_announceTexts[i], _ribbonColors[i]);
        }
    }
}
