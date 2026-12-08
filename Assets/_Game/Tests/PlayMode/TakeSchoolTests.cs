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
            var ctx = _session.Context;
            int space = ctx.Boat.SpaceFor(school[0].Color) + ctx.Queue.SpaceFor(school[0].Color); // xô + ô đợi (luật 16)
            Assert.Less(space, Reach(school), "Màn thử phải có đàn đỏ nhiều hơn chỗ trong xô và ô đợi");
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
            Assert.Greater(MeanY(fromTop), MeanY(fromBottom) + 0.5f, "Chạm đỉnh phải lấy cá phía trên, chạm đáy lấy cá phía dưới");
        }

        // Luật 2 (2026-12-07): chạm đàn không con nào ra được → cả đàn báo Blocked (View lắc), không đi nước; đàn ra được thì không báo.
        [UnityTest]
        public IEnumerator TapBlockedSchoolShakesWithoutMoving()
        {
            _session.Load(0);
            yield return null;
            var board = _session.Context.Board;
            List<Fish> blocked = null;
            foreach (var f in board.Fish)
                if (blocked == null && f.OnBoard && !AnyExits(board.GetSchool(f))) blocked = board.GetSchool(f);
            Assert.IsNotNull(blocked, "Màn 1 không có đàn bị chặn");
            int shaken = 0;
            foreach (var f in blocked) f.Blocked += () => shaken++;

            _session.OnTap(blocked[0]);
            Assert.AreEqual(0, _session.Moves, "Chạm đàn bị chặn mà vẫn đi nước");
            Assert.AreEqual(blocked.Count, shaken, "Không phải cả đàn bị chặn đều lắc");
            Assert.IsTrue(blocked[0].OnBoard);

            Assert.IsTrue(_session.Hints.TryBest(out var free));
            var freeFish = free.Target.GetComponent<Fish>();
            bool freeShaken = false;
            freeFish.Blocked += () => freeShaken = true;
            _session.OnTap(freeFish);
            Assert.IsFalse(freeShaken, "Đàn ra được cũng lắc");
        }

        // Luật 1 (2026-12-08): mọi ô phía trước cùng hàng phải trống — thùng cách 3 ô và cá khác màu cách 2 ô đều chặn.
        [UnityTest]
        public IEnumerator CrateAndFishFarAheadBothBlock()
        {
            _session.Load(2);
            yield return null;
            var ctx = _session.Context;
            Assert.IsTrue(FindRoomyExit(out var fish, out var dir), "Màn 3 không có cá thoát được với 3 ô trống phía trước");
            Fish other = null;
            foreach (var f in ctx.Board.Fish)
                if (f.OnBoard && f.Color != fish.Color) { other = f; break; }
            other.PlaceAt(fish.Origin + dir * 2, ctx.Board);
            ctx.Board.Refresh();
            Assert.IsFalse(ctx.Board.CanExit(fish, dir), "Cá khác màu ở xa phía trước cùng hàng phải chặn");
            other.PlaceAt(new Vector2Int(int.MinValue / 2, 0), ctx.Board); // dời khỏi hàng để thử riêng thùng
            ctx.Board.Refresh();
            Assert.IsTrue(ctx.Board.CanExit(fish, dir));

            var crate = FindCrate(ctx);
            crate.PlaceAt(fish.Origin + dir * 3, ctx.Board);
            ctx.Board.Refresh();
            Assert.IsFalse(ctx.Board.CanExit(fish, dir), "Thùng cách 3 ô cùng hàng phải chặn");
            Assert.IsTrue(ctx.Board.CanExit(fish, dir, new HashSet<BoardItem> { crate }), "Vật cản trong tập bỏ qua thì không chặn");
        }

        // Cá đứng sau cá cùng lượt chạm: bị chặn khi lẻ loi, nhưng ra được nếu con trước nằm trong tập `ignore`.
        [UnityTest]
        public IEnumerator FishBehindLeavingFishExitsInSameTap()
        {
            _session.Load(2);
            yield return null;
            var board = _session.Context.Board;
            Assert.IsTrue(FindRoomyExit(out var front, out var dir), "Màn 3 không có cá thoát được với 3 ô trống phía trước");
            Fish back = null;
            foreach (var f in board.Fish)
                if (f.OnBoard && f != front) { back = f; break; }
            var origin = front.Origin;
            front.PlaceAt(origin + dir * 2, board);
            back.PlaceAt(origin, board);
            board.Refresh();
            Assert.IsFalse(board.CanExit(back, dir), "Cá đứng ngay sau cá khác phải bị chặn");
            Assert.IsTrue(board.CanExit(back, dir, new HashSet<BoardItem> { front }), "Con trước đi cùng lượt thì con sau phải ra được");
        }

        private bool FindRoomyExit(out Fish fish, out Vector2Int dir)
        {
            var ctx = _session.Context;
            (fish, dir) = (null, Vector2Int.zero);
            foreach (var f in ctx.Board.Fish)
            {
                var d = ctx.Current.DirAt(f.Origin);
                if (!f.OnBoard || !ctx.Board.CanExit(f, d) || !ctx.Board.InBounds(f.Origin + d * 3)) continue;
                if (ctx.Board.ItemsAt(f.Origin + d * 2).Count > 0 || ctx.Board.ItemsAt(f.Origin + d * 3).Count > 0) continue;
                (fish, dir) = (f, d);
                return true;
            }
            return false;
        }

        private static Crate FindCrate(LevelContext ctx)
        {
            foreach (var item in ctx.Board.Items)
                if (item is Crate c && c.OnBoard) return c;
            Assert.Fail("Màn không có thùng");
            return null;
        }

        private bool AnyExits(List<Fish> school)
        {
            if (school.Count == 0) return true; // cá bị khoá: bỏ qua
            foreach (var f in school)
                if (_session.Context.Board.CanExit(f, _session.Context.Current.DirAt(f.Origin))) return true;
            return false;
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
