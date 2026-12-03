using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Chạm đàn cá (GAME_DESIGN luật 2): xô thiếu chỗ → cá gần ô được chạm đi trước, con được chạm (nếu thoát được) đi đầu;
    /// xô đủ chỗ → chạm đâu cũng ra cùng tập cá; bot thử thêm chỗ chạm khi thiếu chỗ.</summary>
    public class TakeSchoolTests
    {
        private const int Mushroom = 1; // màn 2: đàn đỏ 47 con, ra được 28, xô đỏ còn 14 chỗ lúc mở màn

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
        public IEnumerator ShortSpaceTakesFishNearTap()
        {
            _session.Load(Mushroom);
            yield return null;
            var school = SchoolOf("R");
            int space = _session.Context.Boat.SpaceFor(school[0].Color);
            Assert.Less(space, Reach(school), "Màn thử phải có đàn đỏ nhiều hơn chỗ trong xô");
            Fish top = school[0], bottom = school[0];
            foreach (var f in school)
            {
                if (f.Origin.y > top.Origin.y) top = f;
                if (f.Origin.y < bottom.Origin.y) bottom = f;
            }
            var fromTop = TakenAfterTap(top.Origin);
            var fromBottom = TakenAfterTap(bottom.Origin);
            Assert.AreEqual(space, fromTop.Count);
            Assert.AreEqual(space, fromBottom.Count);
            Assert.Greater(MeanY(fromTop), MeanY(fromBottom) + 1f, "Chạm đỉnh phải lấy cá phía trên, chạm đáy lấy cá phía dưới");
        }

        [UnityTest]
        public IEnumerator TappedExitableFishLeavesFirst()
        {
            _session.Load(Mushroom);
            yield return null;
            foreach (var cell in FrontierCells(SchoolOf("R")))
            {
                var order = TakenAfterTap(cell);
                Assert.AreEqual(cell, order[0], $"Chạm con đang thoát được ở {cell} thì chính nó đi đầu");
            }
        }

        [UnityTest]
        public IEnumerator EnoughSpaceTakesSameFishWhereverTapped()
        {
            _session.Load(0);
            yield return null;
            var school = SchoolWithRoom();
            Assert.IsNotNull(school, "Màn 1 phải có đàn mà xô đủ chỗ cho mọi con ra được");
            var a = new HashSet<Vector2Int>(TakenAfterTap(school[0].Origin));
            var b = new HashSet<Vector2Int>(TakenAfterTap(school[school.Count - 1].Origin));
            Assert.IsTrue(a.SetEquals(b), "Xô đủ chỗ thì chạm đâu cũng ra cùng tập cá");
        }

        [UnityTest]
        public IEnumerator BotTriesSeveralTapsWhenSpaceIsShort()
        {
            _session.Load(Mushroom);
            yield return null;
            var school = new HashSet<Fish>(SchoolOf("R"));
            int taps = 0;
            foreach (var m in _session.Hints.CollectBotMoves())
                if (m.Action is TakeSchoolAction && school.Contains(m.Target.GetComponent<Fish>())) taps++;
            Assert.Greater(taps, 1, "Thiếu chỗ thì bot phải có nhiều chỗ chạm cho cùng một đàn");
        }

        // Chạm như người chơi (LevelSession.OnTap) rồi trả về ô của các cá đi theo thứ tự; dựng lại màn để chạm lần sau.
        private List<Vector2Int> TakenAfterTap(Vector2Int cell)
        {
            int level = _session.LevelIndex;
            _session.Load(level);
            var order = new List<Vector2Int>();
            foreach (var f in _session.Context.Board.Fish)
            {
                var fish = f;
                if (fish.OnBoard) fish.Taken += _ => order.Add(fish.Origin);
            }
            _session.OnTap(_session.Context.Board.FishAt(cell));
            return order;
        }

        private List<Fish> SchoolOf(string code)
        {
            List<Fish> best = null;
            foreach (var f in _session.Context.Board.Fish)
            {
                if (!f.OnBoard || f.Color.Code != code) continue;
                var school = _session.Context.Board.GetSchool(f);
                if (best == null || school.Count > best.Count) best = school;
            }
            return best;
        }

        private List<Fish> SchoolWithRoom()
        {
            foreach (var f in _session.Context.Board.Fish)
            {
                if (!f.OnBoard) continue;
                var school = _session.Context.Board.GetSchool(f);
                int reach = Reach(school);
                if (school.Count > 1 && reach > 1 && reach <= _session.Context.Boat.SpaceFor(f.Color)) return school;
            }
            return null;
        }

        // Số con ra được nếu xô không giới hạn (gỡ dần các con đang thoát được).
        private int Reach(List<Fish> school)
        {
            var ctx = _session.Context;
            var removed = new HashSet<BoardItem>();
            for (bool more = true; more;)
            {
                more = false;
                foreach (var f in school)
                    if (!removed.Contains(f) && ctx.Board.CanExit(f, ctx.Current.DirAt(f.Origin), removed)) more = removed.Add(f);
            }
            return removed.Count;
        }

        private List<Vector2Int> FrontierCells(List<Fish> school)
        {
            var cells = new List<Vector2Int>();
            foreach (var f in school)
                if (_session.Context.Board.CanExit(f, _session.Context.Current.DirAt(f.Origin))) cells.Add(f.Origin);
            return cells;
        }

        private static float MeanY(List<Vector2Int> cells)
        {
            float sum = 0f;
            foreach (var c in cells) sum += c.y;
            return sum / cells.Count;
        }
    }
}
