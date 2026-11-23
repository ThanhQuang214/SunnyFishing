using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Đặt/sửa vật cản trên lưới Level Editor. Thùng/đá: bấm ô trống = đặt cỡ đang chọn (ô bấm = góc dưới trái).
    /// Băng: bấm cá = tạo băng mới, khi đang chọn một băng thì bấm cá = thêm/bớt ô. Bấm vật cản = chọn; chuột phải = xoá.</summary>
    public class ObstacleTool
    {
        private static readonly string[] KindNames = { "Thùng", "Đá", "Băng" };

        private readonly List<Vector2Int> _crateSizes = new List<Vector2Int>();
        private readonly List<Vector2Int> _stoneSizes = new List<Vector2Int>();
        private int _crateSize, _stoneSize;
        private int _counter = 2;

        public ObstacleKind Kind { get; private set; }
        public int Selected { get; private set; } = -1;

        public ObstacleTool(LevelKit kit)
        {
            foreach (var p in kit.Crates) AddSize(_crateSizes, p);
            foreach (var p in kit.Stones) AddSize(_stoneSizes, p);
        }

        public void Deselect() => Selected = -1;

        /// <summary>Xử lý một lần bấm chuột trên lưới; true nếu danh sách vật cản đổi.</summary>
        public bool HandleClick(List<ObstacleSpec> list, GridClick click)
        {
            if (click.Drag) return false;
            int hit = IndexAt(list, click.Cell);
            if (click.Button == 1) return Remove(list, hit);
            if (Kind == ObstacleKind.Ice && IsIce(list, Selected) && (hit == Selected || hit < 0))
                return ToggleIceCell(list, click.Cell);
            if (hit >= 0)
            {
                Selected = hit;
                Kind = list[hit].Kind;
                return false;
            }
            list.Add(NewSpec(click.Cell));
            Selected = list.Count - 1;
            return true;
        }

        /// <summary>Thanh chọn loại + cỡ + bộ đếm mặc định; bảng sửa vật cản đang chọn. true nếu danh sách đổi.</summary>
        public bool DrawPanel(List<ObstacleSpec> list)
        {
            EditorGUILayout.BeginHorizontal();
            var kind = (ObstacleKind)GUILayout.Toolbar((int)Kind, KindNames, GUILayout.Width(180));
            if (kind != Kind) (Kind, Selected) = (kind, -1);
            if (Kind == ObstacleKind.Crate) _crateSize = SizePopup(_crateSizes, _crateSize);
            if (Kind == ObstacleKind.Stone) _stoneSize = SizePopup(_stoneSizes, _stoneSize);
            if (Kind != ObstacleKind.Stone) _counter = Mathf.Max(1, EditorGUILayout.IntField("Đếm", _counter, GUILayout.Width(120)));
            if (Kind == ObstacleKind.Ice && GUILayout.Button("Băng mới", GUILayout.Width(80))) Selected = -1;
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            return Selected >= 0 && Selected < list.Count && DrawSelected(list);
        }

        /// <summary>Đổi cỡ tranh giữ góc trên trái → hàng dưới dời theo; dời z mọi vật cản `dz` ô.</summary>
        public static void ShiftZ(List<ObstacleSpec> list, int dz)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                s.Cell += new Vector2Int(0, dz);
                list[i] = s;
            }
        }

        private bool DrawSelected(List<ObstacleSpec> list)
        {
            var s = list[Selected];
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Đang chọn: {KindNames[(int)s.Kind]} {Selected + 1} ở ({s.Cell.x}, {s.Cell.y}), {LevelValidator.Footprint(s).Count} ô", GUILayout.Width(260));
            var old = s;
            if (s.Kind == ObstacleKind.Crate) s.Size = PickSize(_crateSizes, s.Size);
            if (s.Kind == ObstacleKind.Stone) s.Size = PickSize(_stoneSizes, s.Size);
            if (s.Kind != ObstacleKind.Stone) s.Counter = Mathf.Max(1, EditorGUILayout.IntField("Đếm", s.Counter, GUILayout.Width(120)));
            bool delete = GUILayout.Button("Xoá", GUILayout.Width(50));
            EditorGUILayout.EndHorizontal();
            if (delete) return Remove(list, Selected);
            if (s.Size == old.Size && s.Counter == old.Counter) return false;
            list[Selected] = s;
            return true;
        }

        private ObstacleSpec NewSpec(Vector2Int cell)
        {
            var spec = new ObstacleSpec { Kind = Kind, Cell = cell, Counter = Kind == ObstacleKind.Stone ? 0 : _counter, Cells = new Vector2Int[0] };
            if (Kind == ObstacleKind.Crate) spec.Size = SizeAt(_crateSizes, _crateSize);
            if (Kind == ObstacleKind.Stone) spec.Size = SizeAt(_stoneSizes, _stoneSize);
            if (Kind == ObstacleKind.Ice) spec.Cells = new[] { Vector2Int.zero };
            return spec;
        }

        // Thêm/bớt một ô của băng đang chọn; bớt ô gốc thì lấy ô còn lại đầu tiên làm gốc (số đếm hiện ở ô gốc).
        private bool ToggleIceCell(List<ObstacleSpec> list, Vector2Int cell)
        {
            var s = list[Selected];
            var cells = LevelValidator.Footprint(s);
            if (!cells.Remove(cell)) cells.Add(cell);
            if (cells.Count == 0) return Remove(list, Selected);
            s.Cell = cells[0];
            s.Cells = new Vector2Int[cells.Count];
            for (int i = 0; i < cells.Count; i++) s.Cells[i] = cells[i] - s.Cell;
            list[Selected] = s;
            return true;
        }

        private bool Remove(List<ObstacleSpec> list, int index)
        {
            if (index < 0) return false;
            list.RemoveAt(index);
            Selected = -1;
            return true;
        }

        private static int IndexAt(List<ObstacleSpec> list, Vector2Int cell)
        {
            for (int i = list.Count - 1; i >= 0; i--)
                if (LevelValidator.Footprint(list[i]).Contains(cell)) return i;
            return -1;
        }

        private static bool IsIce(List<ObstacleSpec> list, int i) => i >= 0 && i < list.Count && list[i].Kind == ObstacleKind.Ice;

        private static int SizePopup(List<Vector2Int> sizes, int index) =>
            EditorGUILayout.Popup(index, SizeNames(sizes), GUILayout.Width(70));

        private static Vector2Int PickSize(List<Vector2Int> sizes, Vector2Int current)
        {
            int index = Mathf.Max(0, sizes.IndexOf(current));
            return SizeAt(sizes, SizePopup(sizes, index));
        }

        private static Vector2Int SizeAt(List<Vector2Int> sizes, int index) =>
            sizes.Count == 0 ? Vector2Int.one : sizes[Mathf.Clamp(index, 0, sizes.Count - 1)];

        private static string[] SizeNames(List<Vector2Int> sizes)
        {
            var names = new string[sizes.Count];
            for (int i = 0; i < sizes.Count; i++) names[i] = $"{sizes[i].x}×{sizes[i].y}";
            return names;
        }

        private static void AddSize(List<Vector2Int> sizes, Obstacle prefab)
        {
            if (prefab == null || prefab.Cells == null) return;
            var size = LevelBuilder.SizeOf(prefab.Cells);
            if (!sizes.Contains(size)) sizes.Add(size);
        }
    }
}
