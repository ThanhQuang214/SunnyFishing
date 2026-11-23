using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Đọc/ghi asset cho Level Editor: LevelKit, LevelCatalog, tạo LevelData mới, ghi Rows/ảnh thu nhỏ
    /// (qua SerializedObject để có Undo và không cần thêm setter vào LevelData).</summary>
    public static class LevelAssets
    {
        public const string DataFolder = "Assets/_Game/Levels/Data";
        public const string KitPath = "Assets/_Game/Config/LevelKit.asset";
        public const string CatalogPath = "Assets/_Game/Config/LevelCatalog.asset";
        public const string BoatPath = "Assets/_Game/Prefabs/Boat/PF_Boat.prefab";

        public static LevelKit Kit => AssetDatabase.LoadAssetAtPath<LevelKit>(KitPath);
        public static LevelCatalog Catalog => AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);

        /// <summary>"LV_03_Watermelon" → "Watermelon" (tên dùng cho PIC_*).</summary>
        public static string PictureName(LevelData data) => Regex.Replace(data.name, @"^LV_\d+_", "");

        /// <summary>Tạo LevelData mới ở `path` với tranh `map`, tàu 3 chỗ, hải lưu mặc định.</summary>
        public static LevelData Create(string path, LevelMap map)
        {
            var data = ScriptableObject.CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(data, path);
            var so = new SerializedObject(data);
            so.FindProperty("_displayName").stringValue = PictureName(data);
            so.FindProperty("_boatPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Boat>(BoatPath);
            SetRows(so, map);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(data);
            return data;
        }

        /// <summary>Ghi tranh vào Rows (một bước Undo).</summary>
        public static void WriteMap(LevelData data, LevelMap map)
        {
            var so = new SerializedObject(data);
            SetRows(so, map);
            so.ApplyModifiedProperties();
        }

        /// <summary>Bản sao danh sách vật cản để sửa (sao cả mảng Cells của băng).</summary>
        public static List<ObstacleSpec> ReadObstacles(LevelData data)
        {
            var list = new List<ObstacleSpec>();
            foreach (var o in data.Obstacles)
            {
                var copy = o;
                copy.Cells = o.Cells != null ? (Vector2Int[])o.Cells.Clone() : new Vector2Int[0];
                list.Add(copy);
            }
            return list;
        }

        /// <summary>Ghi cả danh sách vật cản (một bước Undo).</summary>
        public static void WriteObstacles(LevelData data, List<ObstacleSpec> list)
        {
            var so = new SerializedObject(data);
            var prop = so.FindProperty("_obstacles");
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) WriteObstacle(prop.GetArrayElementAtIndex(i), list[i]);
            so.ApplyModifiedProperties();
        }

        private static void WriteObstacle(SerializedProperty p, ObstacleSpec s)
        {
            p.FindPropertyRelative("Kind").enumValueIndex = (int)s.Kind;
            p.FindPropertyRelative("Cell").vector2IntValue = s.Cell;
            p.FindPropertyRelative("Size").vector2IntValue = s.Size;
            p.FindPropertyRelative("Counter").intValue = s.Counter;
            var cells = p.FindPropertyRelative("Cells");
            int n = s.Cells != null ? s.Cells.Length : 0;
            cells.arraySize = n;
            for (int i = 0; i < n; i++) cells.GetArrayElementAtIndex(i).vector2IntValue = s.Cells[i];
        }

        public static void WriteThumbnail(LevelData data, Sprite sprite)
        {
            var so = new SerializedObject(data);
            so.FindProperty("_thumbnail").objectReferenceValue = sprite;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(data);
        }

        public static bool InCatalog(LevelData data)
        {
            var catalog = Catalog;
            if (catalog == null) return false;
            for (int i = 0; i < catalog.Count; i++)
                if (catalog.Get(i) == data) return true;
            return false;
        }

        /// <summary>Thêm màn vào cuối LevelCatalog.</summary>
        public static void AddToCatalog(LevelData data)
        {
            var so = new SerializedObject(Catalog);
            var list = so.FindProperty("_levels");
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = data;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(so.targetObject);
        }

        private static void SetRows(SerializedObject so, LevelMap map)
        {
            var rows = map.ToRows();
            var prop = so.FindProperty("_rows");
            prop.arraySize = rows.Length;
            for (int i = 0; i < rows.Length; i++) prop.GetArrayElementAtIndex(i).stringValue = rows[i];
        }
    }
}
