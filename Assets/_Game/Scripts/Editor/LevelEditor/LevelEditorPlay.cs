using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SunnyFishing.Editor
{
    /// <summary>Việc của Level Editor cần Play Mode (chơi thử, tìm seed / kiểm danh sách xô). Chưa ở Play Mode thì ghi việc
    /// vào SessionState (giữ qua lần nạp lại script khi vào Play), bật Play, đợi LevelSession mở màn đầu xong rồi mới làm.</summary>
    [InitializeOnLoad]
    public static class LevelEditorPlay
    {
        public const string MainScene = "Assets/_Game/Scenes/Main.unity";
        private const string Key = "SunnyFishing.LevelEditor.Pending";
        // LevelSession.Start mở màn 0 ở khung đầu → đợi qua vài khung rồi mới mở màn cần thử.
        private const int WaitFrames = 3;

        public enum Job { Play, Search, Verify }

        private static int _runAtFrame = -1;

        static LevelEditorPlay() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        /// <summary>Làm `job` với màn `data`; Search dùng `seedFrom`, `count`.</summary>
        public static void Run(LevelData data, Job job, int seedFrom = 0, int count = 0)
        {
            string pending = $"{job}|{AssetDatabase.GetAssetPath(data)}|{seedFrom}|{count}";
            if (EditorApplication.isPlaying)
            {
                Execute(pending);
                return;
            }
            if (!EnsureMainScene()) return;
            SessionState.SetString(Key, pending);
            EditorApplication.isPlaying = true;
        }

        private static bool EnsureMainScene()
        {
            if (EditorSceneManager.GetActiveScene().path == MainScene) return true;
            if (!EditorUtility.DisplayDialog("Level Editor", "Cần scene Main để chơi màn. Mở scene Main?", "Mở", "Huỷ")) return false;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(MainScene);
            return true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || string.IsNullOrEmpty(SessionState.GetString(Key, ""))) return;
            _runAtFrame = Time.frameCount + WaitFrames;
            EditorApplication.update += WaitThenRun;
        }

        private static void WaitThenRun()
        {
            if (!EditorApplication.isPlaying) EditorApplication.update -= WaitThenRun;
            if (!EditorApplication.isPlaying || Time.frameCount < _runAtFrame) return;
            EditorApplication.update -= WaitThenRun;
            string pending = SessionState.GetString(Key, "");
            SessionState.EraseString(Key);
            Execute(pending);
        }

        private static void Execute(string pending)
        {
            var parts = pending.Split('|');
            var data = parts.Length == 4 ? AssetDatabase.LoadAssetAtPath<LevelData>(parts[1]) : null;
            var session = BucketListTool.FindSession();
            if (data == null || session == null)
            {
                Debug.LogError("Level Editor: không mở được màn để chơi (cần scene Main có LevelSession).");
                return;
            }
            var job = (Job)System.Enum.Parse(typeof(Job), parts[0]);
            if (job == Job.Play) session.Play(data);
            if (job == Job.Search) BucketListTool.Search(data, int.Parse(parts[2]), int.Parse(parts[3]));
            if (job == Job.Verify) BucketListTool.Verify(data);
        }
    }
}
