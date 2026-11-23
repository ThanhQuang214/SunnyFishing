# Sunny Fishing — Kiến trúc Unity

Unity 2022.3.62f · URP 14 · Blender 5.1+ · Claude Code + Unity MCP (AI Game Developer) + Blender MCP + graphify.
Luật chơi, màn, hình ảnh: [`GAME_DESIGN.md`](GAME_DESIGN.md). Lộ trình: [`ROADMAP.md`](ROADMAP.md).

---

## 1. Nguyên tắc

1. **Game nằm trong GameObject & Prefab.** Màn chơi, tàu, xô, cá, vật cản đều là prefab dựng trong Editor. Script chỉ là **component nhỏ** gắn lên chúng, mỗi component một việc.
2. **Inspector thay code.** Số liệu là field hoặc ScriptableObject. Phản hồi (âm thanh, hạt, animation, rung) nối bằng **UnityEvent** trong Inspector, không viết code gọi qua lại.
3. **Editor qua Unity MCP (AI Game Developer).** Claude tạo/sửa GameObject, prefab, variant, material, gán component và field qua MCP (`rql-query`/`rql-mutate`, `script-execute` khi cần; quy ước trong `CLAUDE.md`); không sửa YAML.
4. **Mở rộng bằng kế thừa.** *Loại* mới (cá đặc biệt, vật cản mới) = **class con** của lớp cha có sẵn + **prefab gốc** mới. *Biến thể* (màu, kích thước, số liệu) = **Prefab Variant**, không code. Luật đi qua hàm ảo của lớp cha; `Board` không bao giờ kiểm tra kiểu cụ thể.
5. **Trạng thái đổi ngay, animation chạy sau.** Chạm → component cập nhật trạng thái tức thì, cá bay bằng coroutine riêng → người chơi chạm liên tục được.

| Việc | Dùng |
|---|---|
| Dựng màn | Prefab màn + kéo thả prefab cá/vật cản, Scene grid snapping 1 m (tuỳ chọn: Tile Palette + GameObject Brush của 2D Tilemap Extras) |
| Biến thể (màu cá, tàu 2 chỗ, giỏ biển) | **Prefab Variant** |
| Bật hiệu ứng khi có sự kiện | `GameEventListener` + UnityEvent → `ParticleSystem.Play`, `Animator.SetTrigger`, `RandomSound.Play` |
| Chuyển động lặp, nảy, nhún | Animator + Animation Clip (clip sinh vật từ Blender) |
| Chuỗi thắng màn | Timeline + Signal |
| Đường bay hải âu | Splines + Spline Animate |
| Nước, cá, băng, cờ, cầu vồng | Shader Graph + Material Variant |
| Chọn đối tượng khi chạm | Collider + Layer + `Physics.Raycast` |
| Giao diện | **uGUI** (Canvas prefab, Button OnClick nối trong Inspector) + TextMeshPro |
| Camera vừa màn | `CameraFit` (View) trên Main Camera, gọi qua `GameEventListener` (`EV_LevelStarted`) — thay cho Cinemachine + Target Group (2026-11-20: canh theo khung bao renderer chính xác hơn hình cầu của Target Group với camera ortho nghiêng) |
| Khối tạm giai đoạn greybox | ProBuilder (qua MCP) |

---

## 2. Thiết lập (đã cài)

- Packages: URP 14 (Shader Graph), Input System, Cinemachine, Timeline, Splines, TextMeshPro, Test Framework, ProBuilder; tuỳ chọn 2D Tilemap Extras.
- Portrait · Linear · HDR tắt · MSAA 4× · Post-processing tắt · Force Text · Visible Meta Files · target 60 fps.
- **Không dùng API Unity 2023+/6:** `Awaitable`, Audio Random Container, UI Toolkit runtime binding, GPU Resident Drawer. C# 9, tránh `record`/`init`.

---

## 3. Thư mục

```
SunnyFishing/
├─ README.md · CLAUDE.md · .gitignore · .gitattributes · .graphifyignore
├─ Docs/            GAME_DESIGN.md · ARCHITECTURE.md · Reference/ (engine.js, levels.js — chỉ đọc)
├─ Blender/         Fish/Props/Boat/World.blend · _Imports/ (GLB Meshy) · _Previews/ · CLAUDE.md
└─ Assets/_Game/
   ├─ Art/          Models/ · Materials/ · Shaders/ · Textures/ · VFX/ · Animations/ · CLAUDE.md
   ├─ Audio/        Clips/ · MX_Main.mixer
   ├─ Config/       GameConfig · LevelCatalog · LevelKit · FishColors/ · Events/ · Presets/ (import, gắn Preset Manager)
   ├─ Levels/       LV_Base.prefab (prefab màn chung) · Data/LV_01_Heart.asset … (LevelData) · Pictures/ · CLAUDE.md
   ├─ Prefabs/      Board/ · Boat/ · Obstacles/ · World/ · UI/ · Systems/ · CLAUDE.md
   ├─ Scenes/       Main.unity · Sandbox/
   ├─ Scripts/      Mechanics/ · Views/ · Data/ · Events/ · UI/ · Editor/ · CLAUDE.md
   ├─ Timeline/     TL_Win.playable
   └─ Tests/        PlayMode/
```

Assembly: `SunnyFishing` (Scripts; tham chiếu Input System, TextMeshPro, Timeline, Splines, Cinemachine), `SunnyFishing.Editor` (Scripts/Editor, chỉ Editor — custom tool MCP) và `SunnyFishing.Tests` (Tests/PlayMode). Không chia nhỏ thêm khi chưa cần.

Preset (`Config/Presets/`): `PR_Model_Models` → `Art/Models/**` (scale 1, không camera/đèn/material, `bakeAxisConversion` tắt); `PR_Texture_Pictures` → `Levels/Pictures/**` (Sprite, Point, không nén, không mipmap, Read/Write).

---

## 4. Scene `Main.unity`

```
Main
├─ PF_Systems        LevelSession, TapInput, EventSystem (InputSystemUIInputModule), Audio/ (RandomSound + GameEventListener)
├─ Cameras           [CameraShake + GameEventListener: EV_BucketFilled → Shake(1), EV_ObstacleBroken → Shake(0.7)] Main Camera (ortho, X 47°, nền #42aefb, tắt post-processing) + CameraFit (_levelRoot/_boatRoot, lề 0.5, HUD 8% trên, nút 14% dưới, cỡ tối thiểu 14.5, bỏ qua renderer của hạt, _followers = World/Seagulls) + GameEventListener(EV_LevelStarted → CameraFit.Fit)
├─ World             Directional Light, Water (PF_Water, y −0.02; đáy biển vẽ luôn trong SG_Water), Seagulls (PF_Seagulls: CameraFit đặt về điểm mặt nước giữa màn hình mỗi lần Fit, scale = cỡ camera / 14.5), CurrentArrows nằm trong LV_Base
├─ BoatRoot          tàu của màn được sinh vào đây
├─ LevelRoot         prefab màn được sinh vào đây
├─ WinSequence       PlayableDirector (TL_Win, Hold) + SignalReceiver (SIG_ShowWinPanel lúc 3.8 s — giai đoạn 5 nối bảng thắng) + GameEventListener ×2 (EV_LevelWon → Play, EV_LevelStarted → Stop); CameraFit._followers nên luôn ở điểm mặt nước giữa màn hình
│                    Rainbow (PF_Rainbow ×1.15, local (0, 2.92, −11.33) = đáy cầu vồng ngang cạnh dưới khung, kéo về phía camera 4 m để nổi trên cá; tắt sẵn) · VFX_WinFish (local (0, 0, −3.4); tắt sẵn) · VFX_Confetti (local (0, 10, 4.4); tắt sẵn)
│                    TL_Win (7 s): Activation Rainbow 0–7 · Animation `A_Rainbow_Reveal` (material._Reveal 0→1 trong 1.4 s, từ 0.2 s) · Activation VFX_WinFish 0.4–3.8 · Activation VFX_Confetti 3.4–7 · Signal 3.8 s (= GameConfig.WinDelay). Hạt dùng Play On Awake nên bật là phát (Control track không điều khiển được hạt con của gốc không có hạt)
└─ PF_UI             Canvas: Hud, LevelSelect, Win, Lose, Tutorial
```

Đổi màn không đổi scene: `LevelSession` huỷ `LevelRoot`/`BoatRoot` cũ, sinh prefab mới.

---

## 5. Prefab

### 5.1 Màn = `LevelData` (asset dữ liệu) + prefab màn chung `LV_Base` (đổi 2026-11-20)

