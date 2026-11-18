using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Chụp trạng thái mọi IUndoable trong màn + tàu trước mỗi nước; hoàn tác thì nạp lại.</summary>
    public class UndoStack
    {
        private readonly Stack<List<Entry>> _snapshots = new Stack<List<Entry>>();
        private readonly List<IUndoable> _buffer = new List<IUndoable>();

        public bool CanUndo => _snapshots.Count > 0;

        public void Clear() => _snapshots.Clear();

        public void Push(GameObject level, GameObject boat)
        {
            var snapshot = new List<Entry>();
            Capture(level, snapshot);
            Capture(boat, snapshot);
            _snapshots.Push(snapshot);
        }

        public void Pop()
        {
            foreach (var e in _snapshots.Pop())
                e.Target.Load(e.State);
        }

        private void Capture(GameObject root, List<Entry> into)
        {
            root.GetComponentsInChildren(true, _buffer);
            foreach (var u in _buffer)
                into.Add(new Entry(u, u.Save()));
        }

        private readonly struct Entry
        {
            public readonly IUndoable Target;
            public readonly object State;

            public Entry(IUndoable target, object state)
            {
                Target = target;
                State = state;
            }
        }
    }
}
