using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Sinh prefab màn chung, dựng nội dung từ LevelData, sinh tàu, khởi tạo theo đúng thứ tự,
    /// căn lưới giữa LevelRoot, đặt tàu phía trên lưới.</summary>
    public class LevelLoader
    {
        private readonly Transform _levelRoot;
        private readonly Transform _boatRoot;
        private readonly float _boatGap;
        private readonly GameObject _template;
        private readonly LevelBuilder _builder;

        public LevelLoader(Transform levelRoot, Transform boatRoot, float boatGap, GameObject template, LevelKit kit)
        {
            _levelRoot = levelRoot;
            _boatRoot = boatRoot;
            _boatGap = boatGap;
            _template = template;
            _builder = new LevelBuilder(kit);
        }

        /// <summary>Huỷ màn cũ (đổi màn, không phải trong lúc chơi) và sinh màn mới.</summary>
        public LevelContext Spawn(LevelData data, List<PlayerAction> actions, int seedOffset)
        {
            ClearChildren(_levelRoot);
            ClearChildren(_boatRoot);
            if (data == null || data.BoatPrefab == null)
            {
                Debug.LogError("LevelData trống hoặc thiếu prefab tàu.", data);
                return null;
            }
            var level = Object.Instantiate(_template, _levelRoot);
            level.name = data.name;
            _builder.Build(data, level);
            var ctx = BuildContext(level, data.BoatPrefab);
            ctx.SeedOffset = seedOffset;
            ctx.Queue.Init(data.WaitSlots, data.WaitCapacity);
            InitLevel(ctx, actions);
            return ctx;
        }

        private LevelContext BuildContext(GameObject level, Boat boatPrefab)
        {
            var ctx = new LevelContext
            {
                Level = level,
                Board = level.GetComponent<Board>(),
                Current = level.GetComponent<Current>(),
                Spawner = level.GetComponent<BucketSpawner>(),
                WinCondition = level.GetComponent<WinCondition>(),
                Boat = Object.Instantiate(boatPrefab, _boatRoot),
            };
            ctx.Supply = new SupplyCounter(ctx.Board, ctx.Current);
            ctx.Combo = ctx.Boat.GetComponent<ComboCounter>();
            ctx.Queue = ctx.Boat.GetComponent<FishQueue>();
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
