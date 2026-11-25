using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Combo (GAME_DESIGN luật 11): +1 mỗi nước làm đầy ≥ 1 xô, nước không đầy xô nào → 0; hoàn tác trả mức cũ.</summary>
    public class ComboTests
    {
        private LevelSession _session;
        private int _filled;
        private bool _watching;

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
        public IEnumerator ComboFollowsFillingMovesAndUndo([Values(0, 4)] int level)
        {
            _session.Load(level);
            yield return null;
            var ctx = _session.Context;
            Assert.IsNotNull(ctx.Combo, "PF_Boat thiếu ComboCounter");
            ctx.Boat.Departed += OnDeparted;
            int expected = 0, best = 0;
            while (_session.Status == LevelStatus.Playing && _session.Search.TryBest(out var move))
            {
                (_filled, _watching) = (0, true);   // TryBest cũng mô phỏng nước → chỉ đếm lúc Perform
                _session.Perform(move);
                _watching = false;
                expected = _filled > 0 ? expected + 1 : 0;
                Assert.AreEqual(expected, ctx.Combo.Level, $"Sai combo ở nước {_session.Moves}");
                best = Mathf.Max(best, expected);
                if (best >= 2) break;
            }
            ctx.Boat.Departed -= OnDeparted;
            Assert.GreaterOrEqual(best, 1, "Bot phải làm đầy ít nhất một xô");
            int before = ctx.Combo.Level;
            _session.Undo();
            Assert.AreEqual(before > 0 ? before - 1 : ctx.Combo.Level, ctx.Combo.Level, "Hoàn tác phải trả mức combo của nước trước");
        }

        private void OnDeparted(int slot, Bucket bucket)
        {
            if (_watching && bucket.CountsAsFilled) _filled++;
        }
    }
}