Mỗi màn là một asset `Levels/Data/LV_XX_Name.asset` (`LevelData`). Lúc chạy `LevelLoader` sinh `LV_Base`, `LevelBuilder` dựng nội dung từ `LevelData`, `FrameBuilder` dựng khung. Thêm màn = thêm một `LevelData` vào `Config/LevelCatalog`; không tạo prefab màn.

```
LV_Base (prefab chung)  Board · Current · CurrentView · BucketSpawner · ClearAllFish · TakeSchoolAction · PourBasketAction
├─ Fish/               LevelBuilder sinh FishColor.FishPrefab ở (x, 0, z) theo Rows
├─ Obstacles/          LevelBuilder sinh prefab thùng/đá theo cỡ (tra LevelKit), băng = PF_Ice + IceShape (Cells, nhân bản Visual/Block xen kẽ mesh A/B, số ở ô đầu)
├─ Baskets/            PF_Basket / PF_BasketSea theo danh sách giỏ — thứ tự = thứ tự vào tàu
├─ Zones/              (mở rộng)
└─ Frame [FrameBuilder] dựng khi Board.Initialized: **rộng tối thiểu 15 ô** (tâm cột góc cách nhau ≥ 15.15) để phao câu của tàu rơi trong khung; lưới ≤ 15 cột: cột góc W/E ở tâm ngang Board.Bounds ± 7.575, rộng hơn thì ôm sát lưới; cạnh S/N cách tâm ô ngoài cùng 0.575. Mỗi cạnh từ góc đi vào (lề 0.08): thanh 4 m xoay vòng kiểu (S: Rail4→Weed→Star, N từ phải: Weed→Star→Rail4, W từ trên: Star→Rail4→Weed, E từ dưới: Rail4→Weed→Star), phần lẻ bù thanh 1 m; Corner_SW/SE/NE/NW xoay 0/90/180/270; thanh S 180°, N 0°, W 270°, E 90°; 4 đồ trang trí (sao biển, phao) dưới cạnh S, ngẫu nhiên cố định theo cỡ lưới; M_Prop. Khớp 100% thanh/cột góc của 12 khung dựng tay cũ (đồ trang trí khác). Dựng xong: `Area` (mép trong khung) + event `Built`
└─ CurrentArrows      Quad M_CurrentArrows (SG_CurrentArrows, trong suốt), tắt sẵn; CurrentView đặt sát mép trong khung phía thoát (cách mép 0.05, rộng 0.8, chừa 0.6 hai đầu), cao 0.005 — dưới cá
```

| `LevelData` | Nội dung |
|---|---|
| Hiển thị | tên tranh, ảnh `PIC_*`, mã thẻ hướng dẫn |
| `Rows` | bản đồ chữ từ trên xuống, **gồm 1 ô nước viền**: `.` = nước, chữ cái = mã `FishColor`. Ô (x, z): x = cột, z = 0 ở hàng dưới cùng |
| `Obstacles` | `ObstacleSpec`: loại (Crate/Stone/Ice), ô gốc, cỡ (thùng/đá), các ô (băng), bộ đếm. Ô có thể nằm ngoài Rows (Board.Bounds gộp vào) |
| `Baskets` | `BasketSpec`: màu, số cá, chỉ ra biển |
| Luật | prefab tàu (`PF_Boat` / `PF_Boat_Small`), hướng hải lưu, số lượt mỗi lần xoay |
| `Buckets` | **danh sách xô cố định** (`BucketSpec` màu + sức chứa) theo thứ tự lên tàu, sau các giỏ. Trống → `BucketSpawner` dùng bộ sinh theo trạng thái (chỉ để công cụ ghi danh sách) |
| `Generator` | `BucketGenParams` (seed, cap, slack, blind, maxDeficit, depth) — chỉ cho công cụ tạo danh sách xô |

`LevelKit` (`Config/LevelKit.asset`): bảng màu (mọi `FishColor`), prefab thùng/đá mọi cỡ (cỡ đọc từ `Cells` của prefab), `PF_Ice` + mesh `SM_IceCell_B`, `PF_Basket`, `PF_BasketSea`. `PF_Systems/LevelSession`: `_catalog`, `_startLevel` (LevelData thử lẻ), `_levelTemplate` = `LV_Base`, `_kit`.
| `ClearAllFish` | (điều kiện thắng mặc định) |

### 5.2 Prefab chính

Mỗi **loại** có một prefab gốc; mỗi **biến thể** là Prefab Variant (tối đa 2 tầng variant). Phần hình dùng chung là **nested prefab** → sửa một chỗ, mọi loại cập nhật.

