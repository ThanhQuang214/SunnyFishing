using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Thẻ hướng dẫn nhiều trang: Next sang trang sau, hết trang thì đóng popup. Nút Tiếp gọi Next qua OnClick.</summary>
    public class GuidePages : MonoBehaviour
    {
        [Tooltip("Các trang (con), bật lần lượt.")]
        [SerializeField] private GameObject[] _pages = new GameObject[0];
        [Tooltip("Số trang \"1 / 2\".")]
        [SerializeField] private TMP_Text _counter;
        [SerializeField] private PanelView _panel;

        private int _page;

        /// <summary>Gọi khi popup mở (PanelView._shown).</summary>
        public void ShowFirst() => ShowPage(0);

        public void Next()
        {
            if (_page + 1 < _pages.Length) ShowPage(_page + 1);
            else if (_panel != null) _panel.Hide();
        }

        private void ShowPage(int page)
        {
            _page = page;
            for (int i = 0; i < _pages.Length; i++) _pages[i].SetActive(i == page);
            if (_counter != null) _counter.text = $"{page + 1} / {_pages.Length}";
        }
    }
}
