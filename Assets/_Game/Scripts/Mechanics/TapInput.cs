using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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

        [Tooltip("Chạm trượt cá: chọn cá cách điểm chạm tối đa bấy nhiêu ô (tính từ mép ô).")]
        [SerializeField, Range(0f, 1f)] private float _snapCells = 0.5f;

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

        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        private void OnTap(InputAction.CallbackContext context)
        {
            var pointer = Pointer.current;
            if (pointer == null || _camera == null || _session == null) return;
            var position = pointer.position.ReadValue();
            if (IsOverUi(position)) return;
            var ray = _camera.ScreenPointToRay(position);
            bool hit = Physics.Raycast(ray, out var info, _maxDistance, _layers);
            Component target = hit ? info.collider : null;
            if (target == null) target = NearestFish(ray);
            _session.OnTap(target, ray);
        }

        // Ô chỉ ~2.5 mm trên máy 26 cột: chạm trượt collider thì chọn cá gần nhất trong tầm _snapCells ô.
        private Fish NearestFish(Ray ray)
        {
            var ctx = _session.Context;
            return ctx == null || ctx.Board == null ? null : ctx.Board.NearestFish(ray, _snapCells);
        }

        // Chạm vào nút / popup thì không lọt xuống bàn (IsPointerOverGameObject không dùng được trong callback Input System).
        private bool IsOverUi(Vector2 position)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            _uiHits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = position }, _uiHits);
            return _uiHits.Count > 0;
        }
    }
}