```
PF_FishVisual (nested: model SK_Fish [Root/Body/Tail + SK_Fish_Mesh SkinnedMeshRenderer]; Animator `AC_Fish` trên SK_Fish (lớp 0: Idle mặc định — FishView vào Idle ở thời điểm ngẫu nhiên để đàn không quẫy cùng nhịp; trigger `Swim`, `Fly` từ Any State; lớp 1 `IdleBoost` cộng (Additive) clip Unity `A_Fish_IdleBoost`: lấy đúng nhịp `Fish_Idle`, đuôi ×2.5, thân ×4, cả con nhấp nhô 3.5 cm + lắc ±4° — FishView cho chạy cùng thời điểm với Idle; Cull Update Transforms))
PF_Fish          [Fish]        → PF_Fish_R, PF_Fish_O … (chỉ đổi FishColor)
                 VFX (tắt sẵn, FishView bật khi bay) = VFX_Splash, VFX_Ripple (cao 0.03), VFX_Jet (cao 0.3), VFX_Trail (cao 0.33), VFX_Stars (cao 0.2) — prefab lồng từ `Art/VFX/`
PF_FishGolden    [GoldenFish]  → … (ví dụ loại mới sau này)

PF_Crate         [Crate, ObstacleView, Animator AC_Obstacle] → PF_Crate_1x2, _2x1, _1x3, _3x1, _2x2, _2x3, _3x2   (đổi Cells; = CRATE_SHAPES)
                 Visual = mảnh ghép: Cell_i_j (SM_Crate_Cell, ô (i,j) ở (i,0,j)) + Brace_i_j_S/W/N/E (SM_Crate_Brace, chỉ mặt ngoài; xoay Y 0/90/180/270); variant tắt thanh chéo mặt trong, thêm ô
                 VFX/ = VFX_CrateHit (cao 0.45) + VFX_CrateBreak (cao 0.4); ObstacleView kéo VFX/ về giữa vùng các ô, scale = số ô mỗi chiều (hạt Scaling Mode = Shape)
PF_Stone         [Stone]       → PF_Stone_1x2, _2x1, _1x3, _3x1   (= STONE_SHAPES; counter 0)
                 Visual = Rock_i_j (SM_Stone_A–D, gốc 1×1 dùng B) + Bridge_k (SM_Stone_Bridge ở giữa hai ô kề); mọi mảnh vật cản dùng M_Prop
PF_Ice           [Ice, ObstacleView, Animator AC_Obstacle] 1 ô; trong màn: override Cells + nhân bản Visual/Block cho từng ô phủ
                 Visual/Block* = SM_IceCell / SM_IceCell_B (xen kẽ, xoay 0/90/180/270 theo ô), gốc ngang mặt nước; material M_Ice (SG_Ice, trong suốt); Label cao 1.05
                 Visual/Block/VFX_IceSparkle (sao lấp lánh lặp, cao 0.8 — nhân bản theo Block nên đúng từng ô); VFX/ = VFX_IceHit + VFX_IceBreak như thùng

PF_Bucket        [Bucket, BucketView, Animator AC_Bucket] → PF_Basket [Basket] → PF_BasketSea (seaOnly + Visual/SeaIcon)   Visual: Shell · Inner (nước) · Band (màu cá)
PF_Boat          [Boat, BoatBucketsView (_rampPoint = PF_Ramp/QueueSlot_0, _ghostPrefab = PF_BucketGhost)] → PF_Boat_Small (xoá Slot_2, dời Slot_0/1)
                 PF_Ramp (lồng, local (−3.9, 0, −3.0), scale 0.55 — dưới bên trái tàu, giữa thân tàu và khung lưới; tàu nhỏ thừa kế) [QueueView]
                   Visual (×2.2) = SM_Ramp (M_Prop) · QueueSlot_0 (x +1.23, phía tàu = xô kế tiếp), QueueSlot_1 (x −1.23), cao 1.12 = PF_QueueItem
PF_BucketFish    [BucketFishView] lồng trong PF_Bucket/Visual (cao 0.445 = mặt nước Inner; PF_Basket override cao 0.405 ×0.88) và PF_BucketGhost/BucketLook: Swim_0..4 (Animator AC_BucketFish: A_BucketFish_Swim xoay Y 360° / 3.2 s; RandomAnimatorStart 0.7–1.3, Cull Completely) → Fish (SM_FishMini ×0.75 ở bán kính 0.07–0.26, quay theo chiều bơi; vật liệu = FishColor.Material). Số con hiện = cá đã ở trong xô (giỏ: cá còn lại), tối đa 5
PF_QueueItem     [QueueItemView] hình xô chờ, chỉ để xem (không Bucket, không collider): BucketLook (Visual của PF_Bucket) · BasketLook (Visual của PF_BasketSea, có SeaIcon) · Label
                 → PF_BucketGhost [BucketGhostView, Animator AC_BucketGhost] hình xô vừa rời tàu (cỡ xô thật): + VFX_Stars (×2.2, cao 1.2, lúc "Đầy!"), VFX_Pop (×1.6, cao 1.2, lúc POP); Label không ngắt dòng ("Đầy!")
                 Rock (local (0, 0.17, −5.70) = trục dọc đi qua hai phao câu; Animator AC_BoatRock: lớp cộng Bump (trigger `Bump`, A_BoatRock_Bump 0.7 s chòng chành — GameEventListener EV_BucketFilled trên gốc PF_Boat gọi) + A_BoatRock lặp 8 s, nghiêng quanh X ±1.7° + quanh Z ±0.35° → phao gần như đứng yên, thân tàu nhấp nhô) chứa:
                   Visual (×2.2, Animator AC_Boat: lớp Base A_Boat_Idle lặp 4 s + lớp cộng Bite A_Boat_Bite lặp 10 s — cần A chìm ở 3 s, cần B ở 7.2 s, Animation Event PlayVfx(0/1); AnimationEventVfx) = model SM_Boat [con SM_Boat_Flag (gốc ở cột cờ), SM_Boat_RodA/B (gốc ở chân cần, chỉ xoay Y; clip gật quanh X; phao ở đầu dây là một phần mesh cần)], M_Prop
                   Slot_0..2 (xô/giỏ và hình "Đầy!" gắn vào → lắc cùng boong; Boat tìm Slot_* ở mọi cấp con; PF_Boat_Small chỉ override x nên giữ nguyên)
                 VFX/ (không lắc): VFX_Wake (vòng sóng elip 17 × 6.6 quanh thân, lặp, Local), VFX_BuoyRippleA/B (VFX_Ripple ×2.4 ở hai phao, mặt nước y 0.02 — không gắn vào cần vì cần chìm làm gợn xuống dưới nước)
PF_Gull          (Prefabs/World) Visual = SK_Gull ×1.3 [Animator AC_Gull: Flap (vỗ 4 vòng ≈ 2.7 s) ⇄ Glide (lượn 2.5 s), chuyển 0.3 s; RandomAnimatorStart: tốc độ 0.85–1.15 + nhảy tới thời điểm ngẫu nhiên], M_Prop, không bóng
PF_Seagulls      (Prefabs/World) Path_A/B/C = SplineContainer elip kín 10 điểm (toạ độ: gốc = điểm mặt nước giữa màn hình; điểm cao h hiện lệch lên 0.93h): A dưới khung (0, 5, −20.5) rx 12.5 rz 3 — 3 con, 30 s/vòng; B trên tàu (1, 7, 10.5) rx 12 rz 2.4, ngược chiều — 2 con, 24 s; C trên tàu cao hơn (−1, 8.5, 8.5) rx 11 rz 1.6 — 1 con, 20 s. rx > nửa bề ngang màn hình nên hải âu bay ra khỏi mép rồi quay lại, không bay qua xô/tranh. Gull_* = PF_Gull + SplineAnimate (Time, Loop, hướng theo đường, StartOffset lệch nhau). VFX_Wind_Top (−4, 4.5, 12.9) + VFX_Wind_Bottom (−4, 4.5, −21.3) — vệt gió chỉ ở hai dải trống. Clouds/Cloud_0..7 (cao 3.5 — thấp hơn hải âu; 4 đám dải trên z 13.6–14.5, 4 đám dải dưới z −19.1 … −19.9) = Drift [Animator AC_Cloud: A_Cloud_Drift 60 s trôi x −15 → 15, alpha 0 → 0.55 → 0 ở hai đầu; RandomAnimatorStart tốc độ 0.75–1.2] → Sprite (SpriteRenderer SPR_Cloud_*, Sprites-Default, nghiêng 47° quay về camera, ×1.4–1.6, lật ngang xen kẽ)
PF_Water         (Prefabs/World) Surface = Quad xoay X 90°, scale 160 × 160, M_Water (SG_Water), không bóng; instance World/Water ở y −0.02 (cá lặn 0.25 thì chìm dưới mặt nước)
PF_Whirlpool     [CurrentZone]   PF_TargetCell [TargetCell]   (mở rộng)
```

Giỏ (`Baskets/`) tạo sẵn cá ẩn lúc mở màn (prefab lấy từ `FishColor.FishPrefab`) để thả ra biển vẫn hoàn tác được. `PF_Systems` mang `LevelSession` + `TapInput`; tham chiếu `LevelRoot`, `BoatRoot`, camera là override trên instance trong scene.

Thư mục: cá trong `Prefabs/Board/`, vật cản trong `Prefabs/Obstacles/`, tàu + xô + giỏ trong `Prefabs/Boat/`. Màn thử: `Scenes/Sandbox/Sandbox.unity` + `Levels/Data/LV_Sandbox.asset` (không vào `LevelCatalog`). 12 prefab `LV_XX_*.prefab`, `LV_Sandbox.prefab` và `LevelInfo` cũ đã xoá (2026-11-20).

Đổi class trong variant: `PF_Basket` **xoá component** `Bucket` kế thừa (Removed Component override) rồi thêm `Basket`. Hình tạm giai đoạn 2: khối ProBuilder + material `Art/Materials/Greybox/M_Temp_*` (URP/Lit), thay ở giai đoạn 3–4. Đã thay: cá (`PF_FishVisual` → FBX `Art/Models/Fish/SK_Fish.fbx`; material màu do `FishView` gán lên `SkinnedMeshRenderer`, mỗi variant `PF_Fish_<Mã>` lưu override material); xô/giỏ (`Visual/Shell` thân + thành trong, `Shell`/`Band`/`SeaIcon` dùng `M_Prop` (`SG_Prop`: màu thật từ `Col` của Blender × `_BaseColor`, dải băng nhận màu cá qua `MaterialPropertyBlock`), `Visual/Inner` mặt nước xanh `M_Temp_BucketWater` — không mang màu cá, `Visual/Band` dải băng màu cá do `BucketView._colorRenderers` tô, `SeaIcon` ở giỏ biển; mesh từ `Art/Models/Boat/SM_Bucket.fbx`, `SM_Basket.fbx`; `PF_Basket` override mesh `Shell`/`Inner`/`Band`). Giai đoạn 4: `Inner` nhận `SG_Water`/`SG_Ripple`, cá `SM_FishMini` màu cá bơi trên mặt nước.

