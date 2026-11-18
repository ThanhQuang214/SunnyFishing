using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Mọi màn trong LevelCatalog: bot tham lam (MoveSearch, nhìn trước 2 nước như bestMove bản web) phải thắng;
    /// ghi tỉ lệ thắng bot ngẫu nhiên (16 ván, đảo seed sinh xô).</summary>
    public class LevelPlaythroughTests
    {
        private const string SceneName = "Main";
        private const int LevelCount = 12;
        private const int MaxMoves = 600;
        private const int RandomRuns = 16;
        private const int SeedStride = 1000;

        private LevelSession _session;

        private static IEnumerable<int> Levels()
        {
            for (int i = 0; i < LevelCount; i++) yield return i;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene(SceneName);
            yield return null;
            _session = Object.FindObjectOfType<LevelSession>();
            Assert.IsNotNull(_session, "Scene Main thiếu LevelSession");
            Assert.AreEqual(LevelCount, _session.LevelCount, "LevelCatalog phải có 12 màn");
            _session.Config.InstantMode = true;
        }

        [TearDown]
        public void TearDown()
        {
            if (_session != null) _session.Config.InstantMode = false;
        }

        [UnityTest]
        public IEnumerator GreedyBotWins([ValueSource(nameof(Levels))] int level)
        {
            _session.SeedOffset = 0;
            _session.Load(level);
            yield return null;
            int moves = PlayGreedy();
            Debug.Log($"[Playthrough] Màn {level + 1} bot tham lam: {_session.Status} sau {moves} nước");
            Assert.AreEqual(LevelStatus.Won, _session.Status, $"Màn {level + 1}: bot tham lam {_session.Status} sau {moves} nước");
        }

        [UnityTest]
        public IEnumerator RandomBotWinRate([ValueSource(nameof(Levels))] int level)
        {
            int wins = 0;
            for (int run = 0; run < RandomRuns; run++)
            {
                _session.SeedOffset = run * SeedStride;
                _session.Load(level);
                yield return null;
                if (PlayRandom(new System.Random(run))) wins++;
            }
            _session.SeedOffset = 0;
            int rate = Mathf.RoundToInt(100f * wins / RandomRuns);
            Debug.Log($"[Playthrough] Màn {level + 1} bot ngẫu nhiên: {wins}/{RandomRuns} = {rate}%");
            Assert.Pass($"Màn {level + 1}: bot ngẫu nhiên thắng {rate}%");
        }

        private int PlayGreedy()
        {
            int moves = 0;
            while (_session.Status == LevelStatus.Playing && moves < MaxMoves && _session.Search.TryBest(out var move))
            {
                _session.Perform(move);
                moves++;
            }
            return moves;
        }

        private bool PlayRandom(System.Random rng)
        {
            var progress = new List<Move>();
            for (int i = 0; i < MaxMoves && _session.Status == LevelStatus.Playing; i++)
            {
                CollectProgress(progress);
                if (progress.Count == 0) break;
                _session.Perform(progress[rng.Next(progress.Count)]);
            }
            return _session.Status == LevelStatus.Won;
        }

        private void CollectProgress(List<Move> into)
        {
            into.Clear();
            foreach (var m in _session.Hints.CollectMoves())
                if (m.Action.MakesProgress(m)) into.Add(m);
        }
    }
}
