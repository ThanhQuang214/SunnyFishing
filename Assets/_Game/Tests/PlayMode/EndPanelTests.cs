using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Bảng thua: EV_LevelLost → hiện sau một nhịp; Hoàn tác đóng bảng và chơi tiếp.</summary>
    public class EndPanelTests
    {
        private const int Watermelon = 2; // màn 3: bot ngẫu nhiên thua ~19%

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
        public IEnumerator LosePanelShowsAfterDelayAndUndoCloses()
        {
            var lose = Object.FindObjectOfType<LoseView>(true);
            var panel = lose.GetComponent<PanelView>();
            Assert.IsTrue(PlayUntilLost(), "Không tìm được ván thua ở màn 3");
            Assert.IsFalse(panel.IsOpen, "Bảng thua phải chờ cá bay xong");

            yield return new WaitForSecondsRealtime(1.5f); // bảng mở là dừng thời gian game
            Assert.IsTrue(panel.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);

            lose.Undo();
            Assert.IsFalse(panel.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(LevelStatus.Playing, _session.Status);
        }

        private bool PlayUntilLost()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                _session.Load(Watermelon);
                if (!LevelBot.PlayRandom(_session, new System.Random(seed)) && _session.Status == LevelStatus.Lost) return true;
            }
            return false;
        }
    }
}
