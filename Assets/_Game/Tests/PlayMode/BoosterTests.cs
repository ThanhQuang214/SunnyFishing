using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Booster (GAME_DESIGN luật 10): Chọn cá (0), Bánh lái (1), Phá vật cản (2) — thứ tự trên LevelSession.</summary>
    public class BoosterTests
    {
        private const int Pick = 0, Helm = 1, Break = 2;
        private const int RainbowLevel = 4;              // màn 5 (Cầu vồng, đổi chỗ 2026-11-26): xoay 8 lượt, có đá
        private static readonly int[] IceLevels = { 3, 5, 7, 9, 10, 11 };

        private LevelSession _session;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            _session = Object.FindObjectOfType<LevelSession>();
            TestScene.SkipTutorials();
            Assert.IsNotNull(_session, "Scene Main thiếu LevelSession");
            Assert.AreEqual(3, _session.BoosterCount, "LevelSession phải có 3 booster");
            _session.Config.InstantMode = true;
            _session.GetComponent<ProgressStore>().enabled = false; // không ghi tiến độ thật khi bot thắng
        }

        [TearDown]
        public void TearDown()
        {
            if (_session != null) _session.Config.InstantMode = false;
        }

        [UnityTest]
        public IEnumerator HelmRotatesChosenWayWithoutUsingTurn()
        {
            _session.Load(RainbowLevel);
            yield return null;
            var current = _session.Context.Current;
            var dir = current.Direction;
            int turns = current.TurnsLeft;
            Assert.IsFalse(_session.TryUseBooster(Helm, null, Vector2Int.zero), "Bánh lái phải chờ chọn mũi tên");

            Assert.IsTrue(_session.TryUseBooster(Helm, HelmArrow(true), Vector2Int.zero));
            Assert.AreEqual(Directions.Next(dir), current.Direction, "Mũi tên cùng chiều kim đồng hồ: xoay một nấc theo chiều kim đồng hồ");
            Assert.AreEqual(turns, current.TurnsLeft, "Bánh lái không được trừ lượt xoay");
            Assert.AreEqual(0, _session.Moves, "Bánh lái không tính là một nước");
            _session.Undo();
            Assert.AreEqual(dir, current.Direction, "Hoàn tác phải trả lại hướng cũ");

            Assert.IsTrue(_session.TryUseBooster(Helm, HelmArrow(false), Vector2Int.zero));
            Assert.AreEqual(Directions.Prev(dir), current.Direction, "Mũi tên ngược chiều: xoay một nấc ngược chiều kim đồng hồ");
            Assert.IsFalse(current.LastClockwise);
        }

        [UnityTest]
        public IEnumerator HelmButtonShowsArrowsAndArrowUsesBooster()
        {
            _session.Load(RainbowLevel);
            yield return null;
            var bar = Object.FindObjectOfType<BoosterBarView>();
            var options = HelmArrow(true).GetComponentInParent<PanelView>(true);
            var dir = _session.Context.Current.Direction;

            _session.SelectBooster(Helm);
            Assert.AreEqual(Helm, _session.ActiveBooster);
            Assert.IsTrue(options.IsOpen, "Chọn Bánh lái phải hiện hai mũi tên trên nút");

            bar.UseOption(HelmArrow(false));
            Assert.AreEqual(-1, _session.ActiveBooster);
            Assert.IsFalse(options.IsOpen, "Dùng xong thì cất mũi tên");
            Assert.AreEqual(Directions.Prev(dir), _session.Context.Current.Direction);
        }

        [UnityTest]
        public IEnumerator BreakDestroysStoneAndUndoRestores()
        {
            _session.Load(RainbowLevel);
            yield return null;
            var stone = FindOnBoard<Stone>();
            Assert.IsNotNull(stone, "Màn 7 phải có đá");
            Assert.IsTrue(_session.TryUseBooster(Break, null, stone.Origin), "Phá vật cản phải nhận đá (chạm theo ô)");
            Assert.IsFalse(stone.OnBoard, "Đá phải vỡ");
            _session.Undo();
            Assert.IsTrue(stone.OnBoard, "Hoàn tác phải trả đá lại");
        }

        [UnityTest]
        public IEnumerator PickTakesIceLockedFishAndMeltsIce()
        {
            Fish fish = null;
            foreach (int level in IceLevels)
            {
                _session.Load(level);
                yield return null;
                fish = FindLockedFishWithSpace();
                if (fish != null) break;
            }
            if (fish == null) Assert.Inconclusive("Không màn nào có cá bị băng khoá mà tàu đang có xô cùng màu");
            var ice = FindIceOver(fish);
            Assert.IsTrue(_session.TryUseBooster(Pick, fish, fish.Origin), "Chọn cá phải nhận cá bị băng khoá");
            Assert.IsFalse(fish.OnBoard, "Cá được chọn phải lên xô");
            Assert.IsFalse(ice.OnBoard, "Băng phủ cá được chọn phải tan");
            Assert.AreEqual(1, _session.Moves, "Chọn cá tính là một nước");
            _session.Undo();
            Assert.IsTrue(fish.OnBoard && ice.OnBoard, "Hoàn tác phải trả cá và băng lại");
        }

        [UnityTest]
        public IEnumerator PickTakesBlockedFish()
        {
            _session.Load(0);
            yield return null;
            var fish = FindBlockedFishWithSpace();
            if (fish == null) Assert.Inconclusive("Màn 1 không có cá bị chặn cùng màu xô trên tàu");
            Assert.IsTrue(_session.TryUseBooster(Pick, fish, fish.Origin));
            Assert.IsFalse(fish.OnBoard, "Cá bị chặn vẫn phải lên xô bằng booster");
        }

        [UnityTest]
        public IEnumerator BoostersDoNotChangeStars()
        {
            _session.Load(RainbowLevel);
            yield return null;
            int stars = _session.Stars;
            _session.TryUseBooster(Helm, HelmArrow(true), Vector2Int.zero);
            var stone = FindOnBoard<Stone>();
            _session.TryUseBooster(Break, null, stone.Origin);
            Assert.AreEqual(stars, _session.Stars, "Booster không được trừ sao");
        }

        // Mũi tên thật trên nút Bánh lái (PF_Hud) — kiểm luôn prefab đã gắn HelmTurn hai chiều.
        private static HelmTurn HelmArrow(bool clockwise)
        {
            foreach (var t in Object.FindObjectsOfType<HelmTurn>(true))
                if (t.Clockwise == clockwise) return t;
            Assert.Fail($"PF_Hud thiếu mũi tên Bánh lái {(clockwise ? "cùng" : "ngược")} chiều kim đồng hồ");
            return null;
        }

        private T FindOnBoard<T>() where T : BoardItem
        {
            foreach (var item in _session.Context.Board.Items)
                if (item.OnBoard && item is T t) return t;
            return null;
        }

        private Fish FindLockedFishWithSpace()
        {
            var ctx = _session.Context;
            foreach (var f in ctx.Board.Fish)
                if (f.OnBoard && ctx.Board.IsLocked(f) && ctx.Boat.SpaceFor(f.Color) > 0) return f;
            return null;
        }

        private Fish FindBlockedFishWithSpace()
        {
            var ctx = _session.Context;
            foreach (var f in ctx.Board.Fish)
            {
                if (!f.OnBoard || ctx.Boat.SpaceFor(f.Color) == 0) continue;
                if (!ctx.Board.CanExit(f, ctx.Current.DirAt(f.Origin))) return f;
            }
            return null;
        }

        private Obstacle FindIceOver(Fish fish)
        {
            foreach (var item in _session.Context.Board.ItemsAt(fish.Origin))
                if (item.OnBoard && item.LocksFish(fish) && item is Obstacle o) return o;
            return null;
        }
    }
}