| Quy ước | |
|---|---|
| Con chuẩn của mọi prefab gốc | `Visual` (nested), `VFX/`, `Audio/`; `Label` (TMP 3D, nghiêng 47°) chỉ ở thứ có số: xô/giỏ, thùng, băng |
| Ô chiếm | `BoardItem.Cells`: offset từ ô gốc, trải theo +x (cột), +z (hàng). Gốc GameObject đặt ở tâm đáy **ô gốc** (x, z nguyên), không phải tâm cả khối |
| Kích thước | Cá (`SK_Fish`, thật, khối vuông bo tròn): thân 0.58 × 0.50 × 0.60, cả vây 0.82 × 0.675 × 0.83 (rộng × cao × dài, đầu hướng +z, đuôi chẻ đứng), gốc ở tâm thân; `PF_Fish/Visual` phóng ×1.3 và cao 0.325 (đáy chạm mặt nước) để cá kín ô, tranh pixel không thưa — cá thật trên lưới ≈ 1.07 × 0.88 × 1.08 tính cả vây; còn tạm: collider 0.9 × 0.5 × 0.9. Xô (`SM_Bucket`, xô kim loại): miệng r 0.42, cao 0.57, nước ở 0.44, dải băng z 0.08–0.43 (≈ 2/3 thân), gốc tâm đáy, quai gập nằm ngang phía +z; giỏ (`SM_Basket`, xô gỗ 12 thanh): miệng r 0.37, cao 0.52 (tai cầm hai bên x tới 0.60), nước ở 0.40, dải băng z 0.08–0.43, huy hiệu sóng nằm trên dải băng phía −z; trong game `PF_Bucket/Visual` phóng ×2.2 (xô ≈ 1.85 rộng, giỏ thừa kế), collider 1.98 × 1.76 × 1.98, `Label` cao 1.7. Thùng cao 0.8, đá 0.70–1.00, băng 0.62. Tàu (`SM_Boat`): thân 5.3 × 1.8 (x/z), mặt boong cao 0.70, cabin ở +x, gốc tâm đáy (= mặt nước); `PF_Boat/Visual` ×2.2 (≈ 11.7 × 4.0), `Slot_*` cũng ×2.2 (x −3.3 / −0.88 / 1.54, cao 1.54; `PF_Boat_Small` −2.42 / 0.44); phao câu nằm ở z ≈ −5.7 so với gốc tàu, ngay trong khung khi `LevelSession._boatGap` = 5.06 (đổi gap → phao lệch khỏi khung); theo chiều ngang phao ở ≈ +7.1 / −6.8 so với tâm lưới (đã tính `BoatRoot` x −0.5 trong `Main`), vừa trong khung rộng tối thiểu 15 ô của mọi màn |
| Collider + Layer | Cá: `Fish`; xô/giỏ: `Bucket` |
| Animator | (Animator của cá, xô, hình xô đầy bật *Write Default Values On Disable* vì bị ẩn rồi dùng lại) Cá (`AC_Fish`, có): `Swim`, `Fly` (sau: `Energy`, `Hint`) · Xô (`AC_Bucket`, có): lớp Body `Receive` (thân nhún, `A_Bucket_Receive`), lớp Badge `Pulse` (huy hiệu nảy) + bool `Low` (nhịp lặp `A_Bucket_Low` khi huy hiệu ≤ 2) · Hình xô đầy (`AC_BucketGhost`): `Full` (`A_BucketGhost_Full` dài 1.0 s = `GameConfig.BucketFullTime`: nảy 0–0.22 s, giữ chữ "Đầy!" tới 0.45 s, xoay một vòng quanh Y + nhích lên 0.45–0.85 s, POP: phồng 0.85–0.9 s rồi về 0 lúc 0.97 s; Animation Event `Pop` lúc 0.9 s → `VFX_Pop`; đổi thời gian thì sửa cả clip) · Vật cản (`AC_Obstacle`, gốc `PF_Crate`/`PF_Ice`; đá không có): trigger `Hit` (`A_Obstacle_Hit` 0.35 s: `Visual` nhún theo Y, `Label` nảy ×1.5), `Break` (`A_Obstacle_Break` 0.3 s: phồng rồi bẹp Y về 0 + chìm, `Label` về 0, tắt `Visual` lúc 0.3 s — chưa có nước che nên phải tắt hẳn); `Idle` ghi lại dáng gốc. Chỉ co giãn theo Y để đúng mọi cỡ (gốc `Visual` ở ô 0,0, không ở tâm) |
| Màu cá | `FishView` áp `FishColor.material` (`M_Fish_<Mã>`, variant của `M_Fish` dùng `SG_Fish`) lên `Visual` trong `OnValidate` (thấy ngay trong Editor). `SG_Fish` đọc mặt nạ `Col`: thân `_BaseColor`, vây sáng hơn `_FinLighten`, mắt `_EyeColor`, con ngươi `_PupilColor`, ánh sáng giả `_LightDir` + `_ShadeRange` |
| Component trên gốc | Mechanic + View cùng cặp (`Fish` + `FishView`, `Crate` + `ObstacleView`) |
| Số chỗ trên tàu | = số con `Slot_*` |

---

## 6. Component

**Mỗi file một vai trò:** **Mechanic** (luật, trạng thái) · **View** (animation, hạt, âm thanh, hình) · **Data** (ScriptableObject). Mechanic không chạm Animator/ParticleSystem/tween; View không đổi trạng thái; Data không có logic. Mỗi đối tượng có mechanic + view riêng trên cùng prefab (`Fish` + `FishView`).

**Giới hạn:** file ≤ 300 dòng (mục tiêu ~150), hàm ≤ 30 dòng, lồng ≤ 2 cấp, ≤ 3 tham số. Vượt → tách file theo vai trò hoặc tách lớp con.

### 6.1 Cây kế thừa

```
Mechanic ─────────────────────────────────────────────────────────────
BoardItem (abstract, IUndoable)   ô chiếm (Cells), OnBoard, Save/Load vị trí
│   virtual BlocksCell = true · HasCounter = false · CounterLeft = 0 · LocksFish(fish) = false · OnBucketFilled()
├─ Fish                           virtual CanTake() · OnTaken() · event Taken(bucket)
│   └─ (sau) GoldenFish, ShellFish, BigFish …
├─ Obstacle (abstract)            counter, trừ 1 mỗi xô đầy · virtual Break() · event Hit, Broken (phát trước Changed), Changed
│   ├─ Crate                      chặn ô, vỡ khi counter = 0 (hành vi mặc định)
│   ├─ Stone                      chặn ô, bỏ qua bộ đếm (HasCounter = false)
│   └─ Ice                        BlocksCell = false, LocksFish khi counter > 0
└─ Zone (abstract, sau)           BlocksCell = false
    ├─ CurrentZone                hướng thoát riêng
    └─ TargetCell                 ô cần đổ đúng màu
PlayerAction (abstract)           CollectMoves · TryBuild(tapped, selected) · TrySelect · Do(move) · Score · MakesProgress
├─ TakeSchoolAction               chạm đàn cá
├─ PourBasketAction               chọn giỏ → chạm xô (đổ vào) / đàn cùng màu (thả ra biển)
└─ Booster (abstract, sau)        → NetBooster, BaitBooster, ExtraRodBooster
Bucket (IUndoable) → Basket       virtual SpaceFor(color) · IsDone · CountsAsFilled · Demand · Supply · FishLeft · Badge
WinCondition (abstract)           IsMet(ctx) → ClearAllFish, FillTargets

View ─────────────────────────────────────────────────────────────────
ItemView (abstract)               Animator + trigger, Play VFX/âm thanh theo hook của mechanic
├─ FishView                       FlyTo (bơi 1 ô → lặn + Splash → bật lên + Jet → bay vòng + Trail → Stars ở xô → ẩn), Energy, Hint (chưa)
├─ BucketView                     trượt từ Ramp (Bucket.Arrived), Receive khi cá rơi vào (FishView gọi Expect/Catch), Pulse/Low huy hiệu (số = Badge + cá đang bay tới)
└─ ObstacleView                   số đếm; Hit/Break trễ GameConfig.ObstacleHitDelay (khớp "Đầy!"), hạt trúng/vỡ, hoàn tác giữa chừng về dáng cũ
QueueView (MonoBehaviour)         trên PF_Ramp: nghe Boat.QueueChanged → QueueItemView.Show/Hide cho từng chỗ chờ
BucketFishView (MonoBehaviour)    trên PF_BucketFish: Show(số con, FishColor) bật/tắt trục bơi + tô vật liệu cá; BucketView gọi trong Refresh (Count + FishLeft − Pending), BucketGhostView gọi lúc Play và mỗi lần cá cuối rơi vào
RandomAnimatorStart (MonoBehaviour) cùng GameObject với Animator: OnEnable đặt tốc độ ngẫu nhiên + nhảy tới thời điểm ngẫu nhiên của trạng thái đầu (nhiều hải âu không vỗ cánh cùng nhịp)
AnimationEventVfx (MonoBehaviour) cùng GameObject với Animator: Animation Event PlayVfx(i) → _vfx[i].Play (phao chìm → gợn)
QueueItemView (MonoBehaviour)     xô hay giỏ, màu dải băng (MaterialPropertyBlock), số = sức chứa (giỏ: số cá)
```

- `Board`, `LevelSession`, `HintFinder` chỉ gọi hàm của lớp cha. **Không `is`/`as`/`switch` theo kiểu cụ thể.**
- Kế thừa tối đa 2 tầng dưới lớp cha; lớp con override 1–3 hàm.
- Mechanic báo View qua C# event trên chính nó (`Taken`, `Hit`, `Broken`…); View đăng ký trong `Awake`. Phản hồi toàn cục (âm thanh chung, rung camera, UI) đi qua `GameEvent`.
- `HintFinder`, `HasMove` và bot test duyệt mọi `PlayerAction` → booster mới tự được gợi ý và test hiểu.

