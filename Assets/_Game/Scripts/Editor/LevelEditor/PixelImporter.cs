using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Ảnh pixel PNG → tranh cá: 1 px = 1 cá, điểm trong suốt (alpha &lt; 50%) = nước, còn lại lấy màu cá gần nhất
    /// trong bảng màu (GAME_DESIGN mục 4). Đọc thẳng file nên không cần đổi cài đặt nhập của ảnh.</summary>
    public static class PixelImporter
    {
        private const float WaterAlpha = 0.5f;
        // Khoảng cách RGB (0–1.73) coi là "lệch xa bảng màu" → báo để người dùng kiểm lại.
        private const float WarnDistance = 0.2f;

        public static LevelMap Import(string path, FishColor[] palette, List<string> messages)
        {
            var tex = new Texture2D(2, 2);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path))) return Fail(messages, "Không đọc được ảnh: " + path);
                if (tex.width > LevelMap.MaxSize || tex.height > LevelMap.MaxSize)
                    return Fail(messages, $"Ảnh {tex.width}×{tex.height} lớn hơn {LevelMap.MaxSize}×{LevelMap.MaxSize}.");
                return Convert(tex, palette, messages);
            }
            finally { Object.DestroyImmediate(tex); }
        }

        /// <summary>Màu cá gần nhất; `distance` = khoảng cách RGB.</summary>
        public static FishColor Nearest(Color c, FishColor[] palette, out float distance)
        {
            FishColor best = null;
            distance = float.MaxValue;
            foreach (var fc in palette)
            {
                if (fc == null) continue;
                var d = new Vector3(c.r - fc.Color.r, c.g - fc.Color.g, c.b - fc.Color.b).magnitude;
                if (d >= distance) continue;
                distance = d;
                best = fc;
            }
            return best;
        }

        // Hàng ảnh tính từ dưới lên, tranh tính từ trên xuống → lật dọc.
        private static LevelMap Convert(Texture2D tex, FishColor[] palette, List<string> messages)
        {
            var map = new LevelMap(tex.width, tex.height);
            int far = 0;
            for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                    map.Set(x, y, Classify(tex.GetPixel(x, tex.height - 1 - y), palette, ref far));
            messages.Add($"Đã nhập {tex.width}×{tex.height}, {map.FishCount} cá.");
            if (far > 0) messages.Add($"{far} điểm ảnh lệch xa bảng màu — đã lấy màu gần nhất, nên kiểm lại.");
            return map;
        }

        private static char Classify(Color c, FishColor[] palette, ref int far)
        {
            if (c.a < WaterAlpha) return LevelMap.Water;
            var fc = Nearest(c, palette, out var d);
            if (fc == null) return LevelMap.Water;
            if (d > WarnDistance) far++;
            return fc.Code[0];
        }

        private static LevelMap Fail(List<string> messages, string text)
        {
            messages.Add(text);
            return null;
        }
    }
}
