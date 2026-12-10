using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Lớp cha của mọi thứ nằm trên lưới (cá, vật cản, vùng): ô chiếm, có/không trên bàn, hoàn tác vị trí.</summary>
    public abstract class BoardItem : MonoBehaviour, IUndoable
    {
        [Tooltip("Các ô chiếm, tính từ ô gốc (vị trí x, z nguyên của GameObject). Trải theo +x, +z.")]
        [SerializeField] private Vector2Int[] _cells = { Vector2Int.zero };

        private bool _onBoard = true;

        public Vector2Int[] Cells => _cells;
        public Vector2Int Origin { get; private set; }
        public bool OnBoard => _onBoard;

        /// <summary>Chặn ô (cá khác không thoát qua). Được hỏi khi Board kiểm ô phía trước.</summary>
        public virtual bool BlocksCell => true;

        /// <summary>Chặn cả hàng phía trước (cá ở sau không thoát qua dù cách xa). Được hỏi khi Board.CanExit quét tới mép lưới.</summary>
        public virtual bool BlocksPath => false;

        /// <summary>Có bộ đếm còn giảm được. Được hỏi khi lưới an toàn muốn làm yếu vật cản.</summary>
        public virtual bool HasCounter => false;

        /// <summary>Số xô đầy còn cần để vật này rời bàn (0 = không cản trở lâu dài). Bot/gợi ý dùng để chấm điểm.</summary>
        public virtual int CounterLeft => 0;

        /// <summary>Khoá cá nằm cùng ô (không lấy được). Được hỏi trước khi cho cá thoát.</summary>
        public virtual bool LocksFish(Fish fish) => false;

        /// <summary>Gọi mỗi lần một xô đầy (và khi lưới an toàn làm yếu vật cản).</summary>
        public virtual void OnBucketFilled() { }

        /// <summary>Cá màu `color` thả từ giỏ rơi vào ô này được không: −1 cấm, 0 được, 1 ưu tiên. Hỏi khi chọn ô thả ra biển.</summary>
        public virtual int DropRank(FishColor color) => 0;

        /// <summary>Gọi khi một cá từ giỏ vừa rơi vào ô của vật này.</summary>
        public virtual void OnFishDropped(Fish fish) { }

        /// <summary>Còn mục tiêu chưa xong (ô mục tiêu chưa sáng) → chưa thắng. Hỏi bởi FillTargets.</summary>
        public virtual bool GoalPending => false;

        public Vector2Int Cell(int i) => Origin + _cells[i];

        /// <summary>Đặt các ô chiếm (LevelBuilder dựng băng nhiều ô từ LevelData).</summary>
        public void SetCells(Vector2Int[] cells) => _cells = cells;

        /// <summary>Đọc ô gốc từ vị trí trong Board. Gọi khi Board khởi tạo.</summary>
        public void Bind(Board board) => Origin = board.CellOf(transform.position);

        /// <summary>Đặt lên ô (cá thả ra biển) và hiện lại.</summary>
        public void PlaceAt(Vector2Int cell, Board board)
        {
            Origin = cell;
            transform.position = board.WorldOf(cell);
            _onBoard = true;
            gameObject.SetActive(true);
        }

        /// <summary>Đánh dấu chưa nằm trên bàn (cá trong giỏ). Không phát sự kiện.</summary>
        public void SetOffBoard()
        {
            _onBoard = false;
            gameObject.SetActive(false);
        }

        /// <summary>Rời bàn ngay (trạng thái); View tự ẩn hình khi xong animation.</summary>
        protected void Leave() => _onBoard = false;

        public virtual object Save() => new ItemState(_onBoard, Origin, transform.position);

        public virtual void Load(object state)
        {
            var s = (ItemState)state;
            _onBoard = s.OnBoard;
            Origin = s.Origin;
            transform.position = s.Position;
            gameObject.SetActive(s.OnBoard);
        }

        protected readonly struct ItemState
        {
            public readonly bool OnBoard;
            public readonly Vector2Int Origin;
            public readonly Vector3 Position;

            public ItemState(bool onBoard, Vector2Int origin, Vector3 position)
            {
                OnBoard = onBoard;
                Origin = origin;
                Position = position;
            }
        }
    }
}