### 6.2 Danh sách file

| Vai trò | File | Việc |
|---|---|---|
| Mechanic | `LevelSession` | Nhận chạm, hoàn tác, gợi ý, sao, thắng/thua (`GameEvent`). Hàm cho Button: `Undo`, `Hint`, `Restart`, `Load`, `Next`; `Perform(move)` cho bot test |
| | `LevelLoader`, `LevelContext` | Sinh màn + tàu, khởi tạo đúng thứ tự (giỏ tạo cá → `Board` → `Current` → action → `BucketSpawner`); căn lưới giữa `LevelRoot`, đặt tàu cách mép trên lưới `_boatGap`; gói tham chiếu truyền đi (không Find); `SeedOffset` cho bot test |
| | `TurnResolver` | Sau mỗi nước: cất xô đầy, trừ bộ đếm, xoay, nạp xô, lưới an toàn, `LevelStatus` |
| | `UndoStack`, `IUndoable` | Chụp `Save()` mọi `IUndoable` trong màn + tàu trước mỗi nước |
| | `Board` | Tra ô (`ItemsAt`, `FishAt`), `IsFree`, `CanExit`, `GetSchool`, `NotifyBucketFilled`, `WeakenAll`, `Bounds` |
| | `Current`, `Directions` | Hướng thoát, đếm lượt, xoay (sớm 1 lần mỗi màn khi kẹt); `DirAt(cell)`, `FrontKey` |
| | `Boat` | Chỗ đậu `Slot_*`, `SpaceFor`, `ReceiversFor` (gần đầy trước); event `Departed(slot, bucket)` khi cất xô xong, `Restored` khi hoàn tác; `Place` gọi `Bucket.NotifyArrived` (hoàn tác đặt lại không phát) |
| | `BucketSpawner`, `BucketPlanner`, `QueueEntry`, `SeededRandom` | Hàng chờ (giỏ trước, rồi xô): lấy lần lượt từ `LevelData.Buckets` (vị trí `Next` hoàn tác được); danh sách trống → `BucketPlanner` (port `genBox`, RNG mulberry32 hoàn tác được) và ghi `Planned` (lùi theo hoàn tác) để công cụ lưu thành danh sách; xô dùng lại (không Destroy) |
| | `LevelLoader`, `LevelBuilder`, `IceShape` | Sinh `LV_Base` + tàu; dựng cá/vật cản/giỏ/hải lưu/xô từ `LevelData` (hàm đặt dữ liệu: `BoardItem.SetCells`, `Obstacle.SetCounter`, `Basket.SetFishCount`, `Current.Configure`, `BucketSpawner.Configure`); băng nhiều ô |
| | `SupplyCounter`, `SeaPlacement` | Mô phỏng: số cá lấy được (`Availability`, `NearAvailability`); ô trống bán kính 2 để thả cá |
| | `HintFinder` | Duyệt mọi `PlayerAction`: `CollectMoves`, `HasMove`, `TryBest` (điểm heuristic một bước) |
| | `MoveSearch`, `BoardEvaluator` | Gợi ý + bot test: nhìn trước 2 nước (port `bestMove`/`evaluate` bản web), mô phỏng bằng chính `UndoStack` |
| | `LevelValidator` | Kiểm `LevelData` (dùng trong Level Editor và test `LevelDataIsValid`): **lỗi** = bản đồ trống/hàng lệch dài/tranh > 20×20/mã màu lạ/không có cá, thùng-đá đè cá hoặc không có prefab cỡ đó, băng phủ ô nước hoặc nhiều màu, vật cản trùng ô, bộ đếm < 1, giỏ thiếu màu/số cá, tổng sức chứa xô ≠ số cá, thiếu tàu; **cảnh báo** = cá ở ô viền, > 115 cá, băng ngoài 3–6 ô, đá ở màn không xoay, thiếu tên/ảnh `PIC_*`/danh sách xô. `Footprint(spec)`, `CodeAt(rows, cell)` dùng chung |
| | `LevelBot` | Bot chơi trên `LevelSession`: `PlayGreedy` (`MoveSearch`), `PlayRandom` (đều trong các nước có tiến triển) — dùng chung cho PlayMode test và công cụ danh sách xô |
| | `BucketListSearch`, `BucketListResult` | Công cụ danh sách xô (chạy trong Play Mode, trên bản sao `LevelData`): `Evaluate(data, seed, runs)` = bot tham lam chơi với bộ sinh → ghi dãy `Planned` → chơi lại bằng danh sách (phải thắng) → tỉ lệ thắng bot ngẫu nhiên; `Verify` kiểm danh sách đang lưu; `CheckCapacity` tổng sức chứa từng màu = số cá (lưới + giỏ) |
| | `TapInput` | Input System (`<Pointer>/press`) → raycast layer `Fish`, `Bucket` → `LevelSession.OnTap` |
| Data | `LevelData`, `LevelSpecs` (`ObstacleSpec`, `BasketSpec`, `BucketSpec`, `BucketGenParams`), `LevelKit` | Màn dạng dữ liệu (mục 5.1) |
| | Cây 6.1 | `BoardItem`, `Fish`, `Obstacle`…, `PlayerAction`…, `Bucket`, `WinCondition`… |
| View | Cây 6.1 | `ItemView`, `FishView` (màu, quay theo hải lưu, ẩn khi vào xô), `BucketView` (màu dải băng `Band`, huy hiệu tính cả cá đang bay tới, trượt từ Ramp lên tàu, nhún khi cá rơi vào), `ObstacleView` (số đếm; trúng = nhún + vụn, vỡ = bẹp + nổ mảnh rồi ẩn; hình trễ `ObstacleHitDelay` sau luật) |
| | `BoatBucketsView`, `BucketGhostView` | Luật cất xô đầy và đưa xô mới lên ngay; hình thì: `Boat.Departed` → `BoatBucketsView` lấy một `PF_BucketGhost` (kho dùng lại) đặt ở chỗ cũ, **nguyên cỡ tới khi mọi cá đang bay tới đã rơi vào** — chờ theo sự kiện: `BucketView.Session` tăng mỗi lần xô rời tàu/hoàn tác, cá nhớ lượt lúc `Expect`, rơi vào lượt cũ thì `BucketView.Catch` chuyển sang `BoatBucketsView.CatchDeparted` → hình của lượt đó đếm lùi (hết giờ chờ = `FishArriveTime` + 0.6 s phòng hờ) — rồi "Đầy!" + sao, xoay một vòng, POP (giỏ hết cá: không chữ/sao); chỗ còn hình chưa POP thì `IsSlotBusy` → `BucketView` của xô mới đợi rồi mới trượt vào. `Boat.Restored` (hoàn tác) → cất hết hình. Bot/gợi ý mô phỏng cũng phát các event này nhưng `Restored` cuối mỗi lần thử dọn sạch trong cùng khung hình |
| | `FrameBuilder` | Khung gỗ quanh lưới từ `Board.Bounds` (nghe `Board.Initialized`), mục 5.1; báo `Area` + `Built` cho `CurrentView` |
| | `QueueView`, `QueueItemView` | Ramp cạnh tàu hiện 2 xô/giỏ kế tiếp. Hàng chờ nằm ở `BucketSpawner` (màn) còn Ramp thuộc tàu → `BucketSpawner` gọi `Boat.ShowQueue` sau `Refill` và `Load`, `Boat` phát `QueueChanged` cho `QueueView` cùng prefab |
| | `CurrentView` | Nghe `Current.Rotated` + `FrameBuilder.Built`: đặt global `_SF_CurrentDir` (vệt hải lưu của `SG_Water`), đặt dải mũi tên `CurrentArrows` ở mép thoát (`_Flow` = số nhóm theo chiều dài mép, `_Look` = độ dày + độ đậm qua MaterialPropertyBlock); xoay/hoàn tác → mờ 0.25 s, sang mép mới, hiện lại; mở màn cùng hướng hoặc InstantMode → đặt ngay |
| | `CameraFit` | Khi mở màn: khung bao renderer đang hiện dưới `LevelRoot` + `BoatRoot` (theo trục camera) → `orthographicSize` vừa cả rộng lẫn cao (trừ phần HUD/nút, không nhỏ hơn cỡ tối thiểu), dời camera cho nội dung vào giữa vùng chơi; giữ góc nghiêng + độ sâu. Bỏ qua `ParticleSystemRenderer` (vòng sóng quanh tàu làm khung bao to ra, 2026-11-23). Sau Fit dời `_followers` (hải âu) về điểm mặt nước giữa màn hình, scale theo cỡ camera. |
| | `CameraShake` | Trên gốc `Cameras` (không tranh vị trí với `CameraFit`): `Shake(độ mạnh)` rung ngang nhiễu Perlin, tắt dần 0.35 s, biên độ 0.22 m × độ mạnh; rung mới không yếu hơn rung đang chạy; InstantMode → không rung |
| | `RandomSound` | AudioSource + nhiều clip + khoảng pitch; `Play()` |
| | `HudView`, `LevelSelectView`, `LevelButton`, `WinView`, `SafeArea` | UI uGUI |
| Data | `FishColor`, `GameConfig`, `LevelCatalog`, `GameEvent` (SO); `SaveData` | Mục 8 |
| Events | `GameEventListener` | UnityEvent nối trong Inspector |
| Editor | `LevelEditorWindow` (`Editor/LevelEditor/`) | *Window → SunnyFishing → Level Editor* (IMGUI): mở/tạo `LevelData` (chọn trong Project cũng mở), tô tranh trên lưới (`LevelGridView`: tranh + viền nước như `Rows`, chuột trái tô bút, phải tô nước, hiện ô theo toạ độ màn), đổi cỡ (giữ góc trên trái), nhập PNG (`PixelImporter`: 1 px = 1 cá, alpha < 50% = nước, màu cá gần nhất + báo điểm lệch xa), xuất `PIC_*` (`ThumbnailExporter`), thêm vào `LevelCatalog`. Chế độ **Vật cản** (`ObstacleTool`): Thùng/Đá đặt cỡ chọn từ prefab trong `LevelKit` (ô bấm = góc dưới trái), Băng bấm từng cá để thêm/bớt ô (bớt ô gốc → ô còn lại đầu tiên làm gốc), bấm vật cản = chọn (sửa cỡ/bộ đếm/xoá), chuột phải = xoá; đổi cỡ tranh dời vật cản theo. Cột phải (`LevelSidePanel`): bảng lỗi `LevelValidator` + PropertyField tên, hướng dẫn, tàu, hải lưu, lượt xoay, giỏ, bộ sinh xô. `LevelMap` = tranh trong bộ nhớ; `LevelAssets` ghi Rows/vật cản qua `SerializedObject` (mỗi nét tô / lần đặt một bước Undo, lưu khi nhả chuột hoặc rời cửa sổ). Khối **Danh sách xô** (`BucketListPanel`): Tìm seed (từ seed, số seed ≤ 30) / Kiểm danh sách → bảng xếp hạng + nút **Ghi** từng seed hợp lệ (ghi thẳng kết quả, không chạy lại); chỉ bật khi `LevelValidator.MapValid`. **▶ Chơi thử** mở màn đang sửa. Việc cần Play Mode qua `LevelEditorPlay`: chưa Play thì mở scene `Main` (hỏi trước), ghi việc vào `SessionState`, bật Play, đợi 3 khung (để `LevelSession.Start` mở màn 0 xong) rồi chạy |
| | `BucketListTool` | Menu *SunnyFishing → Bucket List → Verify All Levels*; gọi từ Level Editor hoặc `script-execute`: `Search(level|LevelData, seedFrom, count)` (bảng xếp hạng seed, `LastLevel`/`LastResults`), `Apply(level|LevelData, seed)` (tạo lại + ghi nếu hợp lệ), `Write(data, result)` (ghi kết quả đã có), `Verify(data)`, `VerifyAll()`, `Progress`. Cần Play Mode scene `Main`; **mỗi khung hình một seed/màn** (chạy dồn trong một khung → màn cũ không kịp huỷ, Unity cạn bộ nhớ); xong ghi Console `[BucketList] xong`, kết quả ở `Report` |

