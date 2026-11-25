using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Thẻ hướng dẫn nhiều trang, mỗi trang một mã (LevelData.Tutorials). Mở từ Menu = thẻ cơ bản;
    /// Open(mã…) = thẻ mới của màn (TutorialTrigger). Nút Tiếp gọi Next, hết trang thì đóng popup.</summary>
    public class GuidePages : MonoBehaviour
    {
        [Tooltip("Các trang (con).")]
        [SerializeField] private GameObject[] _pages = new GameObject[0];
        [Tooltip("Mã thẻ của từng trang, cùng thứ tự _pages: tap, boat, queue, crate, ice, pre, rot, small, sea.")]
        [SerializeField] private string[] _ids = new string[0];
        [Tooltip("Thẻ mở từ nút Hướng dẫn trong Menu.")]
        [SerializeField] private string[] _basic = { "tap", "boat" };
        [Tooltip("Số trang \"1 / 2\".")]
        [SerializeField] private TMP_Text _counter;
        [SerializeField] private PanelView _panel;

        private readonly List<GameObject> _sequence = new List<GameObject>();
        private int _page;

        public bool HasPage(string id) => Array.IndexOf(_ids, id) >= 0;

        /// <summary>Mở popup với các thẻ theo mã (mã không có trang bị bỏ qua).</summary>
        public void Open(IEnumerable<string> ids)
        {
            Fill(ids);
            _panel.Show();
        }

        /// <summary>Gọi khi popup mở (PanelView._shown): chưa chọn thẻ (mở từ Menu) thì dùng thẻ cơ bản.</summary>
        public void ShowFirst()
        {
            if (_sequence.Count == 0) Fill(_basic);
            ShowPage(0);
        }

        public void Next()
        {
            if (_page + 1 < _sequence.Count)
            {
                ShowPage(_page + 1);
                return;
            }
            _sequence.Clear();
            if (_panel != null) _panel.Hide();
        }

        private void Fill(IEnumerable<string> ids)
        {
            _sequence.Clear();
            foreach (var id in ids)
            {
                int i = Array.IndexOf(_ids, id);
                if (i >= 0) _sequence.Add(_pages[i]);
            }
        }

        private void ShowPage(int page)
        {
            _page = page;
            var current = page < _sequence.Count ? _sequence[page] : null;
            foreach (var p in _pages) p.SetActive(p == current);
            if (_counter != null) _counter.text = $"{page + 1} / {_sequence.Count}";
        }
    }
}
