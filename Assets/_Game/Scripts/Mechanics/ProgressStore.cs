using System;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Đọc/ghi SaveData (PlayerPrefs): sao từng màn, mở khoá (màn i mở khi màn i−1 có sao), hướng dẫn đã xem.
    /// RecordWin nối từ GameEventListener(EV_LevelWon).</summary>
    public class ProgressStore : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [Tooltip("Khoá PlayerPrefs chứa JSON tiến độ.")]
        [SerializeField] private string _prefsKey = "SunnyFishing.Save";
        [Tooltip("Mở mọi màn để chơi thử (bỏ qua luật mở khoá theo sao; sao vẫn ghi như thường). Tắt trước khi phát hành.")]
        [SerializeField] private bool _unlockAll;

        private SaveData _data;

        // Đọc lười: không phụ thuộc thứ tự Awake/Start với LevelSession.
        /// <summary>Dữ liệu đang giữ; Wallet đọc/ghi xu, mạng rồi gọi Write.</summary>
        public SaveData Data => _data ??= Read();

        public int StarsAt(int index) => index >= 0 && index < Data.Stars.Count ? Data.Stars[index] : 0;

        public bool IsUnlocked(int index) => _unlockAll || index == 0 || StarsAt(index - 1) > 0;

        /// <summary>Màn đầu tiên chưa qua; qua hết thì màn cuối.</summary>
        public int ResumeLevel(int count)
        {
            int i = 0;
            while (i < count - 1 && StarsAt(i) > 0) i++;
            return i;
        }

        /// <summary>Gọi khi thắng: giữ số sao cao nhất của màn đang chơi (bỏ qua màn lẻ, Index −1).</summary>
        public void RecordWin()
        {
            // Test tắt component để không ghi đè tiến độ thật trong Editor.
            if (!isActiveAndEnabled || _session == null || _session.LevelIndex < 0) return;
            int index = _session.LevelIndex;
            while (Data.Stars.Count <= index) Data.Stars.Add(0);
            Data.Stars[index] = Mathf.Max(Data.Stars[index], _session.Stars);
            Write();
        }

        public bool HasSeenTutorial(string id) => Data.SeenTutorials.Contains(id);

        public void MarkTutorialSeen(string id)
        {
            if (HasSeenTutorial(id)) return;
            Data.SeenTutorials.Add(id);
            Write();
        }

        [ContextMenu("Xoá tiến độ")]
        public void ResetProgress()
        {
            _data = new SaveData();
            PlayerPrefs.DeleteKey(_prefsKey);
            PlayerPrefs.Save();
        }

        private SaveData Read()
        {
            var json = PlayerPrefs.GetString(_prefsKey, "");
            if (string.IsNullOrEmpty(json)) return new SaveData();
            try
            {
                return JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            }
            catch (ArgumentException e)
            {
                Debug.LogError($"Tiến độ hỏng, bắt đầu lại: {e.Message}", this);
                return new SaveData();
            }
        }

        public void Write()
        {
            PlayerPrefs.SetString(_prefsKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }
    }
}
