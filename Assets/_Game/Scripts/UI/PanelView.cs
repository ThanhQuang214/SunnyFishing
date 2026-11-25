using UnityEngine;
using UnityEngine.Events;

namespace SunnyFishing
{
    /// <summary>Popup (Menu, Hướng dẫn…): Animator AC_Panel (trigger Show/Hide lái CanvasGroup), dừng thời gian khi mở.
    /// Nút trong popup nối OnClick trong Inspector (Hide, LevelSession.Restart, popup khác.Show).</summary>
    [RequireComponent(typeof(Animator))]
    public class PanelView : MonoBehaviour
    {
        private static readonly int ShowTrigger = Animator.StringToHash("Show");
        private static readonly int HideTrigger = Animator.StringToHash("Hide");

        [Tooltip("Dừng game (Time.timeScale = 0) khi mở. Animator của UI chạy Unscaled Time nên vẫn chạy.")]
        [SerializeField] private bool _pauseGame = true;

        [Tooltip("Chạy khi mở (ví dụ huỷ booster đang chọn, về trang đầu).")]
        [SerializeField] private UnityEvent _shown = new UnityEvent();

        [Tooltip("Chạy khi đóng (tiếng đóng popup).")]
        [SerializeField] private UnityEvent _hidden = new UnityEvent();

        private Animator _animator;

        public bool IsOpen { get; private set; }

        private void Awake() => _animator = GetComponent<Animator>();

        public void Show()
        {
            if (IsOpen) return;
            IsOpen = true;
            _animator.ResetTrigger(HideTrigger);
            _animator.SetTrigger(ShowTrigger);
            if (_pauseGame) Time.timeScale = 0f;
            _shown.Invoke();
        }

        public void Hide()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _animator.ResetTrigger(ShowTrigger);
            _animator.SetTrigger(HideTrigger);
            if (_pauseGame) Time.timeScale = 1f;
            _hidden.Invoke();
        }

        // Rời scene / tắt khi đang mở thì trả thời gian lại.
        private void OnDisable()
        {
            if (IsOpen && _pauseGame) Time.timeScale = 1f;
            IsOpen = false;
        }
    }
}
