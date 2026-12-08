using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Ô đợi cá (GAME_DESIGN luật 16): cá không có xô thì vào ô, cùng màu dồn vào ô cũ trước, xô mới lên thì cá đợi lên xô
    /// trong cùng nước, không ô nào nhận thì chạm bị từ chối, ô kẹt thì thua, hoàn tác trả ô đợi, Tiếp tục thêm ô.</summary>
    public class FishQueueTests
    {
        private const int Cap = 3;
        private const int LevelsToScan = 12;

        private LevelSession _session;
        private LevelContext _ctx;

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

        [Test]
        public void ColourWithoutBucketGoesToOneEmptySlot()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var fish = TappableFish(FreeColours()[0]);
            int reach = Reach(_ctx.Board.GetSchool(fish));
            _ctx.Queue.Init(3, Cap);
            _session.OnTap(fish);
            Assert.AreEqual(Mathf.Min(reach, Cap), _ctx.Queue.FishCount);
            Assert.AreEqual(fish.Color, _ctx.Queue.ColorOf(0));
            Assert.AreEqual(0, _ctx.Queue.FishIn(1).Count, "Một lần chạm chỉ vào tối đa một ô trống");
        }

        [Test]
        public void SameColourFillsExistingSlotBeforeNewOne()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var color = FreeColours()[0];
            _ctx.Queue.Init(3, 5);
            _ctx.Queue.Add(BoardFish(color, 2), color);
            var fish = TappableFish(color);
            int taken = Mathf.Min(Reach(_ctx.Board.GetSchool(fish)), _ctx.Queue.SlotRoom(color)); // chỉ một ô (luật 2)
            _session.OnTap(fish);
            Assert.AreEqual(Mathf.Min(5, 2 + taken), _ctx.Queue.FishIn(0).Count, "Phải dồn vào ô cũ trước");
            Assert.AreEqual(2 + taken - _ctx.Queue.FishIn(0).Count, _ctx.Queue.FishIn(1).Count);
            Assert.AreEqual(0, _ctx.Queue.FishIn(2).Count);
        }

        [Test]
        public void ColourWithBucketTakesOnlyBucketSpace()
        {
            Assert.IsTrue(LoadWithOverflow(out var fish, out int space, out int reach), "Không màn nào có đàn lớn hơn chỗ trong xô");
            _ctx.Queue.Init(3, Cap);
            int waited = 0, taken = 0;
            foreach (var f in _ctx.Board.Fish)
            {
                f.Waiting += _ => waited++;
                f.Taken += _ => taken++;
            }
            _session.OnTap(fish);
            Assert.AreEqual(0, waited, "Có xô cùng màu: không con nào nằm lại ô đợi");
            Assert.AreEqual(0, _ctx.Queue.FishCount);
            Assert.AreEqual(space, taken, "Lấy đúng chỗ còn của xô");
        }

        [Test]
        public void NoBucketFillsOnlyRoomOfSameColourSlot()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var color = FreeColours()[0];
            _ctx.Queue.Init(3, 10);
            int held = Mathf.Min(6, CountOf(color) - 1); // màn ít cá màu này thì giữ ít hơn 6
            _ctx.Queue.Add(BoardFish(color, held), color);
            var fish = TappableFish(color);
            int expected = Mathf.Min(Reach(_ctx.Board.GetSchool(fish)), 10 - held);
            _session.OnTap(fish);
            Assert.AreEqual(held + expected, _ctx.Queue.FishIn(0).Count, "Đúng chỗ còn của ô cùng màu, không chia sang ô khác");
            Assert.AreEqual(0, _ctx.Queue.FishIn(1).Count);
            Assert.AreEqual(0, _ctx.Queue.FishIn(2).Count);
        }

        [Test]
        public void NoBucketNoSlotTakesOneEmptySlotCapacity()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var fish = TappableFish(FreeColours()[0]);
            _ctx.Queue.Init(3, 10);
            int expected = Mathf.Min(Reach(_ctx.Board.GetSchool(fish)), 10);
            _session.OnTap(fish);
            Assert.AreEqual(expected, _ctx.Queue.FishIn(0).Count, "Cả lượt vào một ô trống");
            Assert.AreEqual(expected, _ctx.Queue.FishCount, "Không chia sang ô thứ hai");
        }

        [Test]
        public void NewBucketFlushesWaitingFishInSameMove()
        {
            Assert.IsTrue(LoadWithBucketAndCrate(out var bucket), "Không có xô thường cùng vật cản");
            var color = bucket.Color;
            int counters = ObstacleCounters();
            _ctx.Queue.Init(3, 30);
            _ctx.Queue.Add(BoardFish(color, bucket.Capacity), color); // cá đợi sẵn đủ làm đầy xô
            Assert.AreEqual(0, _ctx.Combo.Level);
            Assert.IsTrue(_session.Hints.TryBest(out var move));
            _session.Perform(move);
            Assert.GreaterOrEqual(_ctx.Combo.Level, 1, "Xô đầy nhờ cá từ ô đợi vẫn tính combo");
            Assert.Less(ObstacleCounters(), counters, "Xô đầy nhờ cá từ ô đợi phải trừ bộ đếm vật cản");
        }

        [Test]
        public void BucketArrivingWithoutAnyFullBucketFlushesWaitingFish()
        {
            Assert.IsTrue(LoadWithEmptySlotAndPlainNext(out var color), "Không màn nào có chỗ trống + xô thường kế tiếp có cá");
            _ctx.Queue.Init(3, 30);
            _ctx.Queue.Add(BoardFish(color, 2), color);
            new TurnResolver(_ctx, _session.Hints).EndMove();
            Assert.AreEqual(0, _ctx.Queue.FishCount, "Xô mới lên tàu trong nước không có xô đầy: cá đợi phải lên xô ngay");
        }

        [Test]
        public void NoSlotAcceptsColourRejectsTap()
        {
            Assert.IsTrue(LoadWithFreeColours(2), "Không màn nào có hai màu chưa có xô");
            var colours = FreeColours();
            var fish = TappableFish(colours[1]); // lấy trước khi ô đợi đầy (đầy rồi thì không còn nước nào)
            _ctx.Queue.Init(1, 2);
            _ctx.Queue.Add(BoardFish(colours[0], 2), colours[0]);
            var school = _ctx.Board.GetSchool(fish);
            int shaken = 0;
            foreach (var f in school) f.Blocked += () => shaken++;
            int fishLeft = _ctx.CountFishLeft();
            _session.OnTap(fish);
            Assert.AreEqual(0, _session.Moves, "Chạm bị từ chối không tính nước");
            Assert.AreEqual(school.Count, shaken, "Cả đàn phải lắc");
            Assert.AreEqual(fishLeft, _ctx.CountFishLeft());
        }

        [Test]
        public void StuckQueueLosesButFreeSlotDoesNot()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var color = FreeColours()[0];
            for (int s = 0; s < _ctx.Boat.SlotCount; s++) _ctx.Boat.Clear(s); // không xô nào nhận cá
            var turns = new TurnResolver(_ctx, _session.Hints);
            _ctx.Queue.Init(2, 2);
            _ctx.Queue.Add(BoardFish(color, 2), color);
            Assert.AreEqual(LevelStatus.Playing, turns.Begin(), "Còn ô trống thì còn nước đi");
            _ctx.Queue.Init(1, 2);
            _ctx.Queue.Add(BoardFish(color, 2), color);
            Assert.IsTrue(_ctx.Queue.IsStuck(_ctx.Boat));
            Assert.AreEqual(LevelStatus.Lost, turns.Begin(), "Ô đợi kẹt, không xô nhận → thua");
        }

        [Test]
        public void StuckLosesEvenWhenAnotherColourHasBucketSpace()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var bucketFish = BucketSpaceFish();
            Assert.IsNotNull(bucketFish, "Không có cá màu có xô còn chỗ");
            var free = FreeColours();
            _ctx.Queue.Init(1, 2);
            _ctx.Queue.Add(BoardFish(free[0], 2), free[0]);
            Assert.Greater(_ctx.Boat.SpaceFor(bucketFish.Color), 0);
            Assert.AreEqual(LevelStatus.Lost, new TurnResolver(_ctx, _session.Hints).Begin(), "Kẹt là thua ngay, dù xô màu khác còn chỗ");
        }

        [Test]
        public void ColourWithBucketSpaceButNoSlotRejectsTap()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var fish = BucketSpaceFish();
            Assert.IsNotNull(fish, "Không có cá màu có xô còn chỗ");
            var free = FreeColours();
            _ctx.Queue.Init(1, 2);
            _ctx.Queue.Add(BoardFish(free[0], 1), free[0]); // ô duy nhất giữ màu khác, chưa đầy
            Assert.IsFalse(_ctx.Queue.HasSlotFor(fish.Color));
            int shaken = 0;
            foreach (var f in _ctx.Board.GetSchool(fish)) f.Blocked += () => shaken++;
            _session.OnTap(fish);
            Assert.AreEqual(0, _session.Moves, "Không ô nào nhận màu: chạm bị từ chối dù xô còn chỗ");
            Assert.Greater(shaken, 0, "Đàn phải lắc");
        }

        [Test]
        public void UndoRestoresQueue()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var fish = TappableFish(FreeColours()[0]);
            _ctx.Queue.Init(3, Cap);
            string before = Dump();
            _session.OnTap(fish);
            Assert.AreEqual(1, _session.Moves);
            Assert.AreNotEqual(before, Dump(), "Chạm phải đưa cá vào ô đợi");
            _session.Undo();
            Assert.AreEqual(before, Dump());
            Assert.IsTrue(fish.OnBoard);
        }

        [Test]
        public void UndoAfterMoveShowsRestedFish()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var fish = TappableFish(FreeColours()[0]);
            _ctx.Queue.Init(3, Cap);
            _session.OnTap(fish);
            Assert.Greater(_ctx.Queue.FishCount, 0, "Cá phải nằm ô đợi (hình ẩn)");
            _session.Undo();
            AssertBoardFishVisible();
        }

        [Test]
        public void UndoAfterLossShowsRestedFish()
        {
            Assert.IsTrue(LoadWithFreeColours(1), "Không màn nào có màu chưa có xô");
            var free = FreeColours();
            var fish = TappableFish(free[0]);
            _ctx.Queue.Init(1, 2);
            _session.OnTap(fish);
            Assert.AreEqual(LevelStatus.Lost, new TurnResolver(_ctx, _session.Hints).Begin(), "Ô đợi kẹt → thua");
            _session.Undo();
            AssertBoardFishVisible();
        }

        // Cá về bàn phải thấy được và chạm được (hoàn tác không được làm cá "mất").
        private void AssertBoardFishVisible()
        {
            foreach (var f in _ctx.Board.Fish)
            {
                if (!f.OnBoard) continue;
                Assert.IsNotNull(f.GetComponentInChildren<Renderer>(false), $"{f.name}: hình còn ẩn");
                foreach (var c in f.GetComponents<Collider>()) Assert.IsTrue(c.enabled, $"{f.name}: chạm còn tắt");
            }
        }

        [Test]
        public void ReviveAddsSlotUpToFour()
        {
            Assert.IsTrue(LoadWithFreeColours(0));
            _ctx.Queue.Init(3, Cap);
            Assert.IsTrue(_ctx.Queue.TryAddSlot());
            Assert.AreEqual(4, _ctx.Queue.SlotCount);
            Assert.IsFalse(_ctx.Queue.TryAddSlot(), "Tối đa 4 ô");
            Assert.AreEqual(4, FishQueue.MaxSlots);
        }

        private Fish BucketSpaceFish()
        {
            foreach (var m in _session.Hints.CollectMoves())
            {
                var f = m.Target.GetComponent<Fish>();
                if (m.Action is TakeSchoolAction && f != null && _ctx.Boat.SpaceFor(f.Color) > 0) return f;
            }
            return null;
        }

        private string Dump()
        {
            var q = _ctx.Queue;
            var sb = new System.Text.StringBuilder($"{q.SlotCount}x{q.Capacity}");
            for (int i = 0; i < q.SlotCount; i++)
            {
                sb.Append($" [{(q.ColorOf(i) != null ? q.ColorOf(i).name : "-")}:");
                foreach (var f in q.FishIn(i)) sb.Append(f.GetInstanceID()).Append(',');
                sb.Append(']');
            }
            return sb.ToString();
        }

        private int ObstacleCounters()
        {
            int n = 0;
            foreach (var item in _ctx.Board.Items) n += item.CounterLeft;
            return n;
        }

        // Màu còn cá trên bàn mà không xô nào trên tàu nhận (cá đi vào ô đợi chứ không lên xô).
        private List<FishColor> FreeColours()
        {
            var list = new List<FishColor>();
            foreach (var f in _ctx.Board.Fish)
                if (f.OnBoard && !list.Contains(f.Color) && _ctx.Boat.SpaceFor(f.Color) == 0 && TappableFish(f.Color) != null) list.Add(f.Color);
            return list;
        }

        private bool LoadWithFreeColours(int count)
        {
            for (int level = 0; level < LevelsToScan; level++)
            {
                _session.Load(level);
                _ctx = _session.Context;
                if (FreeColours().Count >= count) return true;
            }
            return false;
        }

        private bool LoadWithOverflow(out Fish tap, out int space, out int reach)
        {
            (tap, space, reach) = (null, 0, 0);
            for (int level = 0; level < LevelsToScan; level++)
            {
                _session.Load(level);
                _ctx = _session.Context;
                foreach (var f in _ctx.Board.Fish)
                {
                    if (!f.OnBoard) continue;
                    space = _ctx.Boat.SpaceFor(f.Color);
                    reach = Reach(_ctx.Board.GetSchool(f));
                    if (space > 0 && reach > space) { tap = f; return true; }
                }
            }
            return false;
        }

        private bool LoadWithBucketAndCrate(out Bucket bucket)
        {
            bucket = null;
            for (int level = 0; level < LevelsToScan; level++)
            {
                _session.Load(level);
                _ctx = _session.Context;
                bucket = FirstPlainBucket();
                if (bucket != null && ObstacleCounters() > 0 && CountOf(bucket.Color) >= bucket.Capacity + 5) return true;
            }
            return false;
        }

        // Dọn chỗ đầu tàu để xô kế tiếp của hàng chờ (xô thường, màu còn ≥ 2 cá, Capacity ≥ 3) lên tàu trong EndMove.
        private bool LoadWithEmptySlotAndPlainNext(out FishColor color)
        {
            color = null;
            for (int level = 0; level < LevelsToScan; level++)
            {
                _session.Load(level);
                _ctx = _session.Context;
                if (_ctx.Spawner.Queue.Count == 0 || _ctx.Spawner.Queue[0].Basket != null) continue;
                var next = _ctx.Spawner.Queue[0];
                if (next.Capacity < 3 || CountOf(next.Color) < 2 || _ctx.Boat.Get(0) == null) continue;
                _ctx.Boat.Clear(0);
                color = next.Color;
                return true;
            }
            return false;
        }

        private Bucket FirstPlainBucket()
        {
            for (int s = 0; s < _ctx.Boat.SlotCount; s++)
            {
                var b = _ctx.Boat.Get(s);
                if (b != null && b.GetType() == typeof(Bucket) && b.Color != null && b.Count == 0) return b;
            }
            return null;
        }

        private int CountOf(FishColor color)
        {
            int n = 0;
            foreach (var f in _ctx.Board.Fish)
                if (f.OnBoard && f.Color == color) n++;
            return n;
        }

        private List<Fish> BoardFish(FishColor color, int count)
        {
            var list = new List<Fish>();
            foreach (var f in _ctx.Board.Fish)
                if (list.Count < count && f.OnBoard && f.Color == color) list.Add(f);
            Assert.AreEqual(count, list.Count, "Không đủ cá để dựng ô đợi");
            return list;
        }

        // Cá có đàn chạm được (đúng như người chơi chạm), cùng màu `color`.
        private Fish TappableFish(FishColor color)
        {
            foreach (var m in _session.Hints.CollectMoves())
            {
                var f = m.Target.GetComponent<Fish>();
                if (m.Action is TakeSchoolAction && f != null && f.Color == color) return f;
            }
            return null;
        }

        private int Reach(List<Fish> school)
        {
            var removed = new HashSet<BoardItem>();
            for (bool more = true; more;)
            {
                more = false;
                foreach (var f in school)
                    if (!removed.Contains(f) && _ctx.Board.CanExit(f, _ctx.Current.DirAt(f.Origin), removed)) more = removed.Add(f);
            }
            return removed.Count;
        }
    }
}
