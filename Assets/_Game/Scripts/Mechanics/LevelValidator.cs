using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Kiểm một LevelData theo luật màn (GAME_DESIGN mục 2–3, Levels/CLAUDE.md): bản đồ, vật cản, giỏ, xô.
    /// Lỗi = màn không dựng/chơi đúng được; cảnh báo = lệch quy ước thiết kế. Dùng trong Level Editor và PlayMode test.</summary>
    public class LevelValidator
    {
        public const int MaxPicture = 24;
        // Cá là mesh tĩnh 284 tam giác, không Animator (I4) → nới 115 → 400; cần xác nhận trên máy thật (Nubia Neo 2).
        public const int FishBudget = 400;
        private const char Water = '.';

        private readonly LevelKit _kit;
        private readonly Dictionary<char, FishColor> _colors = new Dictionary<char, FishColor>();
        private readonly Dictionary<FishColor, int> _fishByColor = new Dictionary<FishColor, int>();
        private readonly Dictionary<Vector2Int, int> _taken = new Dictionary<Vector2Int, int>();
        private LevelData _data;

        public List<string> Errors { get; } = new List<string>();
        public List<string> Warnings { get; } = new List<string>();
        /// <summary>Không có lỗi ngoài phần danh sách xô — đủ điều kiện để công cụ ghi lại danh sách xô.</summary>
        public bool MapValid { get; private set; }

        public LevelValidator(LevelKit kit)
        {
            _kit = kit;
            foreach (var c in kit.Palette)
                if (c != null && !string.IsNullOrEmpty(c.Code)) _colors[c.Code[0]] = c;
        }

        /// <summary>Kiểm lại từ đầu; true nếu không có lỗi.</summary>
        public bool Validate(LevelData data)
        {
            _data = data;
            Errors.Clear();
            Warnings.Clear();
            _fishByColor.Clear();
            _taken.Clear();
            MapValid = false;
            if (data.BoatPrefab == null) Errors.Add("Thiếu prefab tàu.");
            if (data.WaitSlots < 1 || data.WaitSlots > 3) Errors.Add($"Số ô đợi {data.WaitSlots} ngoài 1–3.");
            if (data.WaitCapacity < 1) Errors.Add($"Sức chứa ô đợi {data.WaitCapacity} phải ≥ 1.");
            if (string.IsNullOrEmpty(data.DisplayName)) Warnings.Add("Chưa có tên hiển thị.");
            if (data.Thumbnail == null) Warnings.Add("Chưa có ảnh PIC_* (Xuất PIC_*).");
            if (!CheckMap()) return false;
            for (int i = 0; i < data.Obstacles.Count; i++) CheckObstacle(i, data.Obstacles[i]);
            CheckBaskets();
            CheckTargets();
            MapValid = Errors.Count == 0;
            CheckBuckets();
            return Errors.Count == 0;
        }

        /// <summary>Các ô (toạ độ màn) một vật cản chiếm: thùng/đá = hình chữ nhật Size từ Cell, băng = Cell + Cells.</summary>
        public static List<Vector2Int> Footprint(ObstacleSpec spec)
        {
            var cells = new List<Vector2Int>();
            if (spec.Kind == ObstacleKind.Ice)
            {
                if (spec.Cells != null)
                    foreach (var c in spec.Cells) cells.Add(spec.Cell + c);
                return cells;
            }
            for (int z = 0; z < spec.Size.y; z++)
                for (int x = 0; x < spec.Size.x; x++) cells.Add(spec.Cell + new Vector2Int(x, z));
            return cells;
        }

        /// <summary>Mã ô (x, z) của Rows; ngoài bản đồ = nước.</summary>
        public static char CodeAt(string[] rows, Vector2Int cell)
        {
            int r = rows.Length - 1 - cell.y;
            if (r < 0 || r >= rows.Length || cell.x < 0 || cell.x >= rows[r].Length) return Water;
            return rows[r][cell.x];
        }

        private bool CheckMap()
        {
            var rows = _data.Rows;
            if (rows.Length < 3) return Fail("Bản đồ trống (cần tranh + 1 ô nước viền).");
            for (int r = 1; r < rows.Length; r++)
                if (rows[r].Length != rows[0].Length) return Fail($"Hàng {r + 1} dài {rows[r].Length}, khác hàng đầu ({rows[0].Length}).");
            if (rows[0].Length - 2 > MaxPicture || rows.Length - 2 > MaxPicture)
                Errors.Add($"Tranh {rows[0].Length - 2}×{rows.Length - 2} lớn hơn {MaxPicture}×{MaxPicture}.");
            for (int r = 0; r < rows.Length; r++) CheckRow(rows[r], r, r == 0 || r == rows.Length - 1);
            int fish = 0;
            foreach (var n in _fishByColor.Values) fish += n;
            if (fish == 0) Errors.Add("Bản đồ không có cá.");
            if (fish > FishBudget) Warnings.Add($"{fish} cá — trên {FishBudget} vượt ngân sách tam giác của cá.");
            return true;
        }

        private void CheckRow(string row, int r, bool edge)
        {
            for (int x = 0; x < row.Length; x++)
            {
                char c = row[x];
                if (c == Water) continue;
                if (edge || x == 0 || x == row.Length - 1) Warnings.Add($"Ô viền hàng {r + 1} cột {x + 1} có cá (viền phải là nước).");
                if (_colors.TryGetValue(c, out var color)) Add(_fishByColor, color, 1);
                else Errors.Add($"Mã màu '{c}' (hàng {r + 1}) không có trong LevelKit.");
            }
        }

        private void CheckObstacle(int index, ObstacleSpec spec)
        {
            string name = $"Vật cản {index + 1} ({spec.Kind} ở {spec.Cell})";
            var cells = Footprint(spec);
            if (cells.Count == 0) Errors.Add($"{name}: không có ô nào.");
            if (spec.Kind != ObstacleKind.Stone && spec.Counter < 1) Errors.Add($"{name}: bộ đếm phải ≥ 1.");
            if (spec.Kind == ObstacleKind.Ice) CheckIce(name, cells);
            else CheckBlock(name, spec, cells);
            foreach (var c in cells) CheckOverlap(name, index, c);
        }

        private void CheckBlock(string name, ObstacleSpec spec, List<Vector2Int> cells)
        {
            if (!HasSize(spec)) Errors.Add($"{name}: LevelKit không có prefab cỡ {spec.Size.x}×{spec.Size.y}.");
            if (spec.Kind == ObstacleKind.Stone && _data.TurnsPerRotation == 0) Warnings.Add($"{name}: đá chỉ dùng ở màn xoay.");
            foreach (var c in cells)
                if (CodeAt(_data.Rows, c) != Water) Errors.Add($"{name}: đè lên cá ở {c}.");
        }

        private void CheckIce(string name, List<Vector2Int> cells)
        {
            var codes = new HashSet<char>();
            foreach (var c in cells) codes.Add(CodeAt(_data.Rows, c));
            if (codes.Contains(Water)) Errors.Add($"{name}: có ô băng không phủ cá.");
            if (codes.Count > 1) Errors.Add($"{name}: băng phải phủ cá cùng một màu.");
            if (cells.Count < 3 || cells.Count > 6) Warnings.Add($"{name}: băng phủ {cells.Count} cá (quy ước 3–6).");
        }

        private void CheckOverlap(string name, int index, Vector2Int cell)
        {
            if (_taken.TryGetValue(cell, out var other)) Errors.Add($"{name}: trùng ô {cell} với vật cản {other + 1}.");
            else _taken[cell] = index;
        }

        private bool HasSize(ObstacleSpec spec)
        {
            IReadOnlyList<Obstacle> list = spec.Kind == ObstacleKind.Crate ? (IReadOnlyList<Obstacle>)_kit.Crates : _kit.Stones;
            foreach (var p in list)
                if (p != null && LevelBuilder.SizeOf(p.Cells) == spec.Size) return true;
            return false;
        }

        private void CheckBaskets()
        {
            for (int i = 0; i < _data.Baskets.Count; i++)
            {
                var b = _data.Baskets[i];
                if (b.Color == null) Errors.Add($"Giỏ {i + 1}: thiếu màu.");
                else Add(_fishByColor, b.Color, b.Count);
                if (b.Count < 1) Errors.Add($"Giỏ {i + 1}: số cá phải ≥ 1.");
            }
        }

        // Ô mục tiêu: nằm trên ô nước, không trùng vật cản/ô khác, đủ cá cùng màu trong giỏ để thả (GAME_DESIGN luật 13).
        private void CheckTargets()
        {
            var need = new Dictionary<FishColor, int>();
            var seen = new HashSet<Vector2Int>();
            for (int i = 0; i < _data.Targets.Count; i++)
            {
                var t = _data.Targets[i];
                string name = $"Ô mục tiêu {i + 1} {t.Cell}";
                if (t.Color == null) Errors.Add($"{name}: thiếu màu.");
                else Add(need, t.Color, 1);
                bool inMap = t.Cell.x >= 0 && t.Cell.y >= 0 && t.Cell.y < _data.Rows.Length && t.Cell.x < _data.Rows[0].Length;
                if (!inMap || CodeAt(_data.Rows, t.Cell) != Water) Errors.Add($"{name}: phải là ô nước trong bản đồ.");
                if (_taken.ContainsKey(t.Cell)) Errors.Add($"{name}: trùng vật cản.");
                if (!seen.Add(t.Cell)) Errors.Add($"{name}: trùng ô mục tiêu khác.");
            }
            if (_data.Targets.Count > 0 && SlotCount(_data.BoatPrefab) != 3)
                Errors.Add("Màn có ô mục tiêu phải dùng tàu 3 chỗ (chỗ đầu dành cho xô mục tiêu).");
            foreach (var pair in need)
                if (!_fishByColor.TryGetValue(pair.Key, out int have) || have < pair.Value)
                    Errors.Add($"Ô mục tiêu màu {pair.Key.Code}: cần ≥ {pair.Value} cá màu này (đang có {have}).");
        }

        private static int SlotCount(Boat boat)
        {
            int n = 0;
            if (boat == null) return n;
            foreach (var t in boat.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Slot_")) n++;
            return n;
        }

        // Tổng sức chứa xô từng màu phải bằng số cá màu đó (lưới + giỏ) — cùng luật với BucketListSearch.CheckCapacity.
        private void CheckBuckets()
        {
            if (_data.Buckets.Count == 0)
            {
                Warnings.Add("Chưa có danh sách xô (ghi bằng công cụ danh sách xô).");
                return;
            }
            var need = new Dictionary<FishColor, int>(_fishByColor);
            foreach (var b in _data.Buckets)
            {
                if (b.Color == null) Errors.Add("Danh sách xô có xô thiếu màu.");
                else Add(need, b.Color, -b.Capacity);
            }
            foreach (var pair in need)
                if (pair.Value != 0)
                    Errors.Add($"Xô màu {pair.Key.Code}: {(pair.Value > 0 ? "thiếu" : "thừa")} {Mathf.Abs(pair.Value)} chỗ so với số cá — ghi lại danh sách xô.");
        }

        private bool Fail(string error)
        {
            Errors.Add(error);
            return false;
        }

        private static void Add(Dictionary<FishColor, int> map, FishColor color, int n)
        {
            map.TryGetValue(color, out var v);
            map[color] = v + n;
        }
    }
}
