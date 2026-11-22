using System.IO;
using UnityEditor;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Tranh cá → ảnh thu nhỏ `Levels/Pictures/PIC_<Tên>.png` (1 px = 1 cá, đúng màu bảng màu, nước trong suốt).
    /// Preset PR_Texture_Pictures tự áp cài đặt nhập (Sprite, Point, không nén) cho file mới trong thư mục này.</summary>
    public static class ThumbnailExporter
    {
        public const string Folder = "Assets/_Game/Levels/Pictures";

        public static string PathFor(string pictureName) => $"{Folder}/PIC_{pictureName}.png";

        public static Sprite Export(LevelMap map, string pictureName, FishColor[] palette)
        {
            var tex = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false);
            try
            {
                for (int y = 0; y < map.Height; y++)
                    for (int x = 0; x < map.Width; x++)
                        tex.SetPixel(x, map.Height - 1 - y, ColorOf(map.Get(x, y), palette));
                string path = PathFor(pictureName);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            finally { Object.DestroyImmediate(tex); }
        }

        /// <summary>Màu hiển thị của một mã ô ('.' = trong suốt; mã lạ = hồng báo lỗi).</summary>
        public static Color ColorOf(char code, FishColor[] palette)
        {
            if (code == LevelMap.Water) return Color.clear;
            foreach (var fc in palette)
                if (fc != null && fc.Code.Length > 0 && fc.Code[0] == code) return fc.Color;
            return Color.magenta;
        }
    }
}
