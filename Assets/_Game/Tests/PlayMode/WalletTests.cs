using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SunnyFishing.Tests
{
    /// <summary>Xu, mạng, kho booster (GAME_DESIGN luật 12). Ghi vào khoá PlayerPrefs riêng.</summary>
    public class WalletTests
    {
        private const string TestKey = "SunnyFishing.Save.WalletTest";
        private LevelSession _session;
        private ProgressStore _store;
        private Wallet _wallet;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            _session = Object.FindObjectOfType<LevelSession>();
            TestScene.SkipTutorials();
            _store = _session.GetComponent<ProgressStore>();
            _wallet = _session.GetComponent<Wallet>();
            Assert.IsNotNull(_wallet, "PF_Systems thiếu Wallet");
            typeof(ProgressStore).GetField("_prefsKey", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_store, TestKey);
            _store.ResetProgress();
            _session.Load(0);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f; // bảng mua mạng mở trong test dừng thời gian
            PlayerPrefs.DeleteKey(TestKey);
        }

        [Test]
        public void WinGivesCoinsAndRestartTakesOneLifePerAttempt()
        {
            Assert.AreEqual(0, _wallet.Coins);
            Assert.AreEqual(5, _wallet.Lives);
            _wallet.OnWon();
            Assert.AreEqual(50, _wallet.Coins);

            _wallet.OnLevelStarted();
            Assert.IsTrue(_wallet.RestartCostsLife);
            _wallet.PayRestart();
            Assert.IsFalse(_wallet.RestartCostsLife, "bấm Chơi lại lần nữa (sau khi mua mạng) không trừ thêm");
            _wallet.PayRestart();
            Assert.AreEqual(4, _wallet.Lives);
            Assert.Greater(_wallet.NextLifeIn.TotalMinutes, 29.0);

            _wallet.AddCoins(200000);
            Assert.AreEqual(99999, _wallet.Coins, "trần xu");
        }

        [Test]
        public void LivesRegenerateEveryThirtyMinutes()
        {
            LoseLives(3);
            Assert.AreEqual(2, _wallet.Lives);
            _store.Data.LifeClock -= TimeSpan.FromMinutes(75).Ticks; // 2 mạng hồi, mạng thứ 3 còn 15 phút
            Assert.AreEqual(4, _wallet.Lives);
            Assert.AreEqual(15.0, _wallet.NextLifeIn.TotalMinutes, 0.1);
            _store.Data.LifeClock -= TimeSpan.FromHours(10).Ticks;
            Assert.AreEqual(5, _wallet.Lives, "không vượt tối đa");
        }

        [Test]
        public void NoLivesBlocksEnteringUntilALifeIsBought()
        {
            int asked = 0;
            _session.NeedLives += () => asked++;
            LoseLives(5);
            _session.Load(1);
            Assert.AreEqual(0, _session.LevelIndex, "hết mạng không vào màn khác");
            Assert.AreEqual(1, asked);
            Assert.IsFalse(_wallet.BuyLife(), "chưa đủ 300 xu");

            _wallet.AddCoins(300);
            Assert.IsTrue(_wallet.BuyLife());
            Assert.AreEqual(1, _wallet.Lives);
            Assert.AreEqual(0, _wallet.Coins);
            _session.Load(1);
            Assert.AreEqual(1, _session.LevelIndex);
        }

        [Test]
        public void ReviveCostsCoinsAndFillsBoatBucketsWithoutLosingLife()
        {
            Assert.IsTrue(_wallet.CanRevive);
            Assert.IsFalse(_wallet.Revive(), "chưa đủ 500 xu");
            int fish = _session.Context.Board.CountFishOnBoard();
            int space = 0;
            for (int s = 0; s < _session.Context.Boat.SlotCount; s++)
            {
                var b = _session.Context.Boat.Get(s);
                if (b != null) space += b.SpaceFor(b.Color);
            }
            _wallet.AddCoins(500);
            Assert.IsTrue(_wallet.Revive());
            Assert.AreEqual(0, _wallet.Coins);
            Assert.AreEqual(5, _wallet.Lives);
            Assert.AreEqual(fish - space, _session.Context.Board.CountFishOnBoard(), "lấy đúng số cá lấp đầy các xô trên tàu");
        }

        [Test]
        public void LifePriceIs300()
        {
            Assert.AreEqual(300, _wallet.LifePrice);
            Assert.AreEqual(500, _wallet.RevivePrice);
        }

        [Test]
        public void BoosterStockRunsOutThenIsBoughtWithCoins()
        {
            Assert.AreEqual(new[] { 100, 150, 250 }, new[] { _wallet.PriceOf(0), _wallet.PriceOf(1), _wallet.PriceOf(2) });
            int shopFor = -1;
            _wallet.BoosterShopRequested += i => shopFor = i;

            _wallet.TapBooster(1); // Bánh lái: hiện mũi tên chọn chiều, chưa dùng
            Assert.AreEqual(1, _wallet.Stock(1), "chưa chọn chiều thì chưa trừ lượt");
            Assert.IsTrue(_session.TryUseBooster(1, Object.FindObjectOfType<HelmTurn>(true), Vector2Int.zero));
            Assert.AreEqual(0, _wallet.Stock(1));
            _session.Undo();
            Assert.AreEqual(0, _wallet.Stock(1), "hoàn tác không trả lượt");

            _wallet.TapBooster(1);
            Assert.AreEqual(1, shopFor, "hết lượt → mở bảng mua");
            Assert.IsFalse(_wallet.BuyBooster(1));
            _wallet.AddCoins(150);
            Assert.IsTrue(_wallet.BuyBooster(1));
            Assert.AreEqual(1, _wallet.Stock(1));
            Assert.AreEqual(0, _wallet.Coins);
        }

        private void LoseLives(int n)
        {
            for (int i = 0; i < n; i++)
            {
                _wallet.OnLevelStarted();
                _wallet.PayRestart();
            }
        }
    }
}
