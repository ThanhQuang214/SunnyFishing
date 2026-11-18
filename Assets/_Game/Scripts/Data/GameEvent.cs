using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Kênh sự kiện toàn cục: phản hồi chung (âm thanh, rung, UI) nghe qua GameEventListener.</summary>
    [CreateAssetMenu(menuName = "SunnyFishing/Game Event", fileName = "EV_New")]
    public class GameEvent : ScriptableObject
    {
        [TextArea]
        [Tooltip("Khi nào sự kiện được phát (chỉ để đọc trong Inspector).")]
        [SerializeField] private string _description;

        private readonly List<GameEventListener> _listeners = new List<GameEventListener>();

        /// <summary>Gọi mọi listener; duyệt ngược để listener tự huỷ đăng ký trong lúc phát vẫn an toàn.</summary>
        public void Raise()
        {
            for (int i = _listeners.Count - 1; i >= 0; i--)
                _listeners[i].OnEventRaised();
        }

        public void Register(GameEventListener listener)
        {
            if (!_listeners.Contains(listener))
                _listeners.Add(listener);
        }

        public void Unregister(GameEventListener listener)
        {
            _listeners.Remove(listener);
        }
    }
}
