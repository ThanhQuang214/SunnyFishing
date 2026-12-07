using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Phiên chơi: sinh màn/tàu, nhận chạm, hoàn tác, sao, thắng/thua. Hàm public cho Button.</summary>
    public class LevelSession : MonoBehaviour
    {
        [Header("Màn")]
        [SerializeField] private LevelCatalog _catalog;
        [Tooltip("Thử một màn lẻ (Sandbox). Có giá trị thì bỏ qua catalog lúc bắt đầu.")]
        [SerializeField] private LevelData _startLevel;
        [Tooltip("Prefab màn chung (LV_Base): Board, Current, BucketSpawner, Fish/, Obstacles/, Baskets/, Frame.")]
        [SerializeField] private GameObject _levelTemplate;
        [Tooltip("Bảng màu cá + prefab vật cản/giỏ để dựng màn từ LevelData.")]
        [SerializeField] private LevelKit _kit;
        [Tooltip("Tiến độ: mở game vào màn đầu tiên chưa qua. Trống = màn 0.")]
        [SerializeField] private ProgressStore _progress;
        [SerializeField] private Transform _levelRoot;
        [SerializeField] private Transform _boatRoot;
        [SerializeField] private GameConfig _config;
        [Tooltip("Khoảng cách từ mép trên lưới tới tàu (m).")]
        [SerializeField, Min(0f)] private float _boatGap = 1.5f;

        [Header("Booster (thứ tự = nút trên khay)")]
        [SerializeField] private Booster[] _boosters = new Booster[0];
        [Tooltip("Xu, mạng (GAME_DESIGN luật 12): hết mạng thì không vào màn. Trống = không giới hạn.")]
        [SerializeField] private Wallet _wallet;

        [Header("Sự kiện toàn cục")]
        [SerializeField] private GameEvent _levelStarted;
        [SerializeField] private GameEvent _levelWon;
        [SerializeField] private GameEvent _levelLost;

        private readonly List<PlayerAction> _actions = new List<PlayerAction>();
        private readonly UndoStack _undo = new UndoStack();
        private LevelLoader _loader;
        private LevelContext _ctx;
        private HintFinder _hints;
        private TurnResolver _turns;
        private MoveSearch _search;
        private LevelData _levelData;
        private Component _selected;
        private int _index;
        private int _undoLeft, _undoUsed;
        private int _activeBooster = -1;
        private bool _entered;

        public LevelContext Context => _ctx;
        /// <summary>Màn đang chơi; Index = −1 khi chơi LevelData lẻ (Play).</summary>
        public LevelData Level => _levelData;
        public int LevelIndex => _index;
        public GameConfig Config => _config;
        public int LevelCount => _catalog != null ? _catalog.Count : 0;
        public LevelData LevelAt(int index) => _catalog.Get(index);
        public LevelKit Kit => _kit;
        public HintFinder Hints => _hints;
        public MoveSearch Search => _search;
        public LevelStatus Status { get; private set; }
        public int Moves { get; private set; }
        public int UndoLeft => _undoLeft;
        public Component Selected => _selected;
        /// <summary>Booster đang chờ chạm mục tiêu; −1 = không.</summary>
        public int ActiveBooster => _activeBooster;
        public int BoosterCount => _boosters.Length;
        public Booster BoosterAt(int index) => _boosters[index];

        /// <summary>Cộng vào seed sinh xô ở lần sinh màn kế tiếp (bot test đảo seed).</summary>
        public int SeedOffset { get; set; }

        /// <summary>Hướng dẫn bắt buộc (TutorialGuide): lọc / đổi chạm thật (TapInput) — trả vật nhận chạm, null = bỏ chạm; null = tự do. Bot/test gọi OnTap(hit) không bị lọc.</summary>
        public Func<Component, Ray, Component> TapGate { get; set; }

        /// <summary>Trạng thái đổi sau mỗi nước / hoàn tác / sinh màn; UI và test nghe.</summary>
        public event Action Changed;

        /// <summary>Muốn vào màn khi hết mạng → UI mở bảng mua mạng.</summary>
        public event Action NeedLives;

        /// <summary>Vừa dùng booster `index` (Wallet trừ lượt).</summary>
        public event Action<int> BoosterUsed;

        public int Stars => _undoUsed <= _config.ThreeStarMaxUndo ? 3 : _undoUsed <= _config.TwoStarMaxUndo ? 2 : 1;

        private void Start()
        {
            Application.targetFrameRate = _config.TargetFrameRate;
            if (_startLevel != null) Spawn(_startLevel);
            else if (_catalog != null && _catalog.Count > 0) SpawnAt(_progress != null ? _progress.ResumeLevel(_catalog.Count) : 0);
        }

        public void Load(int index)
        {
            if (CanEnter()) SpawnAt(index);
        }

        private void SpawnAt(int index)
        {
            _index = index;
            Spawn(_catalog.Get(index));
        }

        [ContextMenu("Chơi lại")]
        public void Restart()
        {
            if (CanEnter()) Spawn(_levelData);
        }

        /// <summary>Chơi một LevelData bất kỳ (Level Editor chơi thử, công cụ tạo danh sách xô).</summary>
        public void Play(LevelData data)
        {
            _index = -1;
            Spawn(data);
        }

        [ContextMenu("Màn kế tiếp")]
        public void Next()
        {
            if (_catalog != null && _index + 1 < _catalog.Count) Load(_index + 1);
        }

        [ContextMenu("Hoàn tác")]
        public void Undo()
        {
            if (_undoLeft <= 0 || !_undo.CanUndo || Status == LevelStatus.Won) return;
            _undo.Pop();
            _ctx.Board.Refresh();
            _undoLeft--;
            _undoUsed++;
            _selected = null;
            _activeBooster = -1;
            Status = LevelStatus.Playing;
            Changed?.Invoke();
        }

        /// <summary>Dùng được booster `index` lúc này (thắng rồi thì không; thua vẫn dùng được để gỡ).</summary>
        public bool CanUseBooster(int index) =>
            _ctx != null && index >= 0 && index < _boosters.Length && Status != LevelStatus.Won && _boosters[index].HasTarget();

        /// <summary>Nút booster: chọn (chờ chạm mục tiêu) hoặc dùng ngay nếu không cần mục tiêu; bấm lại = huỷ.</summary>
        public void SelectBooster(int index)
        {
            if (_activeBooster == index)
            {
                CancelBooster();
                return;
            }
            if (!CanUseBooster(index)) return;
            _selected = null;
            if (!_boosters[index].NeedsTarget)
            {
                UseBooster(index, null, Vector2Int.zero);
                return;
            }
            _activeBooster = index;
            Changed?.Invoke();
        }

        public void CancelBooster()
        {
            if (_activeBooster < 0) return;
            _activeBooster = -1;
            Changed?.Invoke();
        }

        /// <summary>Gọi từ TapInput: kèm tia chạm để tìm ô trên mặt bàn (vật cản không có collider).</summary>
        public void OnTap(Component hit, Ray ray)
        {
            if (_ctx == null) return;
            if (TapGate != null && (hit = TapGate(hit, ray)) == null) return;
            if (_activeBooster < 0)
            {
                OnTap(hit);
                return;
            }
            int index = _activeBooster;
            var cell = _ctx.Board.CellUnder(ray);
            if (!_boosters[index].IsTarget(hit, cell)) return;
            _activeBooster = -1;
            UseBooster(index, hit, cell);
        }

        /// <summary>Gọi từ TapInput; `hit` null = chạm vào chỗ trống (bỏ chọn); chạm lại vật đang chọn cũng bỏ chọn.</summary>
        public void OnTap(Component hit)
        {
            if (_ctx == null || Status != LevelStatus.Playing) return;
            // Mở game lúc hết mạng: màn hiện ra nhưng chưa chơi được tới khi có mạng.
            if (!_entered && !(_entered = CanEnter())) return;
            if (TryBuildMove(hit, out var move))
            {
                Perform(move);
                return;
            }
            // Chạm lại đúng vật đang chọn = bỏ chọn.
            _selected = hit != null && hit == _selected ? null : SelectFrom(hit);
            Changed?.Invoke();
        }

        /// <summary>Thực hiện một nước (người chơi hoặc bot test).</summary>
        public void Perform(Move move)
        {
            _undo.Push(_ctx.Level, _ctx.Boat.gameObject);
            move.Action.Do(move);
            _selected = null;
            Moves++;
            SetStatus(_turns.EndMove());
        }

        /// <summary>Dùng booster lên một ô / vật (test, bot); kiểm điều kiện như khi người chơi chạm.</summary>
        public bool TryUseBooster(int index, Component hit, Vector2Int cell)
        {
            if (!CanUseBooster(index) || !_boosters[index].IsTarget(hit, cell)) return false;
            _activeBooster = -1;
            UseBooster(index, hit, cell);
            return true;
        }

        /// <summary>Booster ngoài khay (Tiếp tục khi thua — Wallet gọi): như một nước, chạy được cả khi đã thua.</summary>
        public bool UseSpecial(Booster booster)
        {
            if (_ctx == null || Status == LevelStatus.Won || !booster.HasTarget()) return false;
            ApplyBooster(booster, null, Vector2Int.zero);
            return true;
        }

        private void UseBooster(int index, Component hit, Vector2Int cell)
        {
            ApplyBooster(_boosters[index], hit, cell);
            BoosterUsed?.Invoke(index);
        }

        // Như một nước: chụp hoàn tác, đổi trạng thái, kết thúc nước (không trừ lượt nếu booster không tính lượt).
        private void ApplyBooster(Booster booster, Component hit, Vector2Int cell)
        {
            _undo.Push(_ctx.Level, _ctx.Boat.gameObject);
            booster.Apply(hit, cell);
            if (booster.CountsAsTurn) Moves++;
            SetStatus(_turns.EndMove(booster.CountsAsTurn));
        }

        private void Spawn(LevelData data)
        {
            _levelData = data;
            _loader ??= new LevelLoader(_levelRoot, _boatRoot, _boatGap, _levelTemplate, _kit);
            _ctx = _loader.Spawn(data, _actions, SeedOffset);
            if (_ctx == null) return;
            _hints = new HintFinder(_actions);
            _turns = new TurnResolver(_ctx, _hints);
            _search = new MoveSearch(_ctx, _hints, _turns);
            foreach (var b in _boosters) b.Init(_ctx);
            ResetCounters();
            _entered = CanEnter(false);
            if (_levelStarted != null) _levelStarted.Raise();
            SetStatus(_turns.Begin());
        }

        private void ResetCounters()
        {
            _undo.Clear();
            _undoLeft = _config.UndoCount;
            _undoUsed = 0;
            Moves = 0;
            _selected = null;
            _activeBooster = -1;
        }

        private bool CanEnter(bool ask = true)
        {
            if (_wallet == null || _wallet.HasLife) return true;
            if (ask) NeedLives?.Invoke();
            return false;
        }

        private bool TryBuildMove(Component hit, out Move move)
        {
            foreach (var a in _actions)
                if (a.TryBuild(hit, _selected, out move)) return true;
            move = default;
            return false;
        }

        private Component SelectFrom(Component hit)
        {
            foreach (var a in _actions)
                if (a.TrySelect(hit)) return hit;
            foreach (var a in _actions) a.Reject(hit);
            return null;
        }

        private void SetStatus(LevelStatus status)
        {
            Status = status;
            if (status != LevelStatus.Playing) Debug.Log($"Kết thúc màn: {status}, {Moves} nước, {Stars} sao", this);
            if (status == LevelStatus.Won && _levelWon != null) _levelWon.Raise();
            if (status == LevelStatus.Lost && _levelLost != null) _levelLost.Raise();
            Changed?.Invoke();
        }
    }
}
