using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Bảng thua: EV_LevelLost → ruy-băng hiện một mình (game chưa dừng) → ~2 s sau mới hiện bảng;
    /// Hoàn tác / Tiếp tục / Chơi lại; hoàn tác trên HUD lúc ruy-băng đang hiện thì bảng không hiện nữa.</summary>
    public class EndPanelTests
    {
        private const int Watermelon = 2; // màn 3: bot ngẫu nhiên thua ~19%
        private const float RibbonWait = 1.5f; // sau _delay 1.2 s
        private const float PanelWait = 2.3f;  // sau _panelDelay 2 s nữa

        private LevelSession _session;
        private LoseView _lose;
        private PanelView _panel;
        private PanelView _ribbon;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            _session = Object.FindObjectOfType<LevelSession>();
            TestScene.SkipTutorials();
            _session.Config.InstantMode = true;
            _session.GetComponent<ProgressStore>().enabled = false;
            _lose = Object.FindObjectOfType<LoseView>(true);
            _panel = _lose.GetComponent<PanelView>();
            _ribbon = _lose.transform.Find("Ribbon").GetComponent<PanelView>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_session != null) _session.Config.InstantMode = false;
        }

        [UnityTest]
        public IEnumerator RibbonShowsFirstThenPanelAndContinueCloses()
        {
            Assert.IsTrue(PlayUntilLost(), "Không tìm được ván thua ở màn 3");
            Assert.IsFalse(_ribbon.IsOpen, "Ruy-băng phải chờ cá bay xong");

            yield return new WaitForSecondsRealtime(RibbonWait);
            Assert.IsTrue(_ribbon.IsOpen);
            Assert.IsFalse(_panel.IsOpen, "Bảng chờ để người chơi nhìn lại nước sai");
            Assert.AreEqual(1f, Time.timeScale, "Lúc chỉ có ruy-băng game chưa dừng");

            yield return new WaitForSecondsRealtime(PanelWait); // bảng mở là dừng thời gian game
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);

            int slots = _session.Context.Queue.SlotCount;
            _lose.Continue(); // ProgressStore tắt → ví không giới hạn, Tiếp tục miễn phí
            Assert.IsFalse(_panel.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(slots + 1, _session.Context.Queue.SlotCount, "Tiếp tục thêm một ô đợi");
        }

        [UnityTest]
        public IEnumerator UndoFromLosePanelResumesPlay()
        {
            Assert.IsTrue(PlayUntilLost(), "Không tìm được ván thua ở màn 3");
            yield return new WaitForSecondsRealtime(RibbonWait + PanelWait);
            Assert.IsTrue(_panel.IsOpen);
            int undoLeft = _session.UndoLeft;

            _lose.Undo();
            Assert.AreEqual(LevelStatus.Playing, _session.Status);
            Assert.AreEqual(undoLeft - 1, _session.UndoLeft);
            Assert.IsFalse(_panel.IsOpen);
            Assert.IsFalse(_ribbon.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator UndoWhileRibbonShowsCancelsPanel()
        {
            Assert.IsTrue(PlayUntilLost(), "Không tìm được ván thua ở màn 3");
            yield return new WaitForSecondsRealtime(RibbonWait);
            Assert.IsTrue(_ribbon.IsOpen);

            _session.Undo(); // nút Hoàn tác trên HUD
            Assert.IsFalse(_ribbon.IsOpen);
            yield return new WaitForSecondsRealtime(PanelWait);
            Assert.IsFalse(_panel.IsOpen, "Đã hết thua thì bảng không hiện nữa");
        }

        [UnityTest]
        public IEnumerator RestartFromLosePanelStartsLevelOver()
        {
            Assert.IsTrue(PlayUntilLost(), "Không tìm được ván thua ở màn 3");
            yield return new WaitForSecondsRealtime(RibbonWait + PanelWait);
            Assert.IsTrue(_panel.IsOpen);

            _lose.Restart();
            Assert.IsFalse(_panel.IsOpen);
            Assert.IsFalse(_ribbon.IsOpen);
            Assert.AreEqual(LevelStatus.Playing, _session.Status);
            Assert.AreEqual(0, _session.Moves);
        }

        private bool PlayUntilLost()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                _session.Load(Watermelon);
                _session.Context.Queue.Init(1, 1); // ô đợi nhỏ nhất: bot ngẫu nhiên mới thua được màn dễ này
                if (!LevelBot.PlayRandom(_session, new System.Random(seed)) && _session.Status == LevelStatus.Lost) return true;
            }
            return false;
        }
    }
}