---

## 7. Luồng chơi

```mermaid
flowchart LR
  T[TapInput] --> S[LevelSession] --> B[Board]
  B -->|giữ chỗ ngay| K[Bucket]
  B -->|Fish.Taken| F[FishView.FlyTo]
  F --> K
  K -->|xô đầy| B
  B -->|OnBucketFilled| O[BoardItem: Obstacle trừ đếm …]
  B --> P[BucketSpawner nạp xô]
  B --> C[Current đếm lượt]
  K -.->|GameEvent| FX[VFX · Sound · Camera shake<br/>nối trong Inspector]
  S -->|WinCondition đạt| W[TL_Win → WinView]
```

- **Chạm:** `TakeSchoolAction` kiểm `CanExit`, lấy đàn lớp ngoài trước, **giữ chỗ trong xô ngay**; `Fish` báo `Taken` → `FishView.FlyTo` chạy coroutine. Ô cá đi được coi là trống ngay lập tức.
- **Không `Destroy` trong màn:** cá, xô, vật cản rời đi thì `SetActive(false)` để hoàn tác bật lại.
- **Hoàn tác:** trước mỗi nước, `LevelSession` gọi `Save()` của mọi `IUndoable` trong màn; hoàn tác thì dừng animation và `Load()` lại.
- **Gợi ý:** `MoveSearch` thử từng nước (Save → `Do` → `TurnResolver.EndMove` → `BoardEvaluator` → Load), 5 nước tốt nhất được nhìn thêm 1 nước nữa (30% / 70%), như `bestMove` bản web. Không có Monte Carlo (bản web dùng cho nút Gợi ý); không cần bộ mô phỏng riêng vì dùng lại hoàn tác. `PlayerAction.Score` (lấp đầy xô, trống giỏ, mở khoá) là điểm heuristic một bước của `HintFinder.TryBest`.
- **Thua:** sau mỗi nước, `HintFinder.HasMove()` sai và không có animation nào đang chạy → `LevelLost`.

**Kênh sự kiện** (`Config/Events/`): `LevelStarted`, `FishTaken`, `BucketArrived`, `BucketFilled`, `ObstacleHit`, `ObstacleBroken`, `CurrentChanged`, `Combo`, `LevelWon`, `LevelLost`. Thêm hiệu ứng = thêm listener trên prefab, không sửa code.

| Kênh | Ai phát | Lúc nào | Đang nghe (2026-11-23) |
|---|---|---|---|
| `LevelStarted` / `LevelWon` / `LevelLost` | `LevelSession` | sinh màn xong / thắng / thua | CameraFit.Fit; WinSequence Stop / Play; (thua: giai đoạn 5) |
| `BucketFilled` | `BucketGhostView` | xô bắt đầu nảy "Đầy!" (cá cuối đã rơi vào) | CameraShake 1; PF_Boat → Rock Bump |
| `BucketArrived` | `BucketView` | xô trượt vào chỗ trên tàu xong | (tiếng: giai đoạn 6) |
| `ObstacleHit` / `ObstacleBroken` | `ObstacleView` | lúc hình trúng / vỡ (trễ `ObstacleHitDelay`) | — / CameraShake 0.7 |
| `CurrentChanged` | `CurrentView` | mũi tên sang mép mới khi xoay (không phát lúc mở màn) | (banner: giai đoạn 5) |
| `FishTaken`, `Combo` | chưa phát | tiếng / combo làm ở giai đoạn 6 | — |

Phản hồi toàn cục phát **từ View, đúng lúc hình diễn ra, sau ít nhất một khung hình**: bot / Gợi ý (`MoveSearch`) mô phỏng bằng chính các event của mechanic rồi hoàn tác ngay trong khung đó, nên phát từ mechanic sẽ rung/kêu giả mỗi lần tìm gợi ý.

---

## 8. Dữ liệu

| Asset | Nội dung |
|---|---|
| `FishColors/FC_R.asset` … | mã, tên, màu (bảng GAME_DESIGN mục 4), material |
| `GameConfig` | thời gian bơi/bay/xô đầy, trễ hình vật cản (`ObstacleHitDelay` 0.8), đường cong bay, số hoàn tác 5, gợi ý 3, ngưỡng sao, độ cao cá 0.25 |
| `LevelCatalog` | danh sách `LevelData` theo thứ tự |
| `LevelKit` | bảng màu + prefab vật cản/giỏ để dựng màn |
| `SaveData` | màn đã mở, sao, hướng dẫn đã xem → JSON trong `PlayerPrefs` |

---

## 9. Model & hình

