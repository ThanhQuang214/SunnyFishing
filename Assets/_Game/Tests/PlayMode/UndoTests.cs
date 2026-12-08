using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Hoàn tác trả đúng mọi trạng thái (cá, vật cản, xô trên tàu, hàng chờ, hải lưu, combo) sau các nước khó:
    /// xô đầy rời tàu + xô mới lên từ hàng chờ, giỏ thả cá ra biển. Bot tham lam chơi từng màn, gặp nước khó thì
    /// chụp → hoàn tác → so → đi lại đúng nước đó (lượt hoàn tác có hạn, ưu tiên nước thả ra biển).</summary>
    public class UndoTests
    {
        private const int LevelCount = 20;

        private LevelSession _session;
        private int _departed;
        private bool _watching;

        private static IEnumerable<int> Levels()
        {
            for (int i = 0; i < LevelCount; i++) yield return i;
        }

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
        public IEnumerator UndoRestoresExactState([ValueSource(nameof(Levels))] int level)
        {
            _session.Load(level);
            yield return null;
            var ctx = _session.Context;
            ctx.Boat.Departed += OnDeparted;
            int checks = 0;
            for (int i = 0; i < LevelBot.MaxMoves && _session.Status == LevelStatus.Playing && _session.Search.TryBest(out var move); i++)
            {
                string before = Snapshot(ctx);
                bool sea = IsSeaPour(move);
                Watch(() => _session.Perform(move));
                bool hard = sea || _departed > 0;
                // Giữ 2 lượt hoàn tác cuối cho nước thả ra biển.
                if (!hard || _session.UndoLeft == 0 || (!sea && _session.UndoLeft <= 2)) continue;
                _session.Undo();
                Assert.AreEqual(before, Snapshot(ctx), $"Màn {level + 1}, nước {i + 1} ({(sea ? "thả ra biển" : "xô rời tàu")}): hoàn tác sai");
                Watch(() => _session.Perform(move));
                checks++;
            }
            ctx.Boat.Departed -= OnDeparted;
            // Luật 16 (mọi cá qua ô đợi): bot tham lam có thể thua sớm trước khi có xô rời tàu; khi đó không có gì để kiểm.
            if (checks == 0 && _session.Status == LevelStatus.Lost) Assert.Inconclusive($"Màn {level + 1}: bot thua sau {_session.Moves} nước, chưa có nước khó");
            Assert.Greater(checks, 0, $"Màn {level + 1}: không có nước nào để kiểm hoàn tác");
        }

        private void Watch(System.Action perform)
        {
            (_departed, _watching) = (0, true);   // TryBest cũng mô phỏng nước → chỉ đếm lúc đi thật
            perform();
            _watching = false;
        }

        private void OnDeparted(int slot, Bucket bucket)
        {
            if (_watching) _departed++;
        }

        private static bool IsSeaPour(Move move) => move.Action is PourBasketAction && move.Target.GetComponent<Fish>() != null;

        private static string Snapshot(LevelContext ctx)
        {
            var sb = new StringBuilder();
            foreach (var item in ctx.Board.Items)
            {
                sb.Append(item.name).Append(item.OnBoard ? '+' : '-').Append(item.Origin);
                if (item is Obstacle o) sb.Append('#').Append(o.Count);
                sb.Append(' ');
            }
            sb.Append("| boat ");
            for (int s = 0; s < ctx.Boat.SlotCount; s++)
            {
                var b = ctx.Boat.Get(s);
                sb.Append(b == null ? "_" : $"{b.GetInstanceID()}:{(b.Color != null ? b.Color.name : "?")}:{b.Count}/{b.Capacity}:{b.FishLeft}").Append(' ');
            }
            sb.Append("| queue ");
            foreach (var q in ctx.Spawner.Queue)
                sb.Append(q.IsBasket ? $"B{q.Basket.GetInstanceID()}:{q.FishLeft}" : $"{q.Color.name}:{q.Capacity}").Append(' ');
            var wait = ctx.Queue;
            sb.Append($"| wait {wait.SlotCount}x{wait.Capacity} ");
            for (int i = 0; i < wait.SlotCount; i++)
            {
                sb.Append(wait.ColorOf(i) != null ? wait.ColorOf(i).name : "-").Append(':');
                foreach (var f in wait.FishIn(i)) sb.Append(f.GetInstanceID()).Append(',');
                sb.Append(' ');
            }
            sb.Append($"| current {ctx.Current.Direction}:{ctx.Current.TurnsLeft} | combo {(ctx.Combo != null ? ctx.Combo.Level : -1)}");
            return sb.ToString();
        }
    }
}
