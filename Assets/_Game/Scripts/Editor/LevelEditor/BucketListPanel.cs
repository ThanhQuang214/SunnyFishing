using UnityEditor;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Khối "Danh sách xô" trong Level Editor: tìm seed bộ sinh (BucketListTool.Search), kiểm danh sách đang lưu,
    /// bảng kết quả xếp hạng với nút Ghi từng seed hợp lệ. Cần Play Mode — LevelEditorPlay tự bật.</summary>
    public class BucketListPanel
    {
        private const int MaxSeeds = 30;

        private LevelData _shownFor;
        private int _seedFrom;
        private int _count = 15;
        private string _lastWrite;

        public void Draw(LevelData data, LevelValidator validator)
        {
            if (data != _shownFor) (_shownFor, _seedFrom, _lastWrite) = (data, data.Generator.Seed, null);
            EditorGUILayout.LabelField("Danh sách xô", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Đang lưu: {data.Buckets.Count} xô, seed {data.Generator.Seed}");
            DrawControls(data, validator);
            if (BucketListTool.Busy)
            {
                EditorGUILayout.HelpBox($"Đang chạy {BucketListTool.Progress} (mỗi seed ~3 s, Unity chạy chậm khi cửa sổ khác đang được chọn).", MessageType.None);
                return;
            }
            if (!string.IsNullOrEmpty(_lastWrite)) EditorGUILayout.HelpBox(_lastWrite, MessageType.Info);
            if (BucketListTool.LastLevel == data) DrawResults(data);
        }

        private void DrawControls(LevelData data, LevelValidator validator)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Seed từ", GUILayout.Width(50));
            _seedFrom = EditorGUILayout.IntField(_seedFrom, GUILayout.Width(50));
            EditorGUILayout.LabelField("số seed", GUILayout.Width(50));
            _count = Mathf.Clamp(EditorGUILayout.IntField(_count, GUILayout.Width(36)), 1, MaxSeeds);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            GUI.enabled = validator.MapValid && !BucketListTool.Busy;
            if (GUILayout.Button("Tìm seed")) Start(data, LevelEditorPlay.Job.Search);
            GUI.enabled = validator.MapValid && !BucketListTool.Busy && data.Buckets.Count > 0;
            if (GUILayout.Button("Kiểm danh sách")) Start(data, LevelEditorPlay.Job.Verify);
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            if (!validator.MapValid) EditorGUILayout.HelpBox("Sửa hết lỗi bản đồ/vật cản/giỏ trước.", MessageType.None);
        }

        private void Start(LevelData data, LevelEditorPlay.Job job)
        {
            _lastWrite = null;
            LevelEditorPlay.Run(data, job, _seedFrom, _count);
        }

        // Bảng: seed · hợp lệ · bot ngẫu nhiên % · số xô · xô lẻ (≤ 2) · nút Ghi.
        private void DrawResults(LevelData data)
        {
            EditorGUILayout.LabelField("seed   hợp lệ   ngẫu nhiên   xô   xô ≤2   (tham lam)", EditorStyles.miniBoldLabel);
            foreach (var r in BucketListTool.LastResults) DrawRow(data, r);
        }

        private void DrawRow(LevelData data, BucketListResult r)
        {
            EditorGUILayout.BeginHorizontal();
            string current = r.Seed == data.Generator.Seed ? " (đang lưu)" : "";
            EditorGUILayout.LabelField($"{r.Seed}{current}", GUILayout.Width(100));
            EditorGUILayout.LabelField(r.Valid ? "✓" : "✗", GUILayout.Width(20));
            EditorGUILayout.LabelField($"{r.RandomRate}%", GUILayout.Width(40));
            EditorGUILayout.LabelField($"{r.Buckets.Count}", GUILayout.Width(26));
            EditorGUILayout.LabelField($"{r.SmallBuckets}", GUILayout.Width(26));
            EditorGUILayout.LabelField(r.GreedyWon ? "G✓" : "G✗", GUILayout.Width(26));
            GUI.enabled = r.Valid;
            if (GUILayout.Button("Ghi", GUILayout.Width(44))) _lastWrite = BucketListTool.Write(data, r);
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
            if (!r.Valid && !string.IsNullOrEmpty(r.CapacityError)) EditorGUILayout.LabelField("   " + r.CapacityError, EditorStyles.miniLabel);
        }
    }
}
