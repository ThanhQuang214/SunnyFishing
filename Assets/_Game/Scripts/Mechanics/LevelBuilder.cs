using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Dựng nội dung màn (cá, vật cản, giỏ, hải lưu, xô) vào prefab màn chung từ LevelData.
    /// Ô (x, z) của bản đồ đặt ở toạ độ (x, 0, z) trong màn; hàng trên cùng của Rows = z lớn nhất.</summary>
    public class LevelBuilder
    {
        private const char Water = '.';

        private readonly LevelKit _kit;
        private readonly Dictionary<char, FishColor> _colors = new Dictionary<char, FishColor>();

        public LevelBuilder(LevelKit kit)
        {
            _kit = kit;
            foreach (var c in kit.Palette)
                if (c != null && !string.IsNullOrEmpty(c.Code)) _colors[c.Code[0]] = c;
        }

        public void Build(LevelData data, GameObject level)
        {
            BuildFish(data.Rows, Child(level, "Fish"));
            foreach (var o in data.Obstacles) BuildObstacle(o, Child(level, "Obstacles"));
            foreach (var b in data.Baskets) BuildBasket(b, Child(level, "Baskets"));
            foreach (var t in data.Targets) BuildTarget(t, Child(level, "Zones"));
            level.GetComponent<Current>().Configure(data.Direction, data.TurnsPerRotation);
            level.GetComponent<BucketSpawner>().Configure(data.Generator, data.Buckets);
        }

        private void BuildFish(string[] rows, Transform parent)
        {
            for (int r = 0; r < rows.Length; r++)
            {
                int z = rows.Length - 1 - r;
                for (int x = 0; x < rows[r].Length; x++)
                    SpawnFish(rows[r][x], new Vector3(x, 0f, z), parent);
            }
        }

        private void SpawnFish(char code, Vector3 pos, Transform parent)
        {
            if (code == Water || code == ' ') return;
            if (!_colors.TryGetValue(code, out var color) || color.FishPrefab == null)
            {
                Debug.LogError($"Bản đồ có mã màu '{code}' không có trong LevelKit.", _kit);
                return;
            }
            var fish = Object.Instantiate(color.FishPrefab, parent);
            fish.transform.localPosition = pos;
        }

        private void BuildObstacle(ObstacleSpec spec, Transform parent)
        {
            Obstacle prefab = spec.Kind == ObstacleKind.Ice ? (Obstacle)_kit.Ice : FindBySize(spec);
            if (prefab == null)
            {
                Debug.LogError($"LevelKit thiếu prefab {spec.Kind} cỡ {spec.Size}.", _kit);
                return;
            }
            var o = Object.Instantiate(prefab, parent);
            o.transform.localPosition = new Vector3(spec.Cell.x, 0f, spec.Cell.y);
            o.SetCounter(spec.Counter);
            if (spec.Kind == ObstacleKind.Ice) IceShape.Apply(o, spec.Cells, _kit.IceAltMesh);
        }

        private void BuildTarget(TargetSpec spec, Transform parent)
        {
            if (_kit.TargetCell == null)
            {
                Debug.LogError("LevelKit thiếu PF_TargetCell.", _kit);
                return;
            }
            var t = Object.Instantiate(_kit.TargetCell, parent);
            t.transform.localPosition = new Vector3(spec.Cell.x, 0f, spec.Cell.y);
            t.SetColor(spec.Color);
        }

        private Obstacle FindBySize(ObstacleSpec spec)
        {
            IReadOnlyList<Obstacle> list = spec.Kind == ObstacleKind.Crate ? (IReadOnlyList<Obstacle>)_kit.Crates : _kit.Stones;
            foreach (var p in list)
                if (p != null && SizeOf(p.Cells) == spec.Size) return p;
            return null;
        }

        /// <summary>Cỡ khung bao (rộng x, cao z) của các ô.</summary>
        public static Vector2Int SizeOf(Vector2Int[] cells)
        {
            var max = Vector2Int.zero;
            foreach (var c in cells) max = Vector2Int.Max(max, c);
            return max + Vector2Int.one;
        }

        private void BuildBasket(BasketSpec spec, Transform parent)
        {
            var prefab = spec.SeaOnly ? _kit.SeaBasket : _kit.Basket;
            var basket = Object.Instantiate(prefab, parent);
            basket.Setup(spec.Color, 1);
            basket.SetFishCount(spec.Count);
        }

        private static Transform Child(GameObject level, string name)
        {
            var t = level.transform.Find(name);
            return t != null ? t : level.transform;
        }
    }
}
