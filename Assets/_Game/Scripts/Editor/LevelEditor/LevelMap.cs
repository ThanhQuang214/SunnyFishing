namespace SunnyFishing.Editor
{
    /// <summary>Tranh cá của màn khi sửa trong Level Editor: Width × Height ô (không gồm viền), '.' = nước,
    /// y = 0 ở hàng trên cùng (giống thứ tự Rows). LevelData.Rows = tranh + 1 ô nước viền quanh.</summary>
    public class LevelMap
    {
        public const char Water = '.';
        public const int MaxSize = 24;

        private readonly char[,] _cells;

        public int Width { get; }
        public int Height { get; }

        public LevelMap(int width, int height)
        {
            Width = width;
            Height = height;
            _cells = new char[width, height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) _cells[x, y] = Water;
        }

        /// <summary>Đọc Rows (gồm viền) → tranh. Rows trống hoặc quá nhỏ → tranh nước 13×10.</summary>
        public static LevelMap FromRows(string[] rows)
        {
            if (rows == null || rows.Length < 3 || rows[0].Length < 3) return new LevelMap(13, 10);
            var map = new LevelMap(rows[0].Length - 2, rows.Length - 2);
            for (int y = 0; y < map.Height; y++)
                map.CopyRow(rows[y + 1], y);
            return map;
        }

        /// <summary>Tranh → Rows (thêm 1 ô nước viền).</summary>
        public string[] ToRows()
        {
            var rows = new string[Height + 2];
            string water = new string(Water, Width + 2);
            rows[0] = water;
            rows[Height + 1] = water;
            var line = new char[Width];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++) line[x] = _cells[x, y];
                rows[y + 1] = Water + new string(line) + Water;
            }
            return rows;
        }

        public char Get(int x, int y) => _cells[x, y];

        public void Set(int x, int y, char code) => _cells[x, y] = code;

        /// <summary>Bản sao cỡ mới; giữ góc trên trái, phần thêm là nước.</summary>
        public LevelMap Resized(int width, int height)
        {
            var map = new LevelMap(width, height);
            int w = System.Math.Min(width, Width), h = System.Math.Min(height, Height);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) map._cells[x, y] = _cells[x, y];
            return map;
        }

        public int FishCount
        {
            get
            {
                int n = 0;
                foreach (var c in _cells) n += c != Water ? 1 : 0;
                return n;
            }
        }

        // Hàng ngắn hơn bề rộng (dữ liệu tay cũ) → phần thiếu là nước.
        private void CopyRow(string row, int y)
        {
            for (int x = 0; x < Width; x++)
                _cells[x, y] = x + 1 < row.Length ? row[x + 1] : Water;
        }
    }
}
