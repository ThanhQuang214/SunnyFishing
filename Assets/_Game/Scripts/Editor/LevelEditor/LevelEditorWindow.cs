using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Level Editor (giai đoạn 4C): mở/tạo LevelData, tô tranh cá, đặt vật cản trên lưới, sửa giỏ/luật,
    /// kiểm lỗi (LevelValidator), nhập ảnh pixel PNG, xuất PIC_*, tìm/ghi danh sách xô, chơi thử (tự bật Play Mode).
    /// Mỗi nét tô / lần đặt = một bước Undo; lưu khi nhả chuột hoặc rời cửa sổ.</summary>
    public class LevelEditorWindow : EditorWindow
    {
        private const int DefaultWidth = 13, DefaultHeight = 10;
        private const float SideWidth = 360f;
        private static readonly string[] Modes = { "Tô cá", "Vật cản" };

        private readonly LevelGridView _grid = new LevelGridView();
        private readonly BucketListPanel _buckets = new BucketListPanel();
        private bool _wasBusy;
        private readonly List<string> _messages = new List<string>();
        private LevelData _data;
        private LevelMap _map;
        private List<ObstacleSpec> _obstacles = new List<ObstacleSpec>();
        private LevelKit _kit;
        private ObstacleTool _tool;
        private LevelValidator _validator;
        private char _brush = 'R';
        private int _mode;
        private int _newWidth, _newHeight;
        private int _undoGroup;
        private Vector2 _gridScroll, _sideScroll;

        [MenuItem("Window/SunnyFishing/Level Editor")]
        public static void Open() => GetWindow<LevelEditorWindow>("Level Editor");

        private void OnEnable()
        {
            _kit = LevelAssets.Kit;
            if (_kit != null) (_tool, _validator) = (new ObstacleTool(_kit), new LevelValidator(_kit));
            Undo.undoRedoPerformed += Reload;
            if (_data != null) Reload();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Reload;
            Save();
        }

        private void OnLostFocus() => Save();

        // Công cụ danh sách xô chạy theo khung hình → vẽ lại để thấy tiến độ và bảng kết quả khi xong.
        private void OnInspectorUpdate()
        {
            bool busy = BucketListTool.Busy;
            if (busy || _wasBusy) Repaint();
            _wasBusy = busy;
        }

        // Chọn một LevelData trong Project → mở luôn.
        private void OnSelectionChange()
        {
            if (Selection.activeObject is LevelData data && data != _data) Load(data);
        }

        private void OnGUI()
        {
            if (_kit == null)
            {
                EditorGUILayout.HelpBox("Thiếu " + LevelAssets.KitPath, MessageType.Error);
                return;
            }
            DrawToolbar();
            if (_data == null || _map == null) return;
            if (Event.current.type == EventType.Layout) _validator.Validate(_data);
            EditorGUILayout.BeginHorizontal();
            DrawEditArea();
            DrawSide();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal();
            var picked = (LevelData)EditorGUILayout.ObjectField(_data, typeof(LevelData), false);
            if (picked != _data) Load(picked);
            if (GUILayout.Button("Mới…", GUILayout.Width(60))) CreateLevel(new LevelMap(DefaultWidth, DefaultHeight), "New");
            if (GUILayout.Button("Nhập PNG…", GUILayout.Width(90))) ImportPng();
            GUI.enabled = _data != null;
            if (GUILayout.Button("Xuất PIC_*", GUILayout.Width(80))) ExportThumbnail();
            GUI.enabled = _data != null && !LevelAssets.InCatalog(_data);
            if (GUILayout.Button("Thêm vào Catalog", GUILayout.Width(120))) LevelAssets.AddToCatalog(_data);
            GUI.enabled = _data != null && _validator.MapValid && !BucketListTool.Busy;
            if (GUILayout.Button("▶ Chơi thử", GUILayout.Width(90))) PlayTest();
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawEditArea()
        {
            EditorGUILayout.BeginVertical();
            DrawSize();
            _mode = GUILayout.Toolbar(_mode, Modes, GUILayout.Width(200));
            if (_mode == 0) _brush = LevelSidePanel.DrawPalette(_brush, _kit.Palette);
            else if (_tool.DrawPanel(_obstacles)) WriteObstacles(true);
            DrawGrid();
            DrawInfo();
            EditorGUILayout.EndVertical();
        }

        private void DrawSize()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Tranh {_map.Width}×{_map.Height}", GUILayout.Width(90));
            _newWidth = Mathf.Clamp(EditorGUILayout.IntField(_newWidth, GUILayout.Width(36)), 1, LevelMap.MaxSize);
            _newHeight = Mathf.Clamp(EditorGUILayout.IntField(_newHeight, GUILayout.Width(36)), 1, LevelMap.MaxSize);
            if (GUILayout.Button("Đổi cỡ", GUILayout.Width(60))) Resize();
            GUILayout.FlexibleSpace();
            _grid.CellSize = EditorGUILayout.Slider(_grid.CellSize, 10f, 36f, GUILayout.Width(160));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawGrid()
        {
            _gridScroll = EditorGUILayout.BeginScrollView(_gridScroll);
            var e = Event.current;
            if (e.type == EventType.MouseDown) _undoGroup = Undo.GetCurrentGroup();
            int selected = _mode == 1 ? _tool.Selected : -1;
            if (_grid.Draw(_map, _obstacles, selected, _kit.Palette, out var click)) OnGridClick(click);
            if (e.rawType == EventType.MouseUp) EndStroke();
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag) Repaint();
            EditorGUILayout.EndScrollView();
        }

        private void OnGridClick(GridClick click)
        {
            if (_mode == 1)
            {
                if (_tool.HandleClick(_obstacles, click)) WriteObstacles(false);
                return;
            }
            if (!LevelGridView.ToPicture(_map, click.Cell, out int x, out int y)) return;
            char code = click.Button == 1 ? LevelMap.Water : _brush;
            if (_map.Get(x, y) == code) return;
            _map.Set(x, y, code);
            LevelAssets.WriteMap(_data, _map);
        }

        private void EndStroke()
        {
            Undo.CollapseUndoOperations(_undoGroup);
            Undo.SetCurrentGroupName(_mode == 0 ? "Tô tranh cá" : "Sửa vật cản");
            Save();
        }

        private void DrawInfo()
        {
            var hover = _grid.HoverCell;
            string cell = hover.HasValue ? $" · ô ({hover.Value.x}, {hover.Value.y})" : "";
            EditorGUILayout.LabelField($"{_map.FishCount} cá · {LevelSidePanel.ColorCounts(_map)}{cell}");
            foreach (var m in _messages) EditorGUILayout.HelpBox(m, MessageType.Info);
        }

        private void DrawSide()
        {
            _sideScroll = EditorGUILayout.BeginScrollView(_sideScroll, GUILayout.Width(SideWidth));
            LevelSidePanel.DrawValidation(_validator);
            EditorGUILayout.Space();
            _buckets.Draw(_data, _validator);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Màn", EditorStyles.boldLabel);
            if (LevelSidePanel.DrawSettings(_data)) Repaint();
            EditorGUILayout.EndScrollView();
        }

        private void Load(LevelData data)
        {
            _data = data;
            _messages.Clear();
            _tool?.Deselect();
            Reload();
        }

        private void Reload()
        {
            _map = _data != null ? LevelMap.FromRows(_data.Rows) : null;
            _obstacles = _data != null ? LevelAssets.ReadObstacles(_data) : new List<ObstacleSpec>();
            if (_map != null) (_newWidth, _newHeight) = (_map.Width, _map.Height);
            Repaint();
        }

        private void Save()
        {
            if (_data != null) AssetDatabase.SaveAssetIfDirty(_data);
        }

        private void WriteObstacles(bool save)
        {
            LevelAssets.WriteObstacles(_data, _obstacles);
            if (save) Save();
        }

        // Giữ góc trên trái → hàng dưới cùng dời theo chiều cao mới; vật cản dời cùng để vẫn nằm đúng chỗ so với cá.
        private void Resize()
        {
            ObstacleTool.ShiftZ(_obstacles, _newHeight - _map.Height);
            Commit(_map.Resized(_newWidth, _newHeight));
            WriteObstacles(true);
        }

        private void Commit(LevelMap map)
        {
            _map = map;
            (_newWidth, _newHeight) = (map.Width, map.Height);
            LevelAssets.WriteMap(_data, map);
            Save();
        }

        private void ImportPng()
        {
            string path = EditorUtility.OpenFilePanel("Ảnh pixel (1 px = 1 cá)", "", "png");
            if (string.IsNullOrEmpty(path)) return;
            _messages.Clear();
            var map = PixelImporter.Import(path, _kit.Palette, _messages);
            if (map == null) return;
            if (_data != null && EditorUtility.DisplayDialog("Nhập PNG", $"Thay tranh của {_data.name}?", "Thay", "Tạo màn mới"))
                Commit(map);
            else CreateLevel(map, Path.GetFileNameWithoutExtension(path));
        }

        private void CreateLevel(LevelMap map, string pictureName)
        {
            int next = (LevelAssets.Catalog != null ? LevelAssets.Catalog.Count : 0) + 1;
            string path = EditorUtility.SaveFilePanelInProject("Màn mới", $"LV_{next:00}_{pictureName}", "asset",
                "Tên theo số + tên tranh tiếng Anh", LevelAssets.DataFolder);
            if (string.IsNullOrEmpty(path)) return;
            var messages = new List<string>(_messages);
            Load(LevelAssets.Create(path, map));
            _messages.AddRange(messages);
            Selection.activeObject = _data;
        }

        // Danh sách xô trống thì màn chạy bằng bộ sinh theo trạng thái — vẫn chơi thử được, Ramp báo đúng xô sinh ra.
        private void PlayTest()
        {
            Save();
            LevelEditorPlay.Run(_data, LevelEditorPlay.Job.Play);
        }

        private void ExportThumbnail()
        {
            string name = LevelAssets.PictureName(_data);
            string path = ThumbnailExporter.PathFor(name);
            if (File.Exists(path) && !EditorUtility.DisplayDialog("Xuất PIC_*", $"Ghi đè {path}?", "Ghi đè", "Huỷ")) return;
            LevelAssets.WriteThumbnail(_data, ThumbnailExporter.Export(_map, name, _kit.Palette));
            _messages.Add("Đã xuất " + path);
        }
    }
}
