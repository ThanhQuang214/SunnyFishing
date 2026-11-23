using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Bật/tắt âm thanh toàn game (AudioListener.volume), nhớ qua PlayerPrefs. Nút gọi Toggle qua OnClick.</summary>
    public class SoundToggle : MonoBehaviour
    {
        private const string Key = "SoundOn";

        [Tooltip("Gạch chéo hiện khi tắt tiếng.")]
        [SerializeField] private GameObject _offMark;

        private void OnEnable() => Apply(PlayerPrefs.GetInt(Key, 1) == 1);

        public void Toggle()
        {
            bool on = PlayerPrefs.GetInt(Key, 1) != 1;
            PlayerPrefs.SetInt(Key, on ? 1 : 0);
            Apply(on);
        }

        private void Apply(bool on)
        {
            AudioListener.volume = on ? 1f : 0f;
            if (_offMark != null) _offMark.SetActive(!on);
        }
    }
}
