using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Sinh prefab màn + tàu, khởi tạo theo đúng thứ tự, căn lưới giữa LevelRoot, đặt tàu phía trên lưới.</summary>
    public class LevelLoader
    {
        private readonly Transform _levelRoot;
        private readonly Transform _boatRoot;
        private readonly float _boatGap;

        public LevelLoader(Transform levelRoot, Transform boatRoot, float boatGap)
        {
            _levelRoot = levelRoot;
            _boatRoot = boatRoot;
            _boatGap = boatGap;
        }

        /// <summary>Huỷ màn cũ (đổi màn, không phải trong lúc chơi) và sinh màn mới.</summary>
        public LevelContext Spawn(GameObject levelPrefab, List<PlayerAction> actions, int seedOffset)
        {
            ClearChildren(_levelRoot);
            ClearChildren(_boatRoot);
            var level = Object.Instantiate(levelPrefab, _levelRoot);
            var ctx = BuildContext(level);
            if (ctx == null) return null;
            ctx.SeedOffset = seedOffset;
            InitLevel(ctx, actions);
            return ctx;
        }

        private LevelContext BuildContext(GameObject level)
        {
            var info = level.GetComponent<LevelInfo>();
            if (info == null || info.BoatPrefab == null)
            {
                Debug.LogError("Màn thiếu LevelInfo hoặc prefab tàu.", level);
                return null;
            }
            var ctx = new LevelContext
            {
                Level = level,
                Board = level.GetComponent<Board>(),
                Current = level.GetComponent<Current>(),
                Spawner = level.GetComponent<BucketSpawner>(),
                WinCondition = level.GetComponent<WinCondition>(),
                Boat = Object.Instantiate(info.BoatPrefab, _boatRoot),
            };
            ctx.Supply = new SupplyCounter(ctx.Board, ctx.Current);
            return ctx;
        }

        // Giỏ tạo cá trước Board.Init để Board gom cả cá trong giỏ.
        private void InitLevel(LevelContext ctx, List<PlayerAction> actions)
        {
            var baskets = new List<Basket>();
            ctx.Level.GetComponentsInChildren(true, baskets);
            var fishParent = ctx.Level.transform.Find("Fish");
            if (fishParent == null) fishParent = ctx.Level.transform;
            foreach (var b in baskets) b.CreatePool(fishParent);
            ctx.Board.Init();
            Layout(ctx);
            ctx.Current.Init();
            ctx.Level.GetComponentsInChildren(true, actions);
            foreach (var a in actions) a.Init(ctx);
            ctx.Spawner.Init(ctx, baskets);
        }

        // Ô lưới tính theo transform của Board nên dời cả màn không đổi toạ độ ô.
        private void Layout(LevelContext ctx)
        {
            var b = ctx.Board.Bounds;
            var center = new Vector3(b.xMin + (b.width - 1) * 0.5f, 0f, b.yMin + (b.height - 1) * 0.5f);
            ctx.Level.transform.localPosition = -center;
            ctx.Boat.transform.localPosition = new Vector3(0f, 0f, b.height * 0.5f + _boatGap);
        }

        // Destroy chỉ chạy cuối khung hình: ẩn ngay để màn cũ không hiện/chặn raycast cùng màn mới.
        private static void ClearChildren(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }
        }
    }
}
