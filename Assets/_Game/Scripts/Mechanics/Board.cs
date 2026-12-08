using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Lưới của màn: tra ô, cá thoát được không, đàn cá, báo sự kiện cho mọi BoardItem. Chỉ gọi hàm của lớp cha.</summary>
    public class Board : MonoBehaviour
    {
        private static readonly List<BoardItem> Empty = new List<BoardItem>();

        private readonly List<BoardItem> _items = new List<BoardItem>();
        private readonly List<Fish> _fish = new List<Fish>();
        private readonly Dictionary<Vector2Int, List<BoardItem>> _map = new Dictionary<Vector2Int, List<BoardItem>>();
        private readonly Dictionary<Vector2Int, Fish> _fishMap = new Dictionary<Vector2Int, Fish>();
        private RectInt _bounds;

        public IReadOnlyList<Fish> Fish => _fish;
        public IReadOnlyList<BoardItem> Items => _items;
        public RectInt Bounds => _bounds;

        /// <summary>Đã gom vật và tính Bounds (FrameBuilder dựng khung theo Bounds).</summary>
        public event System.Action Initialized;

        /// <summary>Gom mọi BoardItem trong màn (kể cả cá còn trong giỏ). Gọi sau khi giỏ tạo cá.</summary>
        public void Init()
        {
            GetComponentsInChildren(true, _items);
            GetComponentsInChildren(true, _fish);
            foreach (var item in _items) item.Bind(this);
            ComputeBounds();
            Refresh();
            Initialized?.Invoke();
        }

        /// <summary>Dựng lại bảng tra ô. Gọi sau khi vật được đặt lên bàn hoặc hoàn tác.</summary>
        public void Refresh()
        {
            _map.Clear();
            _fishMap.Clear();
            foreach (var item in _items) AddToMap(item);
            foreach (var f in _fish)
                if (f.OnBoard) _fishMap[f.Origin] = f;
        }

        public Vector2Int CellOf(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            return new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));
        }

        /// <summary>Ô trên mặt bàn dưới tia chạm (booster chọn vật cản không có collider).</summary>
        public Vector2Int CellUnder(Ray ray)
        {
            var plane = new Plane(transform.up, transform.position);
            return plane.Raycast(ray, out float d) ? CellOf(ray.GetPoint(d)) : new Vector2Int(int.MinValue, int.MinValue);
        }

        /// <summary>Chạm trượt collider (khe giữa ô, mép ô nghiêng theo góc camera): cá gần điểm chạm nhất, cách mép ô ≤ `reach` ô.
        /// Ô đang có vật khác cá (đá, băng…) thì không chọn cá lân cận — giữ nguyên hành vi chạm vật cản.</summary>
        public Fish NearestFish(Ray ray, float reach)
        {
            var plane = new Plane(transform.up, transform.position);
            if (!plane.Raycast(ray, out float d)) return null;
            var p = transform.InverseTransformPoint(ray.GetPoint(d));
            var centre = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));
            if (!InBounds(centre) || (FishAt(centre) == null && !IsFree(centre))) return null;
            Fish best = null;
            float bestDist = reach * reach;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var cell = centre + new Vector2Int(dx, dy);
                    var fish = FishAt(cell);
                    if (fish == null) continue;
                    // Khoảng cách từ điểm chạm tới mép ô vuông (0 nếu nằm trong ô), hoà thì lấy ô gần tâm hơn.
                    float ex = Mathf.Max(Mathf.Abs(p.x - cell.x) - 0.5f, 0f), ez = Mathf.Max(Mathf.Abs(p.z - cell.y) - 0.5f, 0f);
                    float dist = ex * ex + ez * ez + 1e-4f * (cell - centre).sqrMagnitude;
                    if (dist <= bestDist) (best, bestDist) = (fish, dist);
                }
            return best;
        }

        public Vector3 WorldOf(Vector2Int cell) => transform.TransformPoint(new Vector3(cell.x, 0f, cell.y));

        public bool InBounds(Vector2Int cell) => _bounds.Contains(cell);

        public IReadOnlyList<BoardItem> ItemsAt(Vector2Int cell) =>
            _map.TryGetValue(cell, out var list) ? list : Empty;

        public Fish FishAt(Vector2Int cell) =>
            _fishMap.TryGetValue(cell, out var f) && f.OnBoard ? f : null;

        /// <summary>Ô không có vật chặn đang trên bàn (bỏ qua các vật trong `ignore`).</summary>
        public bool IsFree(Vector2Int cell, HashSet<BoardItem> ignore = null)
        {
            foreach (var item in ItemsAt(cell))
            {
                if (!item.OnBoard || !item.BlocksCell) continue;
                if (ignore == null || !ignore.Contains(item)) return false;
            }
            return true;
        }

        /// <summary>Cá màu `color` thả từ giỏ vào ô: −1 không được (ô bị chặn / vùng cấm), 0 được, 1 ưu tiên.</summary>
        public int DropRank(Vector2Int cell, FishColor color)
        {
            if (!IsFree(cell)) return -1;
            int rank = 0;
            foreach (var item in ItemsAt(cell))
            {
                if (!item.OnBoard) continue;
                int r = item.DropRank(color);
                if (r < 0) return -1;
                rank = Mathf.Max(rank, r);
            }
            return rank;
        }

        /// <summary>Đặt cá từ giỏ xuống ô và báo các vật trên ô đó (ô mục tiêu sáng). Gọi Refresh sau cùng.</summary>
        public void Drop(Fish fish, Vector2Int cell)
        {
            fish.PlaceAt(cell, this);
            foreach (var item in ItemsAt(cell))
                if (item.OnBoard && item != fish) item.OnFishDropped(fish);
        }

        public bool AnyGoalPending()
        {
            foreach (var item in _items)
                if (item.GoalPending) return true;
            return false;
        }

        public bool IsLocked(Fish fish)
        {
            foreach (var item in ItemsAt(fish.Origin))
                if (item.OnBoard && item.LocksFish(fish)) return true;
            return false;
        }

        /// <summary>Cá thoát được theo hướng `dir`: không bị khoá, mọi ô phía trước cùng hàng tới mép lưới đều trống (cá khác, vật cản đều chặn; chỉ vật trong `ignore` — cá cùng lượt chạm — không chặn).</summary>
        public bool CanExit(Fish fish, Vector2Int dir, HashSet<BoardItem> ignore = null)
        {
            if (!fish.OnBoard || !fish.CanTake() || IsLocked(fish)) return false;
            return IsFree(fish.Origin + dir, ignore) && IsPathClear(fish.Origin, dir, ignore);
        }

        private bool IsPathClear(Vector2Int from, Vector2Int dir, HashSet<BoardItem> ignore)
        {
            for (var cell = from + dir; InBounds(cell); cell += dir)
                if (BlocksPathAt(cell, ignore)) return false;
            return true;
        }

        private bool BlocksPathAt(Vector2Int cell, HashSet<BoardItem> ignore)
        {
            foreach (var item in ItemsAt(cell))
                if (item.OnBoard && (item.BlocksCell || item.BlocksPath) && (ignore == null || !ignore.Contains(item))) return true;
            return false;
        }

        /// <summary>Đàn cá cùng màu liền nhau (4 hướng), không tính cá bị khoá.</summary>
        public List<Fish> GetSchool(Fish start)
        {
            var school = new List<Fish>();
            if (!start.OnBoard || IsLocked(start)) return school;
            var seen = new HashSet<Fish> { start };
            var queue = new Queue<Fish>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var f = queue.Dequeue();
                school.Add(f);
                EnqueueNeighbours(f, seen, queue);
            }
            return school;
        }

        public int CountFishOnBoard()
        {
            int n = 0;
            foreach (var f in _fish)
                if (f.OnBoard) n++;
            return n;
        }

        /// <summary>Báo mọi vật trên bàn một xô vừa đầy.</summary>
        public void NotifyBucketFilled()
        {
            foreach (var item in _items)
                if (item.OnBoard) item.OnBucketFilled();
        }

        /// <summary>Lưới an toàn: giảm mọi bộ đếm 1 nếu còn vật có bộ đếm. Trả về có làm gì không.</summary>
        public bool WeakenAll()
        {
            bool any = false;
            foreach (var item in _items)
                any |= item.HasCounter;
            if (any) NotifyBucketFilled();
            return any;
        }

        private void EnqueueNeighbours(Fish f, HashSet<Fish> seen, Queue<Fish> queue)
        {
            foreach (var d in Directions.Neighbours)
            {
                var n = FishAt(f.Origin + d);
                if (n == null || n.Color != f.Color || seen.Contains(n) || IsLocked(n)) continue;
                seen.Add(n);
                queue.Enqueue(n);
            }
        }

        private void AddToMap(BoardItem item)
        {
            if (!item.OnBoard) return;
            for (int i = 0; i < item.Cells.Length; i++)
            {
                var cell = item.Cell(i);
                if (!_map.TryGetValue(cell, out var list)) _map[cell] = list = new List<BoardItem>();
                list.Add(item);
            }
        }

        // Lưới = tranh (cá) + 1 ô nước viền, gộp thêm ô vật cản nếu nằm ngoài.
        private void ComputeBounds()
        {
            var min = new Vector2Int(int.MaxValue, int.MaxValue);
            var max = new Vector2Int(int.MinValue, int.MinValue);
            foreach (var f in _fish)
                if (f.OnBoard) Encapsulate(f, ref min, ref max);
            if (min.x > max.x) return;
            min -= Vector2Int.one;
            max += Vector2Int.one;
            foreach (var item in _items)
                if (item.OnBoard) Encapsulate(item, ref min, ref max);
            _bounds = new RectInt(min, max - min + Vector2Int.one);
        }

        private static void Encapsulate(BoardItem item, ref Vector2Int min, ref Vector2Int max)
        {
            for (int i = 0; i < item.Cells.Length; i++)
            {
                min = Vector2Int.Min(min, item.Cell(i));
                max = Vector2Int.Max(max, item.Cell(i));
            }
        }
    }
}
