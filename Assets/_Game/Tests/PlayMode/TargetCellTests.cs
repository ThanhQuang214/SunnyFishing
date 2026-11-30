using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Ô mục tiêu + xô mục tiêu (GAME_DESIGN luật 13) trên màn 13 "Hoa sen": xô đầu tàu gom cá như xô thường,
    /// chạm xô rồi chạm ô → cá rơi vào ô, ô sáng; sáng hết thì xô rời tàu; hoàn tác trả lại; cá khác màu không rơi vào ô.</summary>
    public class TargetCellTests
    {
        private const int LotusIndex = 12;
        private LevelSession _session;
        private TargetCell[] _targets;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            _session = Object.FindObjectOfType<LevelSession>();
            TestScene.SkipTutorials();
            _session.GetComponent<ProgressStore>().enabled = false;
            _session.Config.InstantMode = true;
            _session.Load(LotusIndex);
            _targets = _session.Context.Level.GetComponentsInChildren<TargetCell>();
        }

        [TearDown]
        public void TearDown() => _session.Config.InstantMode = false;

        [Test]
        public void TargetBucketCollectsFishThenPoursIntoTargets()
        {
            var tb = _session.Context.Boat.Get(0) as TargetBucket;
            Assert.IsNotNull(tb, "chỗ đầu tàu là xô mục tiêu");
            Assert.AreEqual(4, _targets.Length);
            Assert.AreEqual(4, tb.Badge, "số trên xô = số cá còn cần gom");

            Assert.IsTrue(FindTake(tb.Color, out var take), "chạm đàn cùng màu được");
            _session.Perform(take);
            int held = tb.Count;
            Assert.Greater(held, 0, "xô mục tiêu nhận cá như xô thường");
            Assert.LessOrEqual(held, 4);

            Assert.IsTrue(FindPour(out var pour), "xô có cá → đổ vào ô mục tiêu được");
            _session.Perform(pour);
            Assert.AreEqual(held, CountLit(), "mỗi ô nhận 1 cá");
            Assert.AreEqual(0, tb.Count);
            foreach (var t in _targets)
                if (t.Lit) Assert.AreEqual(t.Color, _session.Context.Board.FishAt(t.Origin).Color);

            _session.Undo();
            Assert.AreEqual(0, CountLit());
            Assert.AreEqual(held, tb.Count, "hoàn tác trả cá về xô");
        }

        [Test]
        public void TargetBucketLeavesFirstSlotWhenAllLit()
        {
            var boat = _session.Context.Boat;
            var tb = boat.Get(0) as TargetBucket;
            for (int i = 0; i < 12 && CountLit() < _targets.Length; i++)
            {
                if (FindPour(out var pour)) _session.Perform(pour);
                else if (FindTake(tb.Color, out var take)) _session.Perform(take);
                else break;
            }
            Assert.AreEqual(_targets.Length, CountLit());
            Assert.IsFalse(boat.Get(0) is TargetBucket, "sáng hết → xô mục tiêu rời tàu, chỗ đầu thành chỗ thường");

            _session.Undo();
            Assert.AreSame(tb, boat.Get(0), "hoàn tác trả xô mục tiêu về chỗ đầu");
        }

        [Test]
        public void OtherColorsNeverDropOnTargetCells()
        {
            var board = _session.Context.Board;
            foreach (var t in _targets)
            {
                Assert.AreEqual(1, board.DropRank(t.Origin, t.Color));
                foreach (var c in _session.Kit.Palette)
                    if (c != t.Color) Assert.AreEqual(-1, board.DropRank(t.Origin, c), $"{c.Code} không được rơi vào ô {t.Origin}");
            }
        }

        [Test]
        public void GreedyBotLightsAllTargetsBeforeWinning()
        {
            LevelBot.PlayGreedy(_session);
            Assert.AreEqual(LevelStatus.Won, _session.Status);
            Assert.AreEqual(_targets.Length, CountLit());
        }

        private bool FindTake(FishColor color, out Move take)
        {
            foreach (var m in _session.Hints.CollectMoves())
            {
                var fish = m.Target != null ? m.Target.GetComponent<Fish>() : null;
                if (!(m.Action is TakeSchoolAction) || fish == null || fish.Color != color) continue;
                take = m;
                return true;
            }
            take = default;
            return false;
        }

        private bool FindPour(out Move pour)
        {
            foreach (var m in _session.Hints.CollectMoves())
                if (m.Action is PourTargetAction)
                {
                    pour = m;
                    return true;
                }
            pour = default;
            return false;
        }

        private int CountLit()
        {
            int n = 0;
            foreach (var t in _targets)
                if (t.Lit) n++;
            return n;
        }
    }
}
