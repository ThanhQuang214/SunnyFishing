using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Ô đợi cá trên tàu (GAME_DESIGN luật 16): mỗi ô giữ cá của một màu theo thứ tự vào; cá tự lên xô cùng màu khi có chỗ.
    /// Số ô và sức chứa do LevelData (LevelLoader gọi Init). Hoàn tác qua Save/Load như Boat.</summary>
    public class FishQueue : MonoBehaviour, IUndoable
    {
        // Prefab tàu chỉ có 4 vị trí ô đợi (màn tối đa 3 + 1 ô từ Tiếp tục).
        public const int MaxSlots = 4;

        private sealed class Slot
        {
            public FishColor Color;
            public readonly List<Fish> Fish = new List<Fish>();
        }

        private sealed class State
        {
            public int Count, Capacity;
            public FishColor[] Colors = new FishColor[MaxSlots];
            public List<Fish>[] Fish = new List<Fish>[MaxSlots];
        }

        [Tooltip("Điểm cá bay tới của từng ô đợi (WaitArea/Wait_i/Point).")]
        [SerializeField] private Transform[] _points = new Transform[0];

        private readonly Slot[] _slots = new Slot[MaxSlots];
        private int _count;
        private int _capacity = 10;

        public int SlotCount => _count;
        public int Capacity => _capacity;

        /// <summary>Ô đợi đổi (cá vào / lên xô / thêm ô / hoàn tác); View cập nhật.</summary>
        public event Action Changed;

        /// <summary>Đặt lại cả hàng đợi (mở màn / hoàn tác): View đặt hình ngay, không diễn.</summary>
        public event Action Loaded;

        public Transform PointOf(int slot) => slot >= 0 && slot < _points.Length ? _points[slot] : null;

        public FishColor ColorOf(int slot) => _slots[slot].Color;
        public IReadOnlyList<Fish> FishIn(int slot) => _slots[slot].Fish;

        public int FishCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _count; i++) n += _slots[i].Fish.Count;
                return n;
            }
        }

        public bool IsEmpty => FishCount == 0;

        private void Awake()
        {
            for (int i = 0; i < MaxSlots; i++) _slots[i] = new Slot();
        }

        /// <summary>Đặt số ô và sức chứa khi sinh màn.</summary>
        public void Init(int slots, int capacity)
        {
            _count = Mathf.Clamp(slots, 1, MaxSlots);
            _capacity = Mathf.Max(1, capacity);
            foreach (var s in _slots) Clear(s);
            Loaded?.Invoke();
            Changed?.Invoke();
        }

        /// <summary>Chỗ còn của MỘT ô sẽ nhận cá màu `color`: ô đang giữ màu đó còn chỗ (số nhỏ trước), không thì ô trống đầu tiên.
        /// Trùng đúng ô mà Add() lấp đầu tiên; một lần chạm không bao giờ chia ra hai ô.</summary>
        public int SlotRoom(FishColor color)
        {
            for (int i = 0; i < _count; i++)
                if (_slots[i].Fish.Count > 0 && _slots[i].Color == color && _slots[i].Fish.Count < _capacity)
                    return _capacity - _slots[i].Fish.Count;
            for (int i = 0; i < _count; i++)
                if (_slots[i].Fish.Count == 0) return _capacity;
            return 0;
        }

        /// <summary>Có ô cho màu `color` đi qua: ô đang giữ màu đó hoặc ô trống (luật 2: mọi cá phải qua ô đợi).</summary>
        public bool HasSlotFor(FishColor color)
        {
            for (int i = 0; i < _count; i++)
                if (_slots[i].Fish.Count == 0 || _slots[i].Color == color) return true;
            return false;
        }

        /// <summary>Số cá một lần chạm được lấy (tối đa): 0 nếu không ô nào cho màu đi qua; có xô cùng màu còn chỗ → đúng chỗ xô (cá chỉ bay qua ô);
        /// không có xô → đúng chỗ còn của một ô đợi (SlotRoom).</summary>
        public int Room(Boat boat, FishColor color)
        {
            if (!HasSlotFor(color)) return 0;
            int boatSpace = boat.SpaceFor(color);
            return boatSpace > 0 ? boatSpace : SlotRoom(color);
        }

        /// <summary>Đoán: gửi cá màu `color` mà `overflow` con phải nằm đợi thì hàng đợi có kẹt không (bot dùng để tránh nước thua ngay).</summary>
        public bool WouldStick(Boat boat, FishColor color, int overflow)
        {
            if (overflow <= 0) return false;
            int empties = 0, sameRoom = 0;
            for (int i = 0; i < _count; i++)
            {
                if (_slots[i].Fish.Count == 0) empties++;
                else if (_slots[i].Color == color) sameRoom += Mathf.Max(0, _capacity - _slots[i].Fish.Count);
                else if (boat.SpaceFor(_slots[i].Color) > 0) return false;
            }
            return empties - (overflow > sameRoom ? 1 : 0) <= 0;
        }

        /// <summary>Đưa cá vừa lấy lên tàu: phần vừa chỗ xô lên xô ngay; phần dư (chỉ khi không có xô cùng màu) vào một ô đợi. Gọi với số cá ≤ Room.</summary>
        public void Send(Boat boat, List<Fish> fish, FishColor color)
        {
            int direct = Mathf.Min(fish.Count, boat.SpaceFor(color));
            if (direct > 0) DeliverPassing(boat, fish.GetRange(0, direct), color);
            Add(fish.GetRange(direct, fish.Count - direct), color);
            Flush(boat);
        }

        // Cá giao thẳng vẫn bay qua ô (luật 16): ô đang giữ màu đó, không thì ô trống đầu tiên, không thì bay thẳng.
        private void DeliverPassing(Boat boat, List<Fish> fish, FishColor color)
        {
            int via = PassSlot(color);
            foreach (var f in fish) f.Pass(this, via);
            boat.Deliver(fish, color);
        }

        private int PassSlot(FishColor color)
        {
            for (int i = 0; i < _count; i++)
                if (_slots[i].Fish.Count > 0 && _slots[i].Color == color) return i;
            for (int i = 0; i < _count; i++)
                if (_slots[i].Fish.Count == 0) return i;
            return -1;
        }

        /// <summary>Cho cá vào ô cùng màu (số nhỏ trước) tới khi đầy, rồi tối đa một ô trống. Cá rời bàn ngay.</summary>
        public void Add(List<Fish> fish, FishColor color)
        {
            int k = 0;
            for (int i = 0; i < _count && k < fish.Count; i++)
                if (_slots[i].Fish.Count > 0 && _slots[i].Color == color) k = Fill(i, fish, k, color);
            for (int i = 0; i < _count && k < fish.Count; i++)
                if (_slots[i].Fish.Count == 0) { k = Fill(i, fish, k, color); break; }
            if (fish.Count > 0) Changed?.Invoke();
        }

        /// <summary>Cá trong ô lên xô cùng màu còn chỗ (ô số nhỏ trước, cá vào trước lên trước). True nếu có cá di chuyển.</summary>
        public bool Flush(Boat boat)
        {
            bool moved = false;
            for (int i = 0; i < _count; i++) moved |= FlushSlot(_slots[i], boat);
            if (moved) Changed?.Invoke();
            return moved;
        }

        /// <summary>Mọi ô đều có cá và không ô nào có xô cùng màu còn chỗ: thêm cá cũng không đi được (thua nếu không còn nước khác).</summary>
        public bool IsStuck(Boat boat)
        {
            for (int i = 0; i < _count; i++)
                if (_slots[i].Fish.Count == 0 || boat.SpaceFor(_slots[i].Color) > 0) return false;
            return true;
        }

        /// <summary>Thêm một ô (Tiếp tục); false khi đã đủ MaxSlots.</summary>
        public bool TryAddSlot()
        {
            if (_count >= MaxSlots) return false;
            _count++;
            Changed?.Invoke();
            return true;
        }

        public object Save()
        {
            var s = new State { Count = _count, Capacity = _capacity };
            for (int i = 0; i < MaxSlots; i++)
            {
                s.Colors[i] = _slots[i].Color;
                s.Fish[i] = new List<Fish>(_slots[i].Fish);
            }
            return s;
        }

        public void Load(object state)
        {
            var s = (State)state;
            _count = s.Count;
            _capacity = s.Capacity;
            for (int i = 0; i < MaxSlots; i++)
            {
                _slots[i].Color = s.Colors[i];
                _slots[i].Fish.Clear();
                _slots[i].Fish.AddRange(s.Fish[i]);
                foreach (var f in s.Fish[i]) f.Rest(this, i);
            }
            Loaded?.Invoke();
            Changed?.Invoke();
        }

        private int Fill(int index, List<Fish> fish, int from, FishColor color)
        {
            var slot = _slots[index];
            slot.Color = color;
            int n = Mathf.Min(_capacity - slot.Fish.Count, fish.Count - from);
            for (int j = 0; j < n; j++)
            {
                slot.Fish.Add(fish[from + j]);
                fish[from + j].Wait(this, index);
            }
            return from + n;
        }

        private static bool FlushSlot(Slot slot, Boat boat)
        {
            int n = slot.Fish.Count > 0 ? Mathf.Min(boat.SpaceFor(slot.Color), slot.Fish.Count) : 0;
            if (n <= 0) return false;
            var leaving = slot.Fish.GetRange(0, n);
            var color = slot.Color;
            slot.Fish.RemoveRange(0, n);
            if (slot.Fish.Count == 0) slot.Color = null;
            boat.Deliver(leaving, color);
            return true;
        }

        private static void Clear(Slot slot)
        {
            slot.Color = null;
            slot.Fish.Clear();
        }
    }
}