| Asset | Nguồn | Ghi chú | Tam giác |
|---|---|---|---|
| SK_Fish | Tự dựng | 3 bone, `Fish_Idle/Swim/Fly`, mặt nạ màu | ≤ 750 |
| SM_FishMini | Tự dựng | cá trong xô, hạt khi thắng | ≤ 200 |
| SM_Bucket, SM_Basket | Tự dựng | mỗi FBX kèm `_Inner` (mặt nước xanh), `_Band` (dải băng, `BucketView` tô màu cá); giỏ thêm `_SeaIcon` | ≤ 800 |
| SM_Crate_Cell, SM_Crate_Brace | Tự dựng (`Blender/Crates.blend`) | mảnh ghép 1 ô: ô thùng 1.0 × 1.0 × 0.8 (các ô áp sát, không khe) + thanh chéo một mặt; ghép mọi cỡ N×M (không kéo giãn mesh) | ≤ 400 mỗi mảnh (358 / 24) |
| SM_Stone_A–D, SM_Stone_Bridge | Tự dựng (`Blender/Stones.blend`) | 4 tảng 1 ô (cao 0.70–1.00 — cao hơn cá ×1.3, xám đậm để tách khỏi cá; rêu + sỏi phía camera) + mảnh rêu nối giữa hai ô (cao 0.68) | ≤ 300 (270 / 216) |
| SM_IceCell, SM_IceCell_B | Tự dựng (`Blender/Ice.blend`) | khối băng bo tròn 0.96 × 0.85 (đáy −0.05), trùm kín cá; 2 kiểu vết nứt; `Col` có màu thân/viền/nứt + alpha cho `SG_Ice` sau này | 228 |
| SM_GridFrame_Rail4, _Rail4Star, _Rail4Weed, _Rail, _Corner | Tự dựng (`Blender/GridFrame.blend`) | khúc gỗ đầu phẳng Ø0.35 nối liền: 4 m (một vòng dây, lưới ở giữa; bản sao biển to, bản rong biển) + thanh bù 1 m + cột góc Ø0.43 có cuộn dây | 254 / 294 / 742 / 186 / 228 |
| SM_Starfish, SM_Buoy | Tự dựng (`Blender/Decor.blend`) | đồ trang trí nổi bên ngoài khung gỗ: sao biển cam chấm kem (Ø0.67) và phao đỏ trắng 8 đoạn (Ø0.81, khoen + quả nặng); nằm phẳng, gốc ngang mặt nước; `M_Prop`; đặt trong `Frame/Decor_*` của 12 màn | 418 / 540 |
| T_CloudWind (Sprite 2D, atlas) | Người dùng đưa vào 2026-11-23 (`cloud_and_wind.png`, đổi tên theo quy ước; alpha sạch sẵn) | 1536 × 1024, Sprite Multiple, PPU 128, Clamp, không mipmap, tối đa 2048 (ngoại lệ ≤ 512: mây hiện to ~4 m), Android ASTC 6×6. 16 sprite cắt theo vùng alpha liền nhau (gộp cụm sát nhau): `SPR_Cloud_01–12` (3 hàng trên), `SPR_Wind_01–04` (hàng dưới). Mây: SpriteRenderer trong `PF_Seagulls/Clouds`; gió: `VFX_Wind` (Texture Sheet Animation chế độ Sprites, material `VFX/M_VFX_CloudWind` = `SG_Particle` + atlas này) | – |
| T_Rainbow (Sprite 2D) | Người dùng vẽ (`Art/Textures/T_Rainbow.png`) | cầu vồng cho chuỗi thắng: Sprite Single, gốc giữa đáy, 12 × 6.7 trong game, nhập tối đa 1024 (ngoại lệ quy tắc ≤ 512 vì hiện to gần hết bề ngang màn hình), Android ASTC 6×6; `Prefabs/World/PF_Rainbow` = gốc + `Visual` (SpriteRenderer, `M_Rainbow` (SG_Rainbow), không bóng, nghiêng 47° quay về camera, màu alpha 0.6; Animator không controller để Timeline chỉnh `material._Reveal`); đặt ở tâm tranh, dời xuống theo trục lên của camera ~0.32 × chiều cao và kéo về phía camera ~4 để nổi trên cá, scale ~1.15 với lưới 15 ô (đã gắn vào `WinSequence`/`TL_Win` 2026-11-23) | – |
| T_VFX_Particles (Sprite 2D, atlas; hạt chỉ dùng sao + `SPR_Water_Bead`) | Concept người dùng → cắt 8 hình, nền đen đổi thành alpha (giọt nước đặc, viền mềm; sao giữ quầng sáng) | atlas hạt chung cho VFX (vệt cá bay, toé nước, sao): 512 × 256, lưới 4 × 2 ô 128 px, Sprite Multiple, PPU 128 (1 ô = 1 đơn vị), gốc giữa, Clamp, không mipmap, Android ASTC 6×6. Hàng trên: `SPR_Drop_Round`, `SPR_Drop_Splash`, `SPR_Water_Bead`, `SPR_Water_Bubble`; hàng dưới: `SPR_Sparkle_4`, `SPR_Star_Twinkle`, `SPR_Star_5`, `SPR_Star_Dot`. Particle System dùng Texture Sheet Animation (Grid 4 × 2 hoặc Sprites) | – |
| SM_Ramp | Kenney Watercraft Pack (`ramp-wide`, CC0) do người dùng đưa vào Blender → `Blender/Ramp.blend` | sàn ván gỗ đặt 2 xô chờ; màu bảng màu Kenney ghi vào `Col` (không texture); thu về 2.3 × 1.26 × 0.51 (vừa 2 xô), gốc tâm đáy; trong game ×2.2 rồi ×0.55 ở `PF_Boat/PF_Ramp` | 128 |
| SM_Boat (+ _Flag, _RodA, _RodB) | Tự dựng (`Blender/Boat.blend`) | theo concept người dùng; cờ và 2 cần là object con để clip Unity `A_Boat_Idle` lắc; dây + phao thuộc cần | 4 993 (3 913 + 104 + 488 × 2) |
| SK_Gull | Tự dựng (`Blender/Gull.blend`) | theo concept người dùng (đất sét tròn, đầu cánh + chóp đuôi xám, mỏ/chân cam); cao 0.67, dài 0.84, sải cánh 1.53, gốc dưới chân (đậu được), đầu hướng +z; 6 bone `Root/Body/Wing.L→WingTip.L/Wing.R→WingTip.R`; clip loop `Gull_Flap` (16 khung, đầu cánh trễ pha) và `Gull_Glide` (48 khung); `M_Prop`. Tư thế mặc định của FBX là khung đầu `Gull_Flap` (cánh giơ) — luôn chạy bằng Animator | 778 (người dùng duyệt, vượt mức 400 cũ) |

