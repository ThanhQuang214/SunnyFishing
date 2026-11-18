using UnityEngine;
using UnityEngine.InputSystem;

namespace SunnyFishing
{
    /// <summary>Input System → raycast (layer Fish, Bucket) → LevelSession.OnTap.</summary>
    public class TapInput : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private LevelSession _session;

        [Tooltip("Layer chạm được: Fish, Bucket.")]
        [SerializeField] private LayerMask _layers;

        [Tooltip("Thao tác chạm (mặc định: nhấn chuột / chạm màn hình).")]
        [SerializeField] private InputAction _tap = new InputAction("Tap", InputActionType.Button, "<Pointer>/press");

        [Tooltip("Tầm raycast (m).")]
        [SerializeField, Min(1f)] private float _maxDistance = 200f;

        private void OnEnable()
        {
            _tap.performed += OnTap;
            _tap.Enable();
        }

        private void OnDisable()
        {
            _tap.performed -= OnTap;
            _tap.Disable();
        }

        private void OnTap(InputAction.CallbackContext context)
        {
            var pointer = Pointer.current;
            if (pointer == null || _camera == null || _session == null) return;
            var ray = _camera.ScreenPointToRay(pointer.position.ReadValue());
            bool hit = Physics.Raycast(ray, out var info, _maxDistance, _layers);
            _session.OnTap(hit ? info.collider : null);
        }
    }
}
