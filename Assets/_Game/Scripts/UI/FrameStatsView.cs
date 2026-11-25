using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chỉ trong Development Build: góc trên trái hiện fps + thời gian CPU (luồng chính / render) và GPU mỗi khung hình
    /// (FrameTimingManager, cần Player Settings ▸ Frame Timing Stats) để biết máy nghẽn ở CPU hay GPU khi đo trên điện thoại.</summary>
    public class FrameStatsView : MonoBehaviour
    {
        [Tooltip("Số khung hình lấy trung bình.")]
        [SerializeField, Range(1, 120)] private int _window = 30;

        private readonly FrameTiming[] _timings = new FrameTiming[1];
        private string _text = "";
        private float _cpuMain, _cpuRender, _gpu, _dt;
        private int _frames;
        private GUIStyle _style;

        private void Awake()
        {
            if (!Debug.isDebugBuild) enabled = false;
        }

        private void Update()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _timings) > 0)
            {
                _cpuMain += (float)_timings[0].cpuMainThreadFrameTime;
                _cpuRender += (float)_timings[0].cpuRenderThreadFrameTime;
                _gpu += (float)_timings[0].gpuFrameTime;
            }
            _dt += Time.unscaledDeltaTime;
            if (++_frames < _window) return;
            _text = $"{_frames / _dt:0} fps   CPU {_cpuMain / _frames:0.0} / render {_cpuRender / _frames:0.0}   GPU {_gpu / _frames:0.0} ms";
            _cpuMain = _cpuRender = _gpu = _dt = 0f;
            _frames = 0;
        }

        private void OnGUI()
        {
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 50, normal = { textColor = Color.black } };
            var safe = Screen.safeArea;   // tránh tai thỏ: GUI tính từ trên xuống, safeArea tính từ dưới lên
            GUI.Label(new Rect(safe.x + 20, Screen.height - safe.yMax + 20, Screen.width, Screen.height / 20f), _text, _style);
        }
    }
}
