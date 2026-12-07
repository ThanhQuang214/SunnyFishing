using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>Hướng dẫn tương tác (GAME_DESIGN luật 15): màn 1 dẫn thay popup; bước đầu bắt chạm đàn bị chặn (cá lắc, không đi) rồi
    /// giải thích; bước chạm đàn nhận cả chạm trong vòng sáng (bàn tay che cá), chặn chạm ngoài; chơi lại giữa chừng thì dừng.
    /// Tiến độ ghi vào khoá PlayerPrefs riêng.</summary>
    public class TutorialGuideTests
    {
        private const string TestKey = "SunnyFishing.Save.TutorialTest";

        private LevelSession _session;
        private TutorialGuide _guide;
        private TutorialTrigger _trigger;
        private ProgressStore _store;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            _session = Object.FindObjectOfType<LevelSession>();
            TestScene.SkipTutorials();
            _session.Config.InstantMode = true;
            _guide = Object.FindObjectOfType<TutorialGuide>(true);
            _trigger = Object.FindObjectOfType<TutorialTrigger>(true);
            _store = _session.GetComponent<ProgressStore>();
            typeof(ProgressStore).GetField("_prefsKey", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_store, TestKey);
            _store.ResetProgress();
            Assert.IsNotNull(_guide, "Scene thiếu TutorialGuide (PF_UI/Tutorial)");
        }

        [TearDown]
        public void TearDown()
        {
            if (_guide != null) _guide.Stop();
            if (_session != null) _session.Config.InstantMode = false;
            PlayerPrefs.DeleteKey(TestKey);
        }

        [UnityTest]
        public IEnumerator Level1RunsGuideInsteadOfPopup()
        {
            _trigger.enabled = true;
            _session.Load(0);
            yield return null;
            Assert.IsTrue(_guide.IsRunning, "Màn 1 không chạy hướng dẫn tương tác");
            Assert.IsFalse(Object.FindObjectOfType<GuidePages>(true).GetComponent<PanelView>().IsOpen, "Màn 1 vẫn mở popup thẻ");
            Assert.IsFalse(_store.HasSeenTutorial("tap"), "Ghi đã xem trước khi dẫn xong");
        }

        [UnityTest]
        public IEnumerator BlockedStepShakesThenExplains()
        {
            _session.Load(0);
            yield return null;
            _guide.Run(new[] { "tap" });
            Assert.AreEqual(TutorialPoint.Blocked, _guide.CurrentStep.Point, "Màn 1 không bắt đầu bằng đàn bị chặn");
            var fish = _guide.Target.GetComponent<Fish>();
            int shaken = 0;
            fish.Blocked += () => shaken++;
            var far = FarthestFreeFish(fish);

            _session.OnTap(ColliderOf(far), RayAt(far));
            Assert.AreEqual(0, _session.Moves, "Chạm đàn xa vòng sáng vẫn đi được khi đang dẫn");
            Assert.AreEqual(TutorialPoint.Blocked, _guide.CurrentStep.Point);

            _session.OnTap(ColliderOf(fish), RayAt(fish));
            Assert.AreEqual(0, _session.Moves, "Đàn bị chặn mà đi được");
            Assert.AreEqual(1, shaken, "Cá bị chặn không lắc");
            Assert.AreEqual(TutorialUntil.Seconds, _guide.CurrentStep.Until, "Không sang bước giải thích");
            Assert.IsNotNull(_session.TapGate, "Bước giải thích phải giữ lớp tối");
        }

        [UnityTest]
        public IEnumerator GuidedMoveAcceptsTapInsideHole()
        {
            _session.Load(0);
            yield return null;
            _guide.Run(new[] { "tap" });
            _session.OnTap(ColliderOf(_guide.Target), RayAt(_guide.Target));
            yield return new WaitForSeconds(_guide.CurrentStep.Seconds + 0.2f);
            Assert.AreEqual(TutorialPoint.Move, _guide.CurrentStep.Point, "Hết giờ giải thích không sang bước chạm đàn");
            Assert.AreEqual(TutorialPoint.MoveBucket, _guide.CurrentStep.Also[0].Point, "Không sáng xô cùng màu");
            var target = _guide.Target;
            var far = FarthestFreeFish(target);

            _session.OnTap(ColliderOf(far), RayAt(far));
            Assert.AreEqual(0, _session.Moves, "Chạm đàn khác ngoài vòng sáng vẫn đi được");
            // Trúng vật khác (vd. cá dưới bàn tay) nhưng điểm chạm trong vòng sáng → tính là chạm đàn được chỉ.
            _session.OnTap(ColliderOf(far), RayAt(target));
            Assert.AreEqual(1, _session.Moves, "Chạm trong vòng sáng không đi đàn được chỉ");
            Assert.IsNull(_session.TapGate, "Xong kịch bản mà vẫn khoá chạm");
            Assert.IsTrue(_store.HasSeenTutorial("tap"), "Xong kịch bản tap không ghi đã xem");
        }

        // Màn 3 (thùng), 4 (băng): bắt chạm đàn được chỉ (sáng cùng vật cản) → giữ tối chỉ vật cản tới khi bị trừ → hết.
        [UnityTest]
        public IEnumerator Levels3And4GuideTapThenWaitForHit([Values(2, 3)] int level)
        {
            _trigger.enabled = true;
            _session.Load(level);
            yield return null;
            Assert.IsTrue(_guide.IsRunning, $"Màn {level + 1} không chạy hướng dẫn tương tác");
            Assert.IsFalse(Object.FindObjectOfType<GuidePages>(true).GetComponent<PanelView>().IsOpen, "Vẫn mở popup thẻ");
            Assert.IsNotNull(_session.TapGate, "Bước đầu phải bắt buộc");
            Assert.AreEqual(1, _guide.CurrentStep.Also.Count, "Thiếu lỗ sáng vật cản");

            _session.OnTap(ColliderOf(_guide.Target), RayAt(_guide.Target));
            Assert.AreEqual(1, _session.Moves, "Chạm đàn được chỉ không đi");
            Assert.AreEqual(TutorialPoint.Obstacle, _guide.CurrentStep.Point, "Không sang bước chờ vật cản bị trừ");
            Assert.IsNotNull(_guide.Target.GetComponent<Obstacle>());
            _guide.Notify(_guide.CurrentStep.Event);
            Assert.IsFalse(_guide.IsRunning, "Vật cản bị trừ rồi mà hướng dẫn chưa hết");
            Assert.IsNull(_session.TapGate);
        }

        // Màn 5: tối màn, sáng chip + đá, tự ẩn sau vài giây; chạm bất kỳ đâu thì ẩn sớm.
        [UnityTest]
        public IEnumerator Level5ShowsChipAndStoneThenTapSkips()
        {
            _trigger.enabled = true;
            _session.Load(4);
            yield return null;
            Assert.IsTrue(_guide.IsRunning);
            Assert.AreEqual(TutorialUntil.Seconds, _guide.CurrentStep.Until);
            Assert.IsNotNull(_guide.Target.GetComponent<Obstacle>(), "Không chỉ vào viên đá");
            Assert.AreEqual(TutorialPoint.TurnChip, _guide.CurrentStep.Also[0].Point);

            var far = FarthestFreeFish(_guide.Target);
            _session.OnTap(ColliderOf(far), RayAt(far));
            Assert.AreEqual(0, _session.Moves, "Chạm để bỏ qua mà lại đi nước");
            Assert.IsFalse(_guide.IsRunning, "Chạm không ẩn hướng dẫn tự hết giờ");
        }

        // GĐ 3 màn 7 (sửa 2026-12-07): chọn giỏ → sáng cả xô hồng và một đàn hồng; người chơi đổ vào xô hay thả ra biển đều qua → hết.
        [UnityTest]
        public IEnumerator Level7LetsPlayerPourIntoBucketOrSea([Values(false, true)] bool sea)
        {
            _trigger.enabled = true;
            _session.Load(6);
            yield return null;
            Assert.IsTrue(_guide.IsRunning, "Màn 7 không chạy hướng dẫn");
            var basket = _guide.Target.GetComponent<Basket>();
            Assert.IsNotNull(basket, "Bước 1 không chỉ vào giỏ");
            int fish = basket.FishCount;

            _session.OnTap(ColliderOf(basket), RayAt(basket));
            Assert.AreSame(basket.gameObject, _session.Selected.gameObject, "Chạm giỏ không chọn giỏ");
            Assert.IsNotNull(_guide.Target.GetComponent<Bucket>(), "Bước 2 không chỉ vào xô");
            Assert.AreEqual(1, _guide.ChoiceCount, "Bước 2 không sáng đàn thả ra biển");
            var school = _guide.Choice(0);
            Assert.IsNotNull(school.GetComponent<Fish>(), "Lựa chọn thứ hai không phải đàn cá");

            var pick = sea ? school : _guide.Target;
            _session.OnTap(ColliderOf(pick), RayAt(pick));
            Assert.AreEqual(1, _session.Moves, sea ? "Chạm đàn không thả giỏ ra biển" : "Chạm xô không đổ giỏ");
            Assert.Less(basket.FishCount, fish, "Giỏ không vơi cá");
            Assert.IsFalse(_guide.IsRunning, "Đổ / thả xong mà hướng dẫn chưa hết");
            Assert.IsNull(_session.TapGate);
            Assert.IsTrue(_store.HasSeenTutorial("pre"));
        }

        // GĐ 3 màn 13: gom cá vào xô mục tiêu → chọn xô → thả vào vòng (vòng sáng) → chữ điều kiện thắng → hết.
        [UnityTest]
        public IEnumerator Level13GuidesTargetBucketIntoRing()
        {
            _trigger.enabled = true;
            _session.Load(12);
            yield return null;
            Assert.IsTrue(_guide.IsRunning, "Màn 13 không chạy hướng dẫn");
            var targetBucket = _session.Context.Boat.Get(0);
            Assert.IsNotNull(targetBucket.GetComponent<TargetBucket>(), "Chỗ đầu tàu không phải xô mục tiêu");
            int space = targetBucket.SpaceFor(targetBucket.Color);

            _session.OnTap(ColliderOf(_guide.Target), RayAt(_guide.Target));
            Assert.Less(targetBucket.SpaceFor(targetBucket.Color), space, "Cá không vào xô mục tiêu");
            Assert.AreSame(targetBucket, _guide.Target, "Bước 2 không chỉ vào xô mục tiêu");

            _session.OnTap(ColliderOf(targetBucket), RayAt(targetBucket));
            Assert.AreSame(targetBucket.gameObject, _session.Selected.gameObject, "Chạm xô mục tiêu không chọn");
            var ring = _guide.Target.GetComponent<TargetCell>();
            Assert.IsNotNull(ring, "Bước 3 không chỉ vào vòng mục tiêu");

            _session.OnTap(ColliderOf(ring), RayAt(ring));
            Assert.IsTrue(ring.Lit, "Thả vào vòng mà vòng không sáng");
            Assert.IsNull(_session.TapGate, "Bước chữ không được khoá chạm");
            Assert.IsTrue(_store.HasSeenTutorial("targetbucket") && !_store.HasSeenTutorial("target"));
            _session.Perform(Best());
            Assert.IsFalse(_guide.IsRunning);
            Assert.IsTrue(_store.HasSeenTutorial("target"));
        }

        private Move Best()
        {
            Assert.IsTrue(_session.Hints.TryBest(out var move), "Không có nước đi");
            return move;
        }

        [UnityTest]
        public IEnumerator RestartStopsGuide()
        {
            _session.Load(0);
            yield return null;
            _guide.Run(new[] { "tap" });
            Assert.IsNotNull(_session.TapGate);
            _session.Restart();
            yield return null;
            Assert.IsFalse(_guide.IsRunning, "Chơi lại mà hướng dẫn cũ vẫn chạy");
            Assert.IsNull(_session.TapGate, "Chơi lại mà vẫn khoá chạm");
            Assert.IsFalse(_store.HasSeenTutorial("tap"), "Bỏ dở mà vẫn ghi đã xem");
        }

        // Cá của đàn ra được xa vật nhất (ngoài vòng sáng) để thử chạm sai.
        private Component FarthestFreeFish(Component from)
        {
            Component far = null;
            float best = -1f;
            var view = Object.FindObjectOfType<TutorialHandView>();
            foreach (var m in _session.Hints.CollectMoves())
            {
                // Cá dưới bàn tay (đứng xa) cũng tính là chạm vật được chỉ → không dùng để thử chạm sai.
                bool usable = m.Source == null && !view.Covers(RayAt(m.Target));
                float d = usable ? Vector3.Distance(m.Target.transform.position, from.transform.position) : -1f;
                if (d > best) { best = d; far = m.Target; }
            }
            Assert.Greater(best, 3f, "Màn 1 không có đàn ra được ở xa vòng sáng");
            return far;
        }

        private static Ray RayAt(Component c)
        {
            var cam = Camera.main;
            return cam.ScreenPointToRay(cam.WorldToScreenPoint(c.transform.position));
        }

        private static Component ColliderOf(Component c)
        {
            var col = c.GetComponentInChildren<Collider>();
            return col != null ? (Component)col : c;
        }
    }
}
