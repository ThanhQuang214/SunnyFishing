using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Các khối giao diện phụ của Level Editor: bút màu cá, thông số màn (hiển thị, luật, giỏ) vẽ bằng
    /// PropertyField của LevelData, và bảng lỗi/cảnh báo của LevelValidator.</summary>
    public static class LevelSidePanel
    {
        public static readonly Color WaterColor = new Color(0.33f, 0.62f, 0.80f);

        // Field của LevelData sửa thẳng bằng Inspector chuẩn (giỏ là danh sách có sẵn nút thêm/bớt/kéo thứ tự).
        private static readonly string[] SettingFields =
            { "_displayName", "_tutorials", "_scenery", "_boatPrefab", "_direction", "_turnsPerRotation", "_waitSlots", "_waitCapacity", "_baskets", "_generator" };

        /// <summary>Hàng nút bút màu; trả về bút đang chọn.</summary>
        public static char DrawPalette(char brush, FishColor[] palette)
        {
            EditorGUILayout.BeginHorizontal();
            brush = BrushButton(brush, LevelMap.Water, "Nước", WaterColor);
            foreach (var fc in palette)
                if (fc != null && fc.Code.Length > 0) brush = BrushButton(brush, fc.Code[0], fc.Code, fc.Color);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Chuột trái: tô bút đang chọn · chuột phải: tô nước", EditorStyles.miniLabel);
            return brush;
        }

        /// <summary>Thông số màn; true nếu có field đổi.</summary>
        public static bool DrawSettings(LevelData data)
        {
            var so = new SerializedObject(data);
            so.Update();
            foreach (var field in SettingFields)
                EditorGUILayout.PropertyField(so.FindProperty(field), true);
            return so.ApplyModifiedProperties();
        }

        public static void DrawValidation(LevelValidator validator)
        {
            EditorGUILayout.LabelField("Kiểm lỗi", EditorStyles.boldLabel);
            if (validator.Errors.Count == 0 && validator.Warnings.Count == 0)
                EditorGUILayout.HelpBox("Hợp lệ.", MessageType.Info);
            foreach (var e in validator.Errors) EditorGUILayout.HelpBox(e, MessageType.Error);
            foreach (var w in validator.Warnings) EditorGUILayout.HelpBox(w, MessageType.Warning);
        }

        /// <summary>"R 20, K 18 …" — số cá từng màu trên tranh.</summary>
        public static string ColorCounts(LevelMap map)
        {
            var counts = new SortedDictionary<char, int>();
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++) Count(counts, map.Get(x, y));
            var parts = new List<string>();
            foreach (var pair in counts) parts.Add($"{pair.Key} {pair.Value}");
            return string.Join(", ", parts);
        }

        private static void Count(SortedDictionary<char, int> counts, char code)
        {
            if (code == LevelMap.Water) return;
            counts.TryGetValue(code, out var n);
            counts[code] = n + 1;
        }

        private static char BrushButton(char brush, char code, string label, Color color)
        {
            var old = GUI.backgroundColor;
            GUI.backgroundColor = color;
            bool on = GUILayout.Toggle(brush == code, label, "Button", GUILayout.Width(label.Length > 1 ? 48 : 30), GUILayout.Height(24));
            GUI.backgroundColor = old;
            return on ? code : brush;
        }
    }
}
