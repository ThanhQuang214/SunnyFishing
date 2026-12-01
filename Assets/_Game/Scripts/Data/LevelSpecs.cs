using System;
using UnityEngine;

namespace SunnyFishing
{
    public enum ObstacleKind { Crate, Stone, Ice }

    /// <summary>Một vật cản trong LevelData. Ô tính theo lưới của màn (0,0 = góc dưới trái của bản đồ).</summary>
    [Serializable]
    public struct ObstacleSpec
    {
        [Tooltip("Thùng, đá hay băng.")]
        public ObstacleKind Kind;

        [Tooltip("Ô gốc (góc dưới trái của vật).")]
        public Vector2Int Cell;

        [Tooltip("Thùng/đá: cỡ (rộng theo x, cao theo z). Băng: bỏ qua.")]
        public Vector2Int Size;

        [Tooltip("Băng: các ô phủ, tính từ ô gốc. Thùng/đá: để trống.")]
        public Vector2Int[] Cells;

        [Tooltip("Số xô đầy cần để vỡ/tan (đá: 0).")]
        [Min(0)] public int Counter;
    }

    /// <summary>Một giỏ cá đổ trong LevelData; thứ tự trong danh sách = thứ tự vào tàu.</summary>
    [Serializable]
    public struct BasketSpec
    {
        public FishColor Color;
        [Min(1)] public int Count;

        [Tooltip("Giỏ 'sea': không có xô riêng, phải thả ra biển.")]
        public bool SeaOnly;
    }

    /// <summary>Một ô mục tiêu (GAME_DESIGN luật 13): ô nước phải được thả cá đúng màu từ giỏ.</summary>
    [Serializable]
    public struct TargetSpec
    {
        [Tooltip("Ô (toạ độ màn, 0,0 = góc dưới trái bản đồ); phải là ô nước.")]
        public Vector2Int Cell;

        public FishColor Color;

        public TargetSpec(Vector2Int cell, FishColor color)
        {
            Cell = cell;
            Color = color;
        }
    }

    /// <summary>Một xô trong danh sách xô cố định của màn.</summary>
    [Serializable]
    public struct BucketSpec
    {
        public FishColor Color;
        [Min(1)] public int Capacity;

        public BucketSpec(FishColor color, int capacity)
        {
            Color = color;
            Capacity = capacity;
        }
    }

    /// <summary>Thông số bộ sinh xô theo trạng thái — chỉ dùng để tạo danh sách xô (công cụ), không dùng lúc chơi.</summary>
    [Serializable]
    public struct BucketGenParams
    {
        public int Seed;
        [Min(1)] public int CapMin;
        [Min(1)] public int CapMax;
        [Min(0)] public int Slack;
        [Min(0)] public float Blind;
        [Min(0)] public int MaxDeficit;
        [Min(1)] public int Depth;
    }
}