- Tự dựng qua Blender MCP; Meshy: người dùng tạo trên web, tải GLB vào `Blender/_Imports/<Tên>/`, Claude dọn và bake màu. Chi tiết: `Blender/CLAUDE.md`.
- Xuất bằng Collection Exporters → `Art/Models/`; Preset Manager áp import settings.
- Shader Graph (`Art/Shaders/`): `SG_Fish` (đã có, Unlit URP; bản 2 2026-11-23: Custom Function `FishBody` đọc `Art/Shaders/Fish.hlsl` chèn trước bước ánh sáng giả — chỉ trên thân (mặt nạ `Col` = 0): bụng sáng `_BellyLighten` 0.22 và lưng đậm `_BackDarken` 0.05 theo pháp tuyến object space, vảy cung mềm so le hai bên sườn `_ScaleStrength` 0.07 / `_ScaleSize` 0.16 (Position + Normal object space); đặt trên `M_Fish`, 10 variant thừa hưởng), `SG_Prop` (đã có, Unlit URP: `_BaseColor` × màu đỉnh `Col` + ánh sáng giả giống cá; vật dụng tô màu thật trong Blender), `SG_Water` (đã có 2026-11-23: Unlit URP đục, một Custom Function đọc `Art/Shaders/Water.hlsl` — màu theo chiều dọc màn hình `_ColorTop` #42aefb → `_ColorBottom` #92dff5, đáy cát `_SandColor` nhìn xuyên nước `_Seabed` 0.1 (thay cho `SG_Seabed`), vân sáng đáy Voronoi loang theo mảng `_Caustics`/`_CausticScale`, sóng sáng tối `_Waves`, bóng mây `_Clouds`, vệt hải lưu `_Streaks`/`_StreakSpeed` theo global `_SF_CurrentDir` (xy = hướng x, z; chưa đặt thì coi như →), lấp lánh `_Sparkle`; tạo độ ảnh từ UV của quad × `_PlaneSize`; file sinh bằng script từ khung `SG_Ripple`, sửa tiếp được trong Shader Graph), `SG_Rainbow` (đã có 2026-11-23: từ khung `SG_Particle`, `_MainTex` để SpriteRenderer gán sprite, Custom Function chuỗi `Rainbow` — góc quanh tâm cung (giữa đáy sprite, `_Shape` = cao/rộng, tâm theo V) 0 = chân phải → π = chân trái; `_Reveal` 0→1 quét hết cung, mép quét mềm + sáng `_Edge` (radian, độ sáng); dùng cho `M_Rainbow`, mặc định `_Reveal` 0), `SG_CurrentArrows` (đã có 2026-11-23: Unlit URP trong suốt, Custom Function chuỗi `CurrentArrows` — UV.x theo hướng chảy, UV.y dọc mép, mỗi nhóm 3 nét ">" có dải sáng chạy ra ngoài; `_Tint` trắng alpha 0.7, `_Flow` (số nhóm, vòng/giây), `_Look` (độ dày nét, độ đậm); sinh bằng script từ khung `SG_Ripple`), `SG_Ice` (đã có, bản 1: như `SG_Prop` + trong suốt, alpha = `Col.a`; dùng cho `M_Ice`), `SG_Flag` (đã có 2026-11-23: từ khung `SG_Prop` (màu `Col` + ánh sáng giả) + Custom Function chuỗi `FlagWave` ở bước Vertex — sóng chạy từ cột (x = 0) ra đuôi (−x), lệch z (+ chút y), gốc đứng yên, đuôi bay nhiều nhất; `_Wave` (biên độ 0.055 m, 13 rad/m), `_Wind` (tốc độ 5 rad/s, dài cờ 0.46); `M_Flag` trên `PF_Boat/.../SM_Boat_Flag`, vẫn giữ clip đung đưa của `A_Boat_Idle`), `SG_Ripple` (đã có 2026-11-22: Unlit URP trong suốt, Custom Function `Ripple` vẽ một vòng tròn từ UV — bán kính/độ dày `_Ring` (x, y) theo nửa cạnh quad — màu + alpha từ vertex color; dùng cho `Art/VFX/M_VFX_Ripple`; file sinh bằng script từ khung `SG_Particle`, sửa tiếp được trong Shader Graph), `SG_Rainbow`. `SG_Particle` (đã có: Unlit URP trong suốt, `_BaseMap` × màu hạt (vertex color), không bóng; dùng cho `Art/VFX/M_VFX_Particle` với atlas `T_VFX_Particles`). VFX (Particle System): Splash, Dive, Jet, Trail, Stars, Confetti, IceBreak, CrateBreak, WinFish. Đã có (2026-11-20, hạt chỉ dùng **sao** và **Water_Bead**; Texture Sheet Animation Grid 4 × 2, ô 2 = Water_Bead, 4–7 = các sao; World space, Play On Awake tắt): `VFX_Splash` (12 giọt nón 35° lên trên, lúc lặn), `VFX_Jet` (14 giọt nón 14° dọc +Z — `FishView` xoay về phía xô, lúc bật lên), `VFX_Trail` (giọt theo quãng đường 9/m + con `Sparkles` sao 4 cánh 2.5/m, loop, lúc bay; sống 0.2–0.32 s (sao 0.18–0.3) để cá vào xô xong vệt tan ngay — 2026-11-22), `VFX_Stars` (8 sao ngẫu nhiên 4 kiểu, xoay, lúc cá rơi vào xô; sau này dùng to hơn cho xô đầy). `VFX_Ripple` (2026-11-22, `M_VFX_Ripple`: 2 hạt nằm ngang (xoay X −90°, căn World) cách 0.15 s, sống 0.7 s, cỡ 0.7 → ×3.2, mờ dần; World space nên vòng gợn ở lại chỗ lặn khi cá bay đi). Lặn = `VFX_Splash` + `VFX_Ripple`. Chuỗi thắng (2026-11-23): `VFX_WinFish` = 6 hệ hạt Mesh (`SM_FishMini` × 5.5–6.5, `M_Fish_R/O/Y/N/B/K`, căn theo vận tốc nên đầu cá theo đường nhảy), mỗi hệ 3 con (0 / 0.7 / 1.4 s, lệch 0.17 s giữa các màu) = 18 cá nhảy từ hộp 13 × 9 trên mặt nước, va chạm mặt phẳng y 0 thì chết; hạt phụ Birth + Collision = `VFX_Ripple` + `VFX_Splash` ×1.6 (gợn + bắn nước lúc nhảy lên và rơi xuống). `VFX_Confetti` = 110 sao 4 kiểu, màu ngẫu nhiên theo bảng màu cá, rơi chậm có Noise, xoay.
- Tổng < 100k tam giác, < 100 draw call.

---

## 10. Kiểm thử

- **PlayMode test `LevelPlaythroughTests`:** nạp scene `Main`, bật `GameConfig.InstantMode`; với mỗi màn trong `LevelCatalog` cho bot tham lam (`LevelSession.Search`) chơi qua `LevelSession.Perform`; phải thắng. `LevelDataIsValid`: `LevelValidator` không có lỗi (cảnh báo ghi Console). `BucketCapacityMatchesFish`: tổng sức chứa danh sách xô từng màu = số cá. Bot (`LevelBot`) ngẫu nhiên 16 ván mỗi màn (`SeedOffset` = ván × 1000) ghi tỉ lệ thắng vào Console để so độ khó (số liệu: GAME_DESIGN mục 3).
- Sau mỗi thay đổi: `rql-query` `console | where logType == "Error"`; thay đổi hình: `screenshot-game-view` / `screenshot-isolated`. Test: `tests-run` (`testMode="PlayMode"`).
- Thiết bị thật: Profiler, 60 fps máy tầm trung.

---

## 11. Mở rộng

| Muốn | Làm | Code |
|---|---|---|
| Màn mới | Tạo `LevelData` (bản đồ chữ, vật cản, giỏ, luật) → ghi danh sách xô → thêm vào `LevelCatalog` → PlayMode test (Level Editor: giai đoạn C) | Không |
| Màu cá mới | `FishColor` + Material Variant + variant `PF_Fish_<Mã>` | Không |
| Vật cản cùng loại, khác cỡ/số | Variant của `PF_Crate`/`PF_Stone`/`PF_Ice` | Không |
| **Loại cá mới** (vàng, vỏ cứng, cá lớn 2×2…) | Class con của `Fish` (+ `FishView` con nếu cần hình riêng) → prefab gốc mới chứa nested `PF_FishVisual` → variant màu | 1–2 class nhỏ |
| **Vật cản mới** (khoá–chìa, ô ẩn, xích…) | Class con của `Obstacle` (override `BlocksCell`/`LocksFish`/`OnBucketFilled`) (+ `ObstacleView` con nếu cần) → prefab gốc mới → variant cỡ | 1–2 class nhỏ |
| Xoáy nước, ô mục tiêu | Thả `PF_Whirlpool` / `PF_TargetCell` vào `Zones/`; màn ô mục tiêu thêm `FillTargets` | Không (đã có) |
| Điều kiện thắng mới | Class con `WinCondition`, gắn lên màn | 1 class nhỏ |
| Booster | Class con `Booster` (là `PlayerAction`) + prefab nút | 1 class nhỏ |
| Bánh lái | Nút UI → `Current.RotateClockwise()` + giới hạn lần trên `Current` | Rất ít |
| Hiệu ứng / âm thanh | `GameEventListener` trên prefab | Không |
| Thủy cung, xu | Panel UI prefab mới đọc `SaveData` | Ít |

Mỗi loại mới: cập nhật cây 6.1, bảng 5.2, GAME_DESIGN (luật), thêm vào một màn thử và PlayMode test.

---

## 12. Đặt tên

`SM_/SK_` mesh · `M_` material · `SG_` shader · `T_` texture · `PIC_` tranh · `AC_/A_` animator/clip · `PF_` prefab · `VFX_` hạt · `LV_` màn · `FC_` màu cá · `EV_` sự kiện · `TL_` timeline · `SFX_` âm thanh. Code: namespace `SunnyFishing`, PascalCase, field `_camelCase`.

---

## 13. Lộ trình

Chi tiết từng giai đoạn, việc cần làm, tiêu chí xong và điểm duyệt: [`ROADMAP.md`](ROADMAP.md).
