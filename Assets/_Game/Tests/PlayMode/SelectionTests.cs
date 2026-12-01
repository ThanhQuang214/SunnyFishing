using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Hình chọn giỏ (SelectionView): chọn → giỏ "Selected", xô đổ vào được "Target"; bỏ chọn (chỗ trống, chạm lại giỏ), đi nước, hoàn tác
    /// → mọi xô về bình thường (không kẹt hình nhấc/nhún).</summary>
    public class SelectionTests
    {
        private const int BasketLevel = 6;   // LV_07 Bông hoa (đổi chỗ 2026-11-26): giỏ hồng có sẵn trên tàu, xô hồng nhận được

        private LevelSession _session;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            _session = Object.FindObjectOfType<LevelSession>();
            TestScene.SkipTutorials();
            _session.Config.InstantMode = true;
            _session.GetComponent<ProgressStore>().enabled = false;
        }

        [TearDown]
        public void TearDown()
        {
            if (_session != null) _session.Config.InstantMode = false;
        }

        [UnityTest]
        public IEnumerator SelectShowsBasketAndTargetsThenClears()
        {
            _session.Load(BasketLevel);
            yield return null;
            var basket = FindBasket();
            Assert.IsNotNull(basket, "Màn thử không có giỏ trên tàu");

            _session.OnTap(basket);
            Assert.IsTrue(Bool(basket, "Selected"), "Giỏ được chọn không nhấc lên");
            Assert.Greater(CountTargets(), 0, "Không xô nào được gợi ý");

            _session.OnTap(null);
            AssertCleared("chạm chỗ trống");

            _session.OnTap(basket);
            _session.OnTap(basket);
            Assert.IsNull(_session.Selected, "Chạm lại giỏ đang chọn không bỏ chọn");
            AssertCleared("chạm lại giỏ");
            _session.OnTap(basket);
            Assert.IsTrue(Bool(basket, "Selected"), "Chạm lần ba không chọn lại");
            _session.OnTap(null);

            // Nước bắt đàn (không đụng giỏ) → giỏ vẫn còn để chọn lại trước khi hoàn tác.
            _session.OnTap(basket);
            var take = _session.Hints.CollectMoves().Find(m => m.Source == null);
            Assert.IsNotNull(take.Action, "Không có nước bắt đàn");
            _session.Perform(take);
            AssertCleared("đi nước");

            _session.OnTap(basket);
            Assert.IsTrue(Bool(basket, "Selected"));
            _session.Undo();
            AssertCleared("hoàn tác");
        }

        private Basket FindBasket()
        {
            var boat = _session.Context.Boat;
            for (int i = 0; i < boat.SlotCount; i++)
                if (boat.Get(i) is Basket b && b.FishCount > 0) return b;
            return null;
        }

        private int CountTargets()
        {
            int n = 0;
            var boat = _session.Context.Boat;
            for (int i = 0; i < boat.SlotCount; i++)
                if (boat.Get(i) != null && Bool(boat.Get(i), "Target")) n++;
            return n;
        }

        private void AssertCleared(string when)
        {
            var boat = _session.Context.Boat;
            for (int i = 0; i < boat.SlotCount; i++)
            {
                var b = boat.Get(i);
                if (b == null) continue;
                Assert.IsFalse(Bool(b, "Selected"), $"Giỏ còn nhấc sau {when}");
                Assert.IsFalse(Bool(b, "Target"), $"Xô còn nhún sau {when}");
            }
        }

        private static bool Bool(Component c, string name)
        {
            var an = c.GetComponent<Animator>();
            return an != null && an.isActiveAndEnabled && an.GetBool(name);
        }
    }
}
