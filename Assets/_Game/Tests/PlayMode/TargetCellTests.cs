using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Ô mục tiêu (GAME_DESIGN luật 13) trên màn 13 "Hoa sen": thả giỏ ra biển làm sáng ô, hoàn tác trả lại,
    /// cá khác màu không rơi vào ô, còn ô chưa sáng thì chưa thắng.</summary>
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
        public void SeaPourLightsTargetsAndUndoRestores()
        {
            Assert.AreEqual(4, _targets.Length);
            Assert.IsTrue(_session.Context.Board.AnyGoalPending());
            Assert.IsTrue(FindSeaPour(out var pour), "giỏ xanh lá phải thả ra biển được ngay");
            Assert.IsTrue(pour.Action.MakesProgress(pour), "làm sáng ô mục tiêu = nước có tiến triển");

            _session.Perform(pour);
            Assert.AreEqual(2, CountLit(), "thả cạnh một lá sen → sáng 2 ô của lá đó");
            foreach (var t in _targets)
                if (t.Lit) Assert.AreEqual(t.Color, _session.Context.Board.FishAt(t.Origin).Color);

            _session.Undo();
            Assert.AreEqual(0, CountLit());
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
        public void TargetBucketHoldsFirstSlotUntilAllTargetsLit()
        {
            var boat = _session.Context.Boat;
            var tb = boat.Get(0) as TargetBucket;
            Assert.IsNotNull(tb, "chỗ đầu tàu là xô mục tiêu");
            Assert.AreEqual(4, tb.Capacity, "sức chứa = số ô mục tiêu cùng màu");
            Assert.AreEqual(0, tb.SpaceFor(tb.Color), "xô mục tiêu không nhận cá");

            Assert.IsTrue(FindSeaPour(out var pour));
            _session.Perform(pour);
            Assert.AreEqual(2, tb.Count, "đầy theo số ô đã sáng");
            Assert.AreSame(tb, boat.Get(0));

            Assert.IsTrue(FindSeaPour(out pour));
            _session.Perform(pour);
            Assert.AreEqual(4, CountLit());
            Assert.IsFalse(boat.Get(0) is TargetBucket, "sáng hết → xô mục tiêu rời tàu, chỗ đầu thành chỗ thường");

            _session.Undo();
            Assert.AreSame(tb, boat.Get(0), "hoàn tác trả xô mục tiêu về chỗ đầu");
            Assert.AreEqual(2, tb.Count);
        }

        [Test]
        public void GreedyBotLightsAllTargetsBeforeWinning()
        {
            LevelBot.PlayGreedy(_session);
            Assert.AreEqual(LevelStatus.Won, _session.Status);
            Assert.AreEqual(_targets.Length, CountLit());
        }

        // Nước thả ra biển làm sáng nhiều ô nhất (Score cộng thưởng theo số ô mục tiêu sáng).
        private bool FindSeaPour(out Move pour)
        {
            pour = default;
            float best = float.MinValue;
            foreach (var m in _session.Hints.CollectMoves())
            {
                if (!(m.Action is PourBasketAction) || m.Target.GetComponent<Fish>() == null || m.Action.Score(m) <= best) continue;
                best = m.Action.Score(m);
                pour = m;
            }
            return best > float.MinValue;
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
