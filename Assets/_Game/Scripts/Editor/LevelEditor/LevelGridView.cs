using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Một lần bấm/kéo chuột trên lưới, theo toạ độ màn (x gồm viền, z = 0 ở hàng dưới cùng).</summary>
    public struct GridClick
    {
        public Vector2Int Cell;
        public int Button;
        public bool Drag;
    }

    /// <summary>Vẽ lưới màn trong Level Editor (tranh + 1 ô nước viền, đúng như Rows) và vật cản phủ lên trên;
    /// báo lần bấm chuột cho cửa sổ quyết định (tô cá hay đặt vật cản).</summary>
    public class LevelGridView
    {
        private static readonly Color WaterColor = new Color(0.33f, 0.62f, 0.80f);
        private static readonly Color BorderColor = new Color(0.22f, 0.44f, 0.60f);
        private static readonly Color LineColor = new Color(0f, 0f, 0f, 0.35f);
        private static readonly Color CrateColor = new Color(0.62f, 0.40f, 0.18f, 0.9f);
        private static readonly Color StoneColor = new Color(0.45f, 0.45f, 0.48f, 0.9f);
        private static readonly Color IceColor = new Color(0.85f, 0.97f, 1f, 0.55f);
        private static readonly Color SelectColor = new Color(1f, 0.9f, 0.1f, 1f);
        private const float Gap = 1f;

        private Rect _rect;
        private int _rows;

        public float CellSize { get; set; } = 22f;

        /// <summary>Ô dưới chuột (toạ độ màn), null nếu chuột ngoài lưới.</summary>
        public Vector2Int? HoverCell { get; private set; }

        /// <summary>Vẽ lưới + vật cản (`selected` = vật cản đang chọn, -1 nếu không); true nếu có bấm/kéo chuột trong lưới.</summary>
        public bool Draw(LevelMap map, IReadOnlyList<ObstacleSpec> obstacles, int selected, FishColor[] palette, out GridClick click)
        {
            int cols = map.Width + 2;
            _rows = map.Height + 2;
            _rect = GUILayoutUtility.GetRect(cols * CellSize, _rows * CellSize, GUILayout.ExpandWidth(false));
            if (Event.current.type == EventType.Repaint)
            {
                PaintFish(map, palette);
                for (int i = 0; i < obstacles.Count; i++) PaintObstacle(obstacles[i], i == selected);
            }
            return ReadMouse(cols, out click);
        }

        /// <summary>Ô màn → ô tranh (x, y từ trên xuống); false nếu là ô viền.</summary>
        public static bool ToPicture(LevelMap map, Vector2Int cell, out int x, out int y)
        {
            x = cell.x - 1;
            y = map.Height - cell.y;
            return x >= 0 && y >= 0 && x < map.Width && y < map.Height;
        }

        private void PaintFish(LevelMap map, FishColor[] palette)
        {
            EditorGUI.DrawRect(_rect, LineColor);
            for (int z = 0; z < _rows; z++)
                for (int x = 0; x < map.Width + 2; x++)
                    EditorGUI.DrawRect(CellRect(new Vector2Int(x, z)), FishColor(map, new Vector2Int(x, z), palette));
        }

        private static Color FishColor(LevelMap map, Vector2Int cell, FishColor[] palette)
        {
            if (!ToPicture(map, cell, out int x, out int y)) return BorderColor;
            char code = map.Get(x, y);
            return code == LevelMap.Water ? WaterColor : ThumbnailExporter.ColorOf(code, palette);
        }

        private void PaintObstacle(ObstacleSpec spec, bool selected)
        {
            var color = spec.Kind == ObstacleKind.Crate ? CrateColor : spec.Kind == ObstacleKind.Stone ? StoneColor : IceColor;
            var cells = LevelValidator.Footprint(spec);
            foreach (var c in cells)
            {
                var r = CellRect(c);
                if (selected) EditorGUI.DrawRect(r, SelectColor);
                EditorGUI.DrawRect(selected ? Inset(r, 2f) : Inset(r, 3f), color);
            }
            if (cells.Count == 0 || spec.Kind == ObstacleKind.Stone) return;
            GUI.Label(CellRect(cells[0]), spec.Counter.ToString(), EditorStyles.whiteBoldLabel);
        }

        private bool ReadMouse(int cols, out GridClick click)
        {
            var e = Event.current;
            click = default;
            bool inside = _rect.Contains(e.mousePosition);
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag) HoverCell = inside ? CellAt(e.mousePosition) : (Vector2Int?)null;
            bool press = e.type == EventType.MouseDown || e.type == EventType.MouseDrag;
            if (!press || !inside || e.button > 1) return false;
            click = new GridClick { Cell = CellAt(e.mousePosition), Button = e.button, Drag = e.type == EventType.MouseDrag };
            e.Use();
            return click.Cell.x < cols;
        }

        private Vector2Int CellAt(Vector2 p)
        {
            int c = (int)((p.x - _rect.x) / CellSize), r = (int)((p.y - _rect.y) / CellSize);
            return new Vector2Int(c, _rows - 1 - r);
        }

        private Rect CellRect(Vector2Int cell) =>
            new Rect(_rect.x + cell.x * CellSize + Gap, _rect.y + (_rows - 1 - cell.y) * CellSize + Gap, CellSize - Gap, CellSize - Gap);

        private static Rect Inset(Rect r, float d) => new Rect(r.x + d, r.y + d, r.width - 2 * d, r.height - 2 * d);
    }
}
