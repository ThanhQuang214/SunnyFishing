using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Tiến độ người chơi, ghi JSON vào PlayerPrefs qua ProgressStore.</summary>
    [Serializable]
    public class SaveData
    {
        [Tooltip("Sao cao nhất theo chỉ số màn trong LevelCatalog; 0 = chưa qua.")]
        [SerializeField] private List<int> _stars = new List<int>();

        [Tooltip("Mã thẻ hướng dẫn đã xem (LevelData.Tutorials).")]
        [SerializeField] private List<string> _seenTutorials = new List<string>();

        public List<int> Stars => _stars;
        public List<string> SeenTutorials => _seenTutorials;
    }
}
