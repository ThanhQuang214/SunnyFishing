using UnityEngine;

namespace SunnyFishing.Tests
{
    internal static class TestScene
    {
        /// <summary>Thẻ hướng dẫn mở lúc vào màn dừng thời gian game: tắt cho test, đóng thẻ đã mở ở khung hình đầu.</summary>
        public static void SkipTutorials()
        {
            Object.FindObjectOfType<TutorialTrigger>(true).enabled = false;
            Object.FindObjectOfType<GuidePages>(true).GetComponent<PanelView>().Hide();
        }
    }
}
