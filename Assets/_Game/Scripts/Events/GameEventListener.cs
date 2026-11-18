using UnityEngine;
using UnityEngine.Events;

namespace SunnyFishing
{
    /// <summary>Nghe một GameEvent và gọi UnityEvent nối trong Inspector (hạt, tiếng, animation…).</summary>
    public class GameEventListener : MonoBehaviour
    {
        [Tooltip("Kênh sự kiện cần nghe (asset EV_*).")]
        [SerializeField] private GameEvent _event;

        [Tooltip("Việc chạy khi sự kiện phát.")]
        [SerializeField] private UnityEvent _response = new UnityEvent();

        private void OnEnable()
        {
            if (_event == null)
            {
                Debug.LogError("GameEventListener chưa gán GameEvent.", this);
                return;
            }
            _event.Register(this);
        }

        private void OnDisable()
        {
            if (_event != null)
                _event.Unregister(this);
        }

        /// <summary>Gọi bởi GameEvent.Raise.</summary>
        public void OnEventRaised()
        {
            _response.Invoke();
        }
    }
}
