using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Mọi màn trong LevelCatalog: tổng sức chứa xô từng màu = số cá; bot thông minh (RolloutSearch) phải thắng, bot tham lam
    /// (MoveSearch) chỉ ghi kết quả; ghi tỉ lệ thắng bot ngẫu nhiên (16 ván). Bot ở LevelBot.</summary>
    public class LevelPlaythroughTests
    {
        private const string SceneName = "Main";
        private const int LevelCount = 20;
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
            TestScene.SkipTutorials();
            Assert.IsNotNull(_session, "Scene Main thiếu LevelSession");
            Assert.AreEqual(LevelCount, _session.LevelCount, $"LevelCatalog phải có {LevelCount} màn");
            _session.Config.InstantMode = true;
            _session.GetComponent<ProgressStore>().enabled = false; // không ghi tiến độ thật khi bot thắng
        }

        [TearDown]
        public void TearDown()
        {
            if (_session != null) _session.Config.InstantMode = false;
        }

        [Test]
        public void LevelDataIsValid([ValueSource(nameof(Levels))] int level)
        {
            var validator = new LevelValidator(_session.Kit);
            bool ok = validator.Validate(_session.LevelAt(level));
            foreach (var w in validator.Warnings) Debug.Log($"[LevelValidator] Màn {level + 1}: {w}");
            Assert.IsTrue(ok, $"Màn {level + 1}: {string.Join(" | ", validator.Errors)}");
        }

        [UnityTest]
        public IEnumerator BucketCapacityMatchesFish([ValueSource(nameof(Levels))] int level)
        {
            _session.Load(level);
            yield return null;
            var buckets = _session.LevelAt(level).Buckets;
            Assert.IsNotEmpty(buckets, $"Màn {level + 1}: chưa có danh sách xô");
            string error = BucketListSearch.CheckCapacity(_session.Context, buckets);
            Assert.IsNull(error, $"Màn {level + 1}: sức chứa xô khác số cá — {error}");
        }

        [UnityTest]
        public IEnumerator SmartBotWins([ValueSource(nameof(Levels))] int level)
        {
            _session.SeedOffset = 0;
            _session.Load(level);
            yield return null;
            int moves = LevelBot.PlaySmart(_session);
            Debug.Log($"[Playthrough] Màn {level + 1} bot thông minh: {_session.Status} sau {moves} nước");
            Assert.AreEqual(LevelStatus.Won, _session.Status, $"Màn {level + 1}: bot thông minh {_session.Status} sau {moves} nước");
        }

        // Chỉ ghi: màn khó thì tham lam được phép thua (xem GAME_DESIGN, bộ sinh xô).
        [UnityTest]
        public IEnumerator GreedyBotResult([ValueSource(nameof(Levels))] int level)
        {
            _session.SeedOffset = 0;
            _session.Load(level);
            yield return null;
            int moves = LevelBot.PlayGreedy(_session);
            Debug.Log($"[Playthrough] Màn {level + 1} bot tham lam: {_session.Status} sau {moves} nước");
            Assert.Pass($"Màn {level + 1}: bot tham lam {_session.Status}");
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
                if (LevelBot.PlayRandom(_session, new System.Random(run))) wins++;
            }
            _session.SeedOffset = 0;
            int rate = Mathf.RoundToInt(100f * wins / RandomRuns);
            Debug.Log($"[Playthrough] Màn {level + 1} bot ngẫu nhiên: {wins}/{RandomRuns} = {rate}%");
            Assert.Pass($"Màn {level + 1}: bot ngẫu nhiên thắng {rate}%");
        }
    }
}
