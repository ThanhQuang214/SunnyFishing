using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunnyFishing.Tests
{
    /// <summary>I5: tranh tới 24×24 (lưới 26×26) qua LevelValidator; chạm khe giữa ô chọn cá gần nhất (Board.NearestFish).</summary>
    public class TapSnapTests
    {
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

        // Chỉ kiểm giới hạn cỡ: các lỗi khác (không cá, thiếu xô…) của bản đồ rỗng không liên quan.
        private bool SizeRejected(int picture)
        {
            var data = Object.Instantiate(_session.LevelAt(0));
            var rows = new string[picture + 2];
            for (int i = 0; i < rows.Length; i++) rows[i] = new string('.', picture + 2);
            typeof(LevelData).GetField("_rows", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(data, rows);
            var validator = new LevelValidator(_session.Kit);
            validator.Validate(data);
            Object.Destroy(data);
            return validator.Errors.Exists(e => e.Contains("lớn hơn"));
        }

        [Test]
        public void PictureUpTo24IsAllowed()
        {
            Assert.IsFalse(SizeRejected(24), "Tranh 24×24 phải được phép");
            Assert.IsTrue(SizeRejected(25), "Tranh 25×25 phải bị từ chối");
        }

        [Test]
        public void TapInGapPicksNearestFish()
        {
            var board = _session.Context.Board;
            foreach (var m in _session.Hints.CollectMoves())
            {
                var fish = m.Target.GetComponent<Fish>();
                if (fish == null) continue;
                // Điểm cách tâm cá 0.8 ô (cách mép ô 0.3): không trúng collider nào.
                var point = board.WorldOf(fish.Origin) + board.transform.right * 0.8f;
                var ray = new Ray(point + Vector3.up * 10f, Vector3.down);
                var found = board.NearestFish(ray, 0.5f);
                Assert.IsNotNull(found, "Phải chọn được cá gần");
                Assert.LessOrEqual(Mathf.Abs(found.Origin.x - fish.Origin.x) + Mathf.Abs(found.Origin.y - fish.Origin.y), 2);
                var far = new Ray(point + Vector3.up * 10f + board.transform.right * 50f, Vector3.down);
                Assert.IsNull(board.NearestFish(far, 0.5f), "Ngoài lưới không chọn gì");
                return;
            }
            Assert.Fail("Không có cá để thử");
        }
    }
}
