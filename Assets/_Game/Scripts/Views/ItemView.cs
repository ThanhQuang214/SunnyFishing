using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Lớp cha phần hình của một BoardItem: nghe event của mechanic cùng prefab. Khung giai đoạn 2A.</summary>
    public abstract class ItemView : MonoBehaviour
    {
        [Tooltip("Con Visual (mesh + Animator) của prefab.")]
        [SerializeField] private Transform _visual;

        protected Transform Visual => _visual;
    }
}
