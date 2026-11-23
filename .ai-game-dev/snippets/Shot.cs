using UnityEngine;

public static class Shot
{
    /// <summary>Render Camera.main, cắt vùng quanh điểm thế giới (bán kính px), lưu PNG.</summary>
    public static string Save(string path, Vector3 focus, int half, int w = 1080, int h = 1920)
    {
        var cam = Camera.main;
        var rt = RenderTexture.GetTemporary(w, h, 24);
        var old = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = old;
        var sp = cam.WorldToViewportPoint(focus);
        int cx = Mathf.RoundToInt(sp.x * w), cy = Mathf.RoundToInt(sp.y * h);
        int x0 = Mathf.Clamp(cx - half, 0, w - 2 * half), y0 = Mathf.Clamp(cy - half, 0, h - 2 * half);
        if (half <= 0) { x0 = 0; y0 = 0; }
        int cw = half <= 0 ? w : 2 * half, ch = half <= 0 ? h : 2 * half;
        RenderTexture.active = rt;
        var tex = new Texture2D(cw, ch, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(x0, y0, cw, ch), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return path;
    }

    /// <summary>Ghép nhiều PNG cùng cỡ thành một bảng (cols cột), ảnh đầu ở góc trên trái.</summary>
    public static string Sheet(string[] paths, string outPath, int cols)
    {
        var first = Load(paths[0]);
        int w = first.width, h = first.height, rows = (paths.Length + cols - 1) / cols;
        var sheet = new Texture2D(w * cols, h * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < paths.Length; i++)
        {
            var t = i == 0 ? first : Load(paths[i]);
            sheet.SetPixels((i % cols) * w, (rows - 1 - i / cols) * h, w, h, t.GetPixels());
            Object.DestroyImmediate(t);
        }
        sheet.Apply();
        System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
        foreach (var p in paths) System.IO.File.Delete(p);
        return outPath;
    }

    private static Texture2D Load(string path)
    {
        var t = new Texture2D(2, 2);
        t.LoadImage(System.IO.File.ReadAllBytes(path));
        return t;
    }
}
