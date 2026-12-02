using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Tiến độ (ProgressStore): mở khoá theo sao màn trước, giữ sao cao nhất, màn tiếp tục. Ghi vào khoá PlayerPrefs riêng.</summary>
    public class ProgressTests
    {
        private const string TestKey = "SunnyFishing.Save.Test";
        private LevelSession _session;
        private ProgressStore _store;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            _session = Object.FindObjectOfType<LevelSession>();
            TestScene.SkipTutorials();
            _store = _session.GetComponent<ProgressStore>();
            Assert.IsNotNull(_store, "LevelSession thiếu ProgressStore");
            typeof(ProgressStore).GetField("_prefsKey", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_store, TestKey);
            // Test kiểm luật mở khoá theo sao → tắt công tắc "mở hết màn" (bật khi chơi thử).
            typeof(ProgressStore).GetField("_unlockAll", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_store, false);
            _store.ResetProgress();
        }

        [TearDown]
        public void TearDown() => PlayerPrefs.DeleteKey(TestKey);

        [Test]
        public void WinUnlocksNextAndKeepsBestStars()
        {
            Assert.IsTrue(_store.IsUnlocked(0));
            Assert.IsFalse(_store.IsUnlocked(1));
            Assert.AreEqual(0, _store.ResumeLevel(_session.LevelCount));

            _session.Load(0);
            _store.RecordWin(); // chưa hoàn tác → 3 sao
            Assert.AreEqual(3, _store.StarsAt(0));
            Assert.IsTrue(_store.IsUnlocked(1));
            Assert.AreEqual(1, _store.ResumeLevel(_session.LevelCount));
            StringAssert.Contains("\"_stars\":[3]", PlayerPrefs.GetString(TestKey));
        }

        [Test]
        public void SandboxLevelIsNotRecorded()
        {
            _session.Play(_session.LevelAt(0));
            _store.RecordWin();
            Assert.AreEqual(0, _store.StarsAt(0));
        }
    }
}
