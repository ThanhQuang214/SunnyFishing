using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chỗ bước hướng dẫn chỉ vào.</summary>
    public enum TutorialPoint
    {
        /// <summary>Nước tốt nhất lúc này (HintFinder.TryBest): vật cần chạm đầu tiên.</summary>
        Move,
        Boat,
        WaitArea,
        /// <summary>Một cá trong đàn không con nào ra được, gần mép thoát nhất (vật chặn trước mặt nó nằm trong vòng sáng).</summary>
        Blocked,
        /// <summary>Vật cản loại TutorialStep.Kind đầu tiên trong LevelData còn trên bàn.</summary>
        Obstacle,
        /// <summary>Chip "Đổi hướng sau N bước" trên HUD.</summary>
        TurnChip,
        /// <summary>Xô trên tàu sẽ nhận cá của nước tốt nhất (cùng nước với Move).</summary>
        MoveBucket,
        /// <summary>Vật chọn trước của nước chạm 2 lần (giỏ, xô mục tiêu); ưu tiên nước đổ vào xô.</summary>
        PourSource,
        /// <summary>Chỗ đổ của nước chạm 2 lần (đang chọn thì của vật đang chọn); ưu tiên xô hơn đàn ngoài biển.</summary>
        PourTarget,
        /// <summary>Xô ở chỗ đầu tàu (màn ô mục tiêu: xô mục tiêu).</summary>
        FirstSlotBucket,
        /// <summary>Đàn chạm được cùng màu xô đầu tàu.</summary>
        FirstSlotSchool,
        /// <summary>Đàn nhận cá thả ra biển của nước chạm 2 lần (giỏ đang chọn → đàn cùng màu).</summary>
        PourSea,
    }

    /// <summary>Lỗ sáng phụ của bước bắt buộc: chỉ để nhìn (không bàn tay, chạm vào không đổi thành chạm vật chính).</summary>
    [Serializable]
    public struct TutorialSpot
    {
        public TutorialPoint Point;
        [Tooltip("Point = Obstacle: loại vật cản.")]
        public ObstacleKind Kind;
        [Tooltip("Cỡ lỗ (px canvas): rộng × cao, khác nhau thì lỗ bầu dục (chip lượt).")]
        public Vector2 Size;
        [Tooltip("Chạm được như vật chính (người chơi tự chọn giữa các lỗ, vd. xô hay đàn thả biển). Tắt = chỉ để nhìn.")]
        public bool Tappable;
    }

    /// <summary>Điều kiện qua bước.</summary>
    public enum TutorialUntil
    {
        /// <summary>Đi một nước.</summary>
        Move,
        Event,
        Seconds,
        /// <summary>Chạm trúng vật được chỉ, có thành nước đi hay không (vd. chạm thử đàn bị chặn).</summary>
        Tap,
    }

    /// <summary>Bong bóng nằm phía nào của vật. Auto: vật ở nửa dưới màn hình → phía trên, ngược lại phía dưới.</summary>
    public enum TutorialSide
    {
        Auto,
        Above,
        Below,
        Right,
        /// <summary>Ngoài khung bàn, ngang vật: ngay dưới mép dưới (đuôi chỉ lên); không đủ chỗ trên khay booster thì lên vùng
        /// trống dưới tên màn. Bước gợi ý không che cá.</summary>
        OutsideBoard,
    }

    /// <summary>Một bước hướng dẫn tương tác (GAME_DESIGN luật 15).</summary>
    [Serializable]
    public class TutorialStep
    {
        [SerializeField] private TutorialPoint _point;
        [Tooltip("Point = Obstacle: loại vật cản.")]
        [SerializeField] private ObstacleKind _kind;
        [Tooltip("Bong bóng chữ, một dòng. Trống = không hiện bong bóng.")]
        [SerializeField] private string _text = "";
        [Tooltip("Phía đặt bong bóng (đừng che vật người chơi cần nhìn).")]
        [SerializeField] private TutorialSide _side;
        [Tooltip("Bắt buộc: lớp tối + bàn tay, chỉ chạm đúng vật được chỉ. Tắt = chỉ bong bóng, chơi tự do.")]
        [SerializeField] private bool _gate;
        [SerializeField] private TutorialUntil _until;
        [Tooltip("Until = Event: kênh sự kiện để qua bước (TutorialGuide phải có GameEventListener nghe kênh này).")]
        [SerializeField] private GameEvent _event;
        [Tooltip("Until = Seconds: thời gian hiện. Until = Event: hết giờ thì tự qua (0 = chờ mãi).")]
        [SerializeField, Min(0f)] private float _seconds;
        [Tooltip("Bán kính lỗ sáng quanh vật (px canvas 1080×1920).")]
        [SerializeField, Min(10f)] private float _radius = 140f;
        [Tooltip("Bước bắt buộc: lỗ sáng phụ (vd. xô cùng màu, thùng gỗ, chip lượt).")]
        [SerializeField] private TutorialSpot[] _also = new TutorialSpot[0];

        public TutorialPoint Point => _point;
        public ObstacleKind Kind => _kind;
        public string Text => _text;
        public TutorialSide Side => _side;
        public bool Gate => _gate;
        public TutorialUntil Until => _until;
        /// <summary>Bước chờ người chơi chạm → hiện bàn tay.</summary>
        public bool WaitsForTap => _until == TutorialUntil.Move || _until == TutorialUntil.Tap;
        public GameEvent Event => _event;
        public float Seconds => _seconds;
        public float Radius => _radius;
        public IReadOnlyList<TutorialSpot> Also => _also;
    }

    /// <summary>Kịch bản hướng dẫn tương tác của một mã thẻ (LevelData.Tutorials): có kịch bản thì dẫn thay popup.</summary>
    [CreateAssetMenu(menuName = "SunnyFishing/Tutorial Script", fileName = "TS_New")]
    public class TutorialScript : ScriptableObject
    {
        [Tooltip("Mã thẻ, trùng mã trong LevelData.Tutorials và GuidePages.")]
        [SerializeField] private string _id = "";
        [SerializeField] private TutorialStep[] _steps = new TutorialStep[0];

        public string Id => _id;
        public IReadOnlyList<TutorialStep> Steps => _steps;
    }
}
