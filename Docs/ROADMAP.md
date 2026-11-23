# Sunny Fishing — Lộ trình

Làm **lần lượt từng giai đoạn**. Claude đánh dấu `[x]` khi xong một việc, ghi ngày vào dòng "Trạng thái" của giai đoạn, và dừng ở các điểm 👀 để người dùng duyệt.
Thiết kế: [`GAME_DESIGN.md`](GAME_DESIGN.md) · Kỹ thuật: [`ARCHITECTURE.md`](ARCHITECTURE.md).

**Cuối mỗi giai đoạn:** Console sạch → không file script nào > 300 dòng → `/graphify . --update` → tóm tắt việc đã làm cho người dùng → đề xuất commit.

| # | Giai đoạn | Kết quả |
|---|---|---|
| 1 | Khung | Project có thư mục, dữ liệu, scene rỗng |
| 2 | Greybox | Chơi hết 12 màn bằng hình tạm |
| 3 | Model | Mesh thật thay hình tạm |
| 4 | Hình & phản hồi | Đúng định hướng hình ảnh, có hiệu ứng |
| 5 | UI | Vòng chơi đầy đủ từ menu |
| 6 | Game feel & thiết bị | Mượt, "đã tay" trên điện thoại |
| 7 | Mở rộng | Cơ chế mới, meta |

---

## 1. Khung

Trạng thái: xong 2026-11-18

- [x] Kiểm tra công cụ Unity MCP (AI Game Developer) theo `CLAUDE.md` (không dùng công cụ sinh asset bằng AI)
- [x] Thư mục theo ARCHITECTURE mục 3; assembly `SunnyFishing` và `SunnyFishing.Tests` (PlayMode)
- [x] Layer `Fish`, `Bucket`
- [x] Preset import: FBX cho `Art/Models/`, Sprite (Point, không nén) cho `Levels/Pictures/`; gắn vào Preset Manager
- [x] `GameEvent`, `GameEventListener`; tạo các asset `EV_*` ở ARCHITECTURE mục 7
- [x] `FishColor` + 10 asset `FC_*` (bảng màu GAME_DESIGN mục 4); `GameConfig`; `LevelCatalog` rỗng
- [x] `M_Fish` tạm + 10 Material Variant `M_Fish_<Mã>`
- [x] `Main.unity` với cây GameObject ARCHITECTURE mục 4 (rỗng); camera ortho nghiêng 47°; prefab `PF_Systems`, `PF_UI` rỗng

**Xong khi:** Play không lỗi, Console sạch, ảnh chụp Hierarchy khớp mục 4.

> Câu lệnh: *Làm giai đoạn 1 trong `Docs/ROADMAP.md` qua Unity MCP. Mỗi việc xong thì đánh dấu.*

---

## 2. Greybox

Trạng thái: 2A, 2B xong 2026-11-18 · 2C gần xong 2026-11-18 (màn 11: bot thua, chờ xử lý), chờ 👀

### 2A. Prefab tạm (ProBuilder)

Ghi chú: class khung (`BoardItem`, `Fish`, `Obstacle`→`Crate`/`Stone`/`Ice`, `Bucket`→`Basket`, `Boat`, `ItemView`→`FishView`) chỉ có field, chưa có luật — 2B viết tiếp. Component gốc của `LV_Base` (`LevelInfo`, `Board`…) gắn ở 2B.

- [x] `PF_FishVisual` (nested, khối tạm) → `PF_Fish` (collider, `Fish`) + 10 variant màu
- [x] `PF_Bucket` → `PF_Basket` → `PF_BasketSea`
- [x] `PF_Boat` (3 `Slot_*`) → `PF_Boat_Small` (2 `Slot_*`)
- [x] `PF_Crate` → variant các cỡ dùng trong 12 màn; `PF_Stone` → `_1x2`, `_1x3`; `PF_Ice`
- [x] `LV_Base` (cấu trúc ARCHITECTURE mục 5.1) + một màn thử trong `Scenes/Sandbox/`

### 2B. Gameplay (theo thứ tự, mỗi bước thử ngay trên màn thử)
- [x] `BoardItem` (lớp cha) → `Fish`; `Board` (tra ô, `CanExit`, `GetSchool`); `Current` (`DirAt`); `ItemView` + `FishView` tối giản (đặt vị trí ngay, chưa animation)
- [x] `Boat`, `Bucket`, `BucketSpawner` (luật sinh xô GAME_DESIGN mục 2; tham khảo `genBox`, `refill` trong `engine.js`)
- [x] `PlayerAction` → `TakeSchoolAction`; `TapInput`, `LevelSession`: chạm → cá lên xô → xô đầy → xô mới
- [x] `Obstacle` (lớp cha) → `Crate`, `Stone`, `Ice`; `Board` gọi `OnBucketFilled` khi xô đầy
- [x] `Basket` + `PourBasketAction`: đổ vào xô, thả ra biển, giỏ `seaOnly`
- [x] Xoay hướng sau N lượt + lưới an toàn (GAME_DESIGN mục 2, luật 8)
- [x] Hoàn tác (`Save`/`Load`); `HintFinder` (duyệt `PlayerAction`); `ClearAllFish`; thua khi hết nước; tính sao

👀 Người dùng chơi thử màn thử: đúng luật chưa?

**Kiểm tra kế thừa:** thử thêm một loại giả (ví dụ class con `Fish` không lấy được 1 lượt) mà không sửa `Board` — làm được là kiến trúc đạt, xong thì xoá. ✅ 2026-11-18: `StubbornFish` (override `CanTake`, `OnBucketFilled`) chạy đúng, không sửa `Board`; đã xoá.

### 2C. 12 màn + test
- [x] Dựng `LV_01`→`LV_12` từ `Docs/Reference/levels.js`; thêm vào `LevelCatalog`
- [x] Chế độ tức thì (bỏ animation) cho test
- [ ] `LevelPlaythroughTests`: bot tham lam thắng mọi màn; ghi tỉ lệ thắng bot ngẫu nhiên vào GAME_DESIGN mục 3 — đã viết test và ghi tỉ lệ; bot thắng 11/12, **màn 11 thua** (bản web cũng thua). Người dùng chọn giữ seed 113, xử lý cùng đợt cân bằng màn 4, 6, 11.

**Xong khi:** chơi hết 12 màn bằng hình tạm; test xanh; mọi file ≤ 300 dòng, Mechanic không chứa code hình.

👀 Người dùng chơi màn 1, 4, 5, 7, 8 (mỗi màn giới thiệu một cơ chế).

> Câu lệnh: *Làm giai đoạn 2A, rồi 2B từng bước; dừng ở mỗi 👀.*

---

## 3. Model

Trạng thái: **xong 2026-11-20** (người dùng duyệt) — 3.1 xong 2026-11-18 (làm lại cá, xô, giỏ 2026-11-19) · 3.2 xong 2026-11-20: thùng, đá, băng, khung, đồ trang trí, cầu vồng, tàu, hải âu. Làm thêm trong lúc đóng: khung mọi màn rộng tối thiểu 15 ô, màu đỉnh xuất sRGB, tranh tối đa 20×20 + `CameraFit`. Kiểm khi đóng: không còn `ProBuilderMesh` trong prefab/scene; script dài nhất 183 dòng; PlayMode 23/24 (màn 11 — lỗi cân bằng đã biết). **Chưa đạt "< 100k tam giác"** ở màn đông nhất (124 cá × 742 ≈ 92k + tàu, khung, vật cản ≈ 105–110k) → xử lý ở giai đoạn 4/6 (cá nhẹ khi xa / tắt Animator khi đứng yên, đo máy thật).

Mỗi model: dựng (Blender MCP) hoặc dọn (Meshy) → render vào `Blender/_Previews/` (camera ở phía +Y Blender = góc game) → 👀 duyệt → xuất → thay `Visual` trong prefab (không đổi cấu trúc prefab).

### 3.1 Cá, xô, giỏ — xong 2026-11-18

File nguồn: `Blender/Fish_v2.blend` (`SK_Fish`, `SM_FishMini`), `Blender/Props_v2.blend` (`SM_Bucket`, `SM_Basket`).

- [x] Kiểm tra hướng xuất lần đầu bằng khối có mũi tên (+Z, scale 1) — đạt sau khi tắt `bakeAxisConversion` trong `PR_Model_Models`; ghi ở `Blender/CLAUDE.md`
- [x] `SK_Fish` + 3 Action (duyệt kỹ nhất: dáng, mặt nạ màu) — 404 tam giác, đuôi ngang (người dùng chọn phương án B), clip `Fish_Idle/Swim/Fly` loop; đã thay vào `PF_FishVisual`. **Làm lại 2026-11-19 theo concept mới của người dùng:** cá khối vuông bo tròn kiểu đất sét, 742 tam giác (người dùng chọn 500–750), đuôi chẻ đứng, giữ rig/Action/mặt nạ; `Fish.blend` v1 đã xoá. Ảnh: `Blender/_Previews/SK_Fish_v2_*.png`
- [x] `SM_Bucket`, `SM_Basket`, `SM_FishMini` — xô 744, giỏ 764 (+ huy hiệu sóng 94) — **2026-11-19 làm lại theo concept người dùng:** xô kim loại 782, giỏ = xô gỗ 608 (+ huy hiệu 94), dải băng ~2/3 thân, ảnh `SM_Bucket_Basket_v2_*.png`; cá mini 130 tam giác (2026-11-19 làm lại cùng kiểu khối vuông: 200 tam giác, ảnh `SM_FishMini_v2_1.png`); nước xanh bên trong + dải băng màu cá (`Visual/Band`) theo góp ý người dùng; thay mesh trong `PF_Bucket`, `PF_Basket`, `PF_BasketSea`; `SM_FishMini` chờ giai đoạn 4 (cá bơi trong xô, hạt thắng). Nguồn: `Blender/Props_v2.blend`, `Blender/Fish_v2.blend`
- [x] (làm sớm từ giai đoạn 4) `SG_Fish` bản 1: đọc mặt nạ `Col` — vây sáng hơn, mắt trắng, con ngươi tối, ánh sáng giả; `M_Fish` + 10 variant đã dùng
- [x] Console sạch, PlayMode 23/24 (màn 11 thua — lỗi đã biết, chờ cân bằng màn), tài liệu + graphify cập nhật

### 3.2 Vật cản, khung, tàu, hải âu — xong 2026-11-20

- [x] `SM_Crate_*`, `SM_Stone_*` — 2026-11-19 theo concept người dùng, dạng mảnh ghép: thùng `SM_Crate_Cell` + `SM_Crate_Brace` (`Blender/Crates.blend`), đá `SM_Stone_A–D` + `SM_Stone_Bridge` (`Blender/Stones.blend`); đã ghép vào `PF_Crate` + 7 cỡ, `PF_Stone` + 4 cỡ (`M_Prop`). Ảnh: `Blender/_Previews/SM_Crate_v1_1.png`, `SM_Stone_v1_1.png`, `SM_Crate_Stone_InUnity_LV09.png`
- [x] `SM_IceCell` (+ `_B`) — 2026-11-19 theo concept người dùng (`Blender/Ice.blend`); đã thay khối ProBuilder trong `PF_Ice` và 59 ô băng ở 6 màn + `LV_Sandbox`. Ảnh: `Blender/_Previews/SM_IceCell_*.png`. `SG_Ice` bản 1 làm sớm (trong suốt, đọc màu + alpha từ `Col`), `M_Ice`; băng xanh đậm hơn nước, viền + nứt trắng
- [x] Khung lưới — 2026-11-19 theo concept người dùng: `SM_GridFrame_Rail4` (+ `Star`, `Weed`), `SM_GridFrame_Rail` (bù 1 m), `SM_GridFrame_Corner` (`Blender/GridFrame.blend`); đã thay khung ProBuilder trong 12 màn (16–24 thanh + 4 góc mỗi màn). Ảnh: `Blender/_Previews/SM_GridFrame_*.png`
- [x] Đồ trang trí ngoài khung — 2026-11-19 theo concept người dùng: `SM_Starfish`, `SM_Buoy` (`Blender/Decor.blend`), đã xuất `Art/Models/Decor/`. Ảnh: `Blender/_Previews/SM_Starfish_Buoy_*.png`
- [x] Đặt sao biển, phao quanh khung trong 12 màn (`Frame/Decor_*`, 3–6 món mỗi màn, rải theo góc dưới; màn hẹp thêm hai bên). 2026-11-20: mọi khung nới/căn về rộng 15 ô theo màn 3–4 (màn 1, 2 nới; màn 5 sửa lệch nửa ô), đồ trang trí hai bên của màn 1, 2 dời xuống dưới cạnh S. Ảnh: `Blender/_Previews/SM_Decor_InUnity_LV01.png`, `_LV09.png`
- [x] Cầu vồng — 2026-11-20: người dùng dùng Sprite 2D `Art/Textures/T_Rainbow.png` (thay cho mesh `SM_Rainbow`); đã chỉnh import, tạo `Prefabs/World/PF_Rainbow`; hiện ở giữa màn chơi, trong suốt 60%, quay về camera; thử ở màn 9 (`Blender/_Previews/T_Rainbow_InUnity_LV09.png`). Hiện dần + gắn `TL_Win` ở giai đoạn 4
- [x] `SM_Boat` — 2026-11-20 tự dựng theo concept người dùng (thay cho Meshy; `Blender/Boat.blend`), 4 993 tam giác: thân đỏ–kem–sọc xanh, boong gỗ, cabin mái xanh, cờ, bảng "Sunny" + 2 phao quay về camera, 2 ghế xếp + 2 cần câu to ở mạn phía camera, dây căng vắt qua khung (phao nổi ngay trong khung); con `SM_Boat_Flag`, `SM_Boat_RodA/B` để làm animation. Đã thay vào `PF_Boat` (đã xoá 5 khối ProBuilder cũ), `_boatGap` 2.4 → 5.06, clip `A_Boat_Idle` (cờ đung đưa, cần nhún lệch nhịp) + `AC_Boat` làm sớm từ giai đoạn 4. Ảnh: `Blender/_Previews/SM_Boat_*.png`
- [x] `SK_Gull` — 2026-11-20 tự dựng theo concept người dùng (thay cho Meshy; `Blender/Gull.blend`), 778 tam giác, rig 6 bone (thêm `WingTip.L/R` theo yêu cầu để vỗ cánh nhịp nhàng), `Gull_Flap` 16 khung + `Gull_Glide` 48 khung, đã xuất `Art/Models/Gull/SK_Gull.fbx` (clip đặt tên + loop). Prefab + Spline Animate ở giai đoạn 4. Ảnh: `Blender/_Previews/SK_Gull_*.png`

**Xong khi:** không còn khối ProBuilder trong prefab; tổng < 100k tam giác.

> Câu lệnh: *Làm giai đoạn 3.2 trong `Docs/ROADMAP.md` qua Unity MCP, bắt đầu với `SM_Crate_*`; gửi ảnh render cho mình duyệt trước khi xuất.*

---

## 4. Hình & phản hồi

Trạng thái: **xong 2026-11-23** (người dùng duyệt màu và cảm giác qua `Blender/_Previews/Phase4_Review_Sheet.png`, màn 1, 8, 12). Kiểm khi đóng: Console sạch, script dài nhất 247 dòng (`FishView`), PlayMode 48/48. Còn nợ sang sau: âm thanh, `FishTaken`, `Combo` (giai đoạn 6); bảng thắng nối vào Signal `SIG_ShowWinPanel`, banner hải lưu (giai đoạn 5); "< 100k tam giác" đo ở giai đoạn 6

- [x] Shader Graph: `SG_Fish` (mặt nạ màu — bản 1 2026-11-18: vây/mắt/con ngươi + ánh sáng giả; **bản 2 ✅ 2026-11-23**: bụng sáng, lưng đậm nhẹ, vảy cung mềm hai bên sườn — lần 1 lưng đậm làm mặt trên xỉn, vảy thành dấu "x" li ti → giảm lưng 0.12 → 0.05, vảy to/mềm hơn, chỉ ở sườn; ảnh `Blender/_Previews/Fish_v2_Macro.png`), `SG_Water` (✅ 2026-11-23, gộp luôn đáy biển — người dùng chọn, bỏ `SG_Seabed`), `SG_Ice`, `SG_Flag` (✅ 2026-11-23: cờ uốn sóng theo gió ở bước Vertex; ảnh `Flag_Sheet.png`), `SG_Ripple` (✅ 2026-11-22), `SG_Rainbow` (✅ 2026-11-23)

  - [x] Môi trường 4a, 2026-11-23: `SG_Water` + `Water.hlsl` (màu theo chiều dọc màn hình #42aefb → #92dff5, đáy cát nhìn xuyên 10%, vân sáng đáy loang theo mảng, sóng, bóng mây, vệt hải lưu theo global `_SF_CurrentDir`, lấp lánh), `M_Water`, `PF_Water` đặt ở `World/Water`. Lần 1 vân đáy to và đậm như bể bơi → giảm, mảnh hơn, loang theo mảng. Ảnh `Blender/_Previews/Water_v2_Sheet.png` (màn 1, 8, 12; lần 1: `Water_v1_Sheet.png`). Đợt môi trường chia (người dùng chọn 2026-11-23): 4a nước → 4b hải lưu (`CurrentView`: mũi tên mép thoát + đặt `_SF_CurrentDir`) → 4c tàu lắc, phao, vệt sóng → 4d hải âu + vệt gió. Người dùng duyệt, commit `4a5a446`
  - [x] Môi trường 4b, 2026-11-23: `CurrentView` trên `LV_Base` + con `CurrentArrows` (`SG_CurrentArrows`, `M_CurrentArrows`): dải mũi tên «« sát mép trong khung phía thoát, dải sáng chạy ra ngoài, nằm dưới cá; đặt global `_SF_CurrentDir` nên vệt trên mặt nước chạy theo hướng thoát; xoay/hoàn tác → mờ, sang mép mới, hiện lại. `FrameBuilder` thêm `Area` + `Built`. Đã thử màn 1 (←), 3 (→), 5 (←), 9 (↑ rồi xoay → sau 7 lượt). Ảnh `Blender/_Previews/Current_Sheet.png`, `Current_Zoom_Sheet.png`. PlayMode 48/48. Người dùng duyệt, commit `87b86bd`
  - [x] Môi trường 4c, 2026-11-23 (người dùng chọn thêm con `Rock`): `PF_Boat` thêm con `Rock` ở trục dọc qua hai phao, chứa `Visual` + `Slot_*` → tàu lắc (`AC_BoatRock`) mà xô, hình "Đầy!" lắc cùng boong, phao gần như đứng yên trên nước; `Boat` tìm `Slot_*` ở mọi cấp (không đổi luật). Phao chìm: lớp cộng `Bite` trong `AC_Boat` (cần A ở 3 s, cần B ở 7.2 s trong vòng 10 s) + Animation Event → `AnimationEventVfx` → gợn `VFX_BuoyRippleA/B`. Vệt sóng quanh thân: `VFX_Wake` (vòng elip lan ra, lặp). Lỗi gặp khi thử: vòng sóng sinh trước khi tàu dời chỗ (đổi sang Local); gợn gắn theo cần bị chìm dưới nước (chuyển sang `VFX/` cố định). Ảnh `Blender/_Previews/Boat_v2_Sheet.png` (màn 1, 8: lúc 0.3 s, lúc phao phải chìm 3.45 s, phóng to), `Boat_BuoyB_Sheet.png` (phao trái chìm + gợn). PlayMode 48/48. Người dùng duyệt, commit `cf4cc18`
  - [x] Môi trường 4d, 2026-11-23: `PF_Gull` (`AC_Gull` vỗ cánh ⇄ lượn, `RandomAnimatorStart` cho mỗi con lệch nhịp), `PF_Seagulls` ở `World/Seagulls`: 6 hải âu trên 3 đường Spline elip (Spline Animate) ở dải trống trên tàu và dưới khung, bay ra khỏi mép màn hình rồi quay lại — không bay qua xô/tranh. `VFX_Wind`: vệt gió trắng mờ (hạt Stretched Billboard từ Water_Bead, có Noise) lướt trái → phải. `CameraFit` thêm `_followers` (dời hải âu về giữa khung nhìn, scale theo cỡ camera) và **sửa lỗi có từ đợt 4c**: canh khung tính cả hạt (vòng sóng quanh tàu) nên camera thu nhỏ gần gấp đôi → nay bỏ qua `ParticleSystemRenderer`. Lần 1 hải âu bay ngang qua xô và tranh → dời đường bay. Ảnh `Blender/_Previews/Env_4d_Sheet.png` (màn 1, 8, 12), `Gulls_v2_Sheet.png`, `Env_wind.png`. PlayMode 48/48. 👀 chờ người dùng duyệt màu và cảm giác cả giai đoạn môi trường (màn 1, 8, 12)
  Thứ tự làm phần còn lại (người dùng chọn 2026-11-22): (1) cá bay → (2) xô → (3) vật cản → (4) môi trường → (5) thắng → (6) nối `GameEventListener` + rung camera; âm thanh để giai đoạn 6.
- [x] Animator: `AC_Fish` (✅ 2026-11-22: Idle/Swim/Fly, trigger `Swim`, `Fly`), `AC_Bucket` (✅ 2026-11-22: Receive, Pulse, Low + `AC_BucketGhost` Full), `AC_Obstacle` (✅ 2026-11-23: Idle/Hit/Break); clip Unity cho tàu lắc ✅ (`AC_BoatRock`, 2026-11-23), phao ✅ (lớp `Bite` trong `AC_Boat`), xô nhún ✅, huy hiệu ✅, "Đầy!" ✅ (`AC_Boat` + `A_Boat_Idle`: cờ + cần câu)
- [x] `FishView.FlyTo` hoàn chỉnh: bơi 1 ô → lặn → bật lên → bay vòng vào xô; `BucketView`, `ObstacleView`, `CurrentView`
  - [x] 2026-11-20: `FishView.FlyTo` bản 1 (coroutine, số liệu `GameConfig`, hoàn tác giữa chừng về dáng cũ, tắt collider khi bay) — đã thử Play Mode màn 1 (bay, vào xô, hoàn tác giữa chừng)
  - [x] Đợt 2, 2026-11-22: `BucketView` (trượt vòng cung từ Ramp, lớn dần từ cỡ Ramp; huy hiệu = số còn cần + cá đang bay tới, trừ khi cá rơi vào; nhún `Receive`; `Pulse` khi số đổi; nhịp `Low` khi ≤ 2), `BoatBucketsView` + `PF_BucketGhost` (xô đầy: chờ cá cuối → nảy, "Đầy!", sao to, xoay một vòng, POP; xô mới đợi chỗ trống rồi trượt vào), event `Bucket.Arrived`, `Boat.Departed/Restored` (không đổi luật), `GameConfig.BucketArriveTime`, `FishArriveTime`. Hoàn tác giữa chừng: hình xô đầy biến mất, xô về chỗ. Font tạm không có ✓ → chữ "Đầy!" (đổi khi có Nunito). Ảnh `Blender/_Previews/Bucket_Seq_0/2/3.png`. PlayMode 48/48.
    - Góp ý người dùng 2026-11-22: xô đầy bé đi khi vệt bay của cá chưa tan → giữ "Đầy!" nguyên cỡ thêm 0.3 s rồi mới bay lên (`BucketFullTime` 0.5 → 0.8), vệt bay sống ngắn lại; cá Idle khó thấy từ xa → lớp cộng `IdleBoost` trong `AC_Fish` (ảnh `Fish_IdleBoost_Sheet.png`, 4 khung cách 0.4 s).
    - Góp ý lần 2 (2026-11-22): xô vẫn bé khi cá đang bay → hình xô đầy chờ **theo sự kiện** (đếm từng cá rơi vào, không dùng giờ ước lượng); biến mất = xoay một vòng rồi POP (`VFX_Pop`: 26 bụi nước bung tròn + 12 sao), `BucketFullTime` 1.0. Đo theo khung hình màn 1: 8 cá rơi vào hết 0.73 s → hình bắt đầu diễn 0.76 s → chỗ trống 1.73 s → xô mới hiện 1.74 s. Sửa tham chiếu `_ghostPrefab` bị mất trên `PF_Boat`. Ảnh `Bucket_Pop_0–6.png`. PlayMode 48/48.
    - Góp ý lần 3 (2026-11-22): xô biến mất khi chờ cá → hình xô đầy **dùng lại** có cỡ 0 (Animator lấy tư thế cuối POP làm mặc định khi bật lại). Bật *Write Default Values On Disable* cho Animator của `PF_BucketGhost`, `PF_Bucket`, `PF_FishVisual`. Đo 9 lần dùng lại liên tiếp ở màn 1: cỡ luôn 2.2 khi chờ cá. Ảnh `Bucket_Reuse_0–1.png`. 👀 chờ người dùng duyệt
  - [x] Đợt 3, 2026-11-23: `ObstacleView` — trúng = `Visual` nhún theo Y + số nảy + vài mảnh vụn; vỡ/tan = phồng, bẹp + chìm, tắt `Visual`, `VFX_CrateBreak`/`VFX_IceBreak` (bụi nước + sao của `VFX_Pop` + mảnh dạng Mesh) phủ đúng vùng các ô, ẩn sau 1 s. Hình trễ `GameConfig.ObstacleHitDelay` 0.8 s để khớp lúc xô hiện "Đầy!" (luật vẫn trừ đếm ngay). Băng có sao lấp lánh lặp (`VFX_IceSparkle` trong `Visual/Block`). Mechanic chỉ thêm event `Obstacle.Hit` (Hit/Broken phát trước Changed). Đã thử màn 3 (thùng trúng 2→1, thùng 2×3 vỡ), màn 4 (băng 3 ô tan cùng lúc với thùng), hoàn tác giữa lúc đang vỡ và sau khi đã ẩn. Ảnh `Blender/_Previews/Obstacle_CrateHit_Sheet.png`, `Obstacle_CrateBreak_Sheet.png`, `Obstacle_IceBreak_Sheet.png`. PlayMode 48/48. 👀 chờ người dùng duyệt
  - [x] Đợt 1, 2026-11-22: `AC_Fish` (`Swim` khi bơi 1 ô, `Fly` khi bật lên; Idle lệch nhịp ngẫu nhiên, đặt lại khi hoàn tác), lặn = Splash + `VFX_Ripple` (`SG_Ripple`). Ảnh `Blender/_Previews/FishFly_Anim_1–4.png`, `FishFly_Ripple_v2_0–2.png` (chạy chậm ×0.1). PlayMode 48/48. 👀 chờ người dùng duyệt
- [x] VFX: Splash, Dive, Jet, Trail, Stars, IceBreak ✅, CrateBreak ✅ (2026-11-23, + `VFX_CrateHit`, `VFX_IceHit`, `VFX_IceSparkle`), Confetti ✅, WinFish ✅ (2026-11-23)
  - [x] 2026-11-20: atlas hạt `Art/Textures/T_VFX_Particles.png` (8 sprite: 4 giọt nước, 4 sao) từ concept người dùng
  - [x] 2026-11-20: `SG_Particle` + `M_VFX_Particle`; `VFX_Splash`, `VFX_Jet`, `VFX_Trail`, `VFX_Stars` (chỉ sao + Water_Bead) gắn vào `PF_Fish/VFX` — người dùng duyệt 2026-11-22 (`Blender/_Previews/FishFly_VFX_1.png`, `_2.png`); Dive = Splash + gợn `VFX_Ripple` (✅ 2026-11-22)
  - ⚠ `LevelPlaythroughTests.GreedyBotWins(10)` (màn 11) thua sau 21 nước — có sẵn từ trước (thử lại với `FishView` của HEAD vẫn thua), chưa sửa
- [x] Theo yêu cầu người dùng 2026-11-23: (a) atlas mới `T_CloudWind` (người dùng đưa vào, đổi tên từ `cloud_and_wind.png`, cắt 12 mây + 4 gió theo vùng alpha) — `VFX_Wind` đổi sang sprite gió, chỉ bay ở hai dải trống (trên tàu / dưới khung); 8 đám mây mờ (alpha 0.55) trôi chậm trái → phải ở hai dải đó, thấp hơn hải âu, không đè lên khung (Animator `AC_Cloud`, không code). (b) Cá bơi trong xô: `PF_BucketFish` (5 cá mini màu xô bơi vòng trên mặt nước, lệch nhịp) lồng vào xô, giỏ, hình "Đầy!"; `BucketFishView` mới, `BucketView`/`BucketGhostView` báo số cá (cá đang bay tới chỉ hiện khi rơi vào). Ảnh `Blender/_Previews/CloudWind_Sheet.png` (màn 8, 1, 12), `BucketFish_Sheet.png`, `Wind_v2.png`. PlayMode 48/48. 👀 chờ người dùng duyệt
- [x] Nối `GameEventListener` trên prefab (âm thanh tạm, hạt, animation, rung camera) — 2026-11-23: View phát `EV_BucketFilled` (hình "Đầy!"), `EV_BucketArrived`, `EV_ObstacleHit/Broken`, `EV_CurrentChanged` đúng lúc hình diễn ra, sau ≥ 1 khung hình (bot/Gợi ý mô phỏng không phát — đã đếm: 5 lần Gợi ý = 0 sự kiện, kể cả sát lượt xoay). `CameraShake` trên `Cameras` (xô đầy 1, vật cản vỡ 0.7); `PF_Boat` nghe xô đầy → tàu chòng chành (lớp cộng `Bump` của `AC_BoatRock`). Sửa thêm: `CurrentView` phát/nháy thừa lúc mở màn (khung dựng trước `Current.Init`). Âm thanh, `FishTaken`, `Combo` để giai đoạn 6 (người dùng chọn). PlayMode 48/48
- [x] Hệ thống màn dữ liệu + danh sách xô cố định + Level Editor (người dùng duyệt kế hoạch 2026-11-20; xong 2026-11-22)
  - [x] A — 2026-11-20: `LevelData` + `LevelKit` (`Config/LevelKit.asset`), `LevelBuilder` + `IceShape` dựng màn vào `LV_Base` lúc chạy, `FrameBuilder` tự dựng khung (khớp 100% thanh/cột góc 12 khung cũ), `BucketSpawner` lấy xô từ danh sách; chuyển 12 màn + Sandbox sang `Levels/Data/`; ghi danh sách xô (màn 11 seed 114). PlayMode **24/24** (màn 11 hết thua). Ảnh `Blender/_Previews/LevelData_LV12_seq.png`. Người dùng duyệt; đã xoá 12 prefab `LV_*` + `LV_Sandbox.prefab` + `LevelInfo` cũ (PlayMode vẫn 24/24)
  - [x] B — 2026-11-22: `LevelBot` (bot dùng chung test + công cụ), `BucketListSearch` (ghi dãy bằng bộ sinh → kiểm bằng danh sách → tỉ lệ bot ngẫu nhiên, kiểm sức chứa), Editor `BucketListTool` (`Search`/`Apply`/`VerifyAll`, menu *SunnyFishing → Bucket List*; mỗi khung hình một seed — chạy dồn làm Unity cạn bộ nhớ); test `BucketCapacityMatchesFish`. Màn 3, 5, 10 đổi seed theo mốc bản web (50 / 64 / 103): bot ngẫu nhiên 19→81%, 25→88%, 12→75%. PlayMode **36/36**
  - [x] C — Level Editor: nhập ảnh pixel PNG → bản đồ, sửa cá/vật cản trên lưới, giỏ, luật, kiểm lỗi, sinh danh sách xô, chơi thử, tạo `PIC_*` (người dùng chọn 2026-11-22: chia C1→C3, IMGUI EditorWindow, PNG trong suốt = nước)
    - [x] C1 — 2026-11-22: `LevelEditorWindow` (*Window → SunnyFishing → Level Editor*) + `LevelGridView`, `LevelMap`, `PixelImporter`, `ThumbnailExporter`, `LevelAssets`: mở/tạo màn, tô cá/nước, đổi cỡ, nhập PNG, xuất `PIC_*`, thêm vào Catalog, Undo. Kiểm: đọc→ghi `Rows` 12 màn giữ nguyên; nhập lại 12 `PIC_*` ra đúng tranh (màn 5: ảnh cũ thừa 1 cột trong suốt mỗi bên, nội dung khớp); màn tạm tạo → tô → xuất PIC (Sprite/Point/không nén qua Preset) → Undo, đã xoá. 👀 chờ người dùng thử cửa sổ
    - [x] C2 — 2026-11-22: chế độ Vật cản (`ObstacleTool`: thùng/đá theo cỡ prefab trong `LevelKit`, băng bấm từng cá, chọn/sửa/xoá, đổi cỡ tranh dời vật cản), cột phải `LevelSidePanel` (giỏ, luật, hiển thị, bộ sinh xô + bảng lỗi), `LevelValidator` (runtime) + test `LevelDataIsValid`. 12 màn hợp lệ (màn 6 cảnh báo 124 cá); màn tạm: validator bắt thùng đè cá, băng 2 ô / phủ nước, đá ở màn không xoay; dữ liệu cửa sổ ghi dựng đúng trong Play Mode (thùng 1×2, băng 3 ô); đã xoá màn tạm. PlayMode **48/48**. 👀 chờ người dùng thử
    - [x] C3 — 2026-11-22: khối Danh sách xô (`BucketListPanel`: Tìm seed / Kiểm danh sách → bảng xếp hạng + Ghi), ▶ Chơi thử; `LevelEditorPlay` tự mở scene Main + bật Play Mode rồi chạy việc chờ. Thử: Chơi thử từ Edit Mode mở đúng màn 9; Kiểm danh sách màn 10 = 75%; Tìm 3 seed màn 10 khớp bảng phần B; Ghi lại seed 103 cho đúng 14 xô cũ. PlayMode **48/48**. 👀 chờ người dùng thử cả cửa sổ
- [x] Hải âu + Spline Animate (✅ 2026-11-23, đợt 4d); dải mũi tên hải lưu (✅ 2026-11-23, đợt 4b); vệt gió (✅ đợt 4d)
- [x] Ramp hàng chờ — 2026-11-20: `SM_Ramp` (Kenney `ramp-wide`, `Blender/Ramp.blend`), `PF_Ramp` lồng trong `PF_Boat` dưới bên trái tàu, thu nhỏ 0.55 để không phân tâm; `QueueView` + `PF_QueueItem` hiện 2 xô/giỏ kế tiếp (đúng khi hàng chờ dịch và khi hoàn tác). Ramp **chỉ hiển thị**, không đổi luật/thứ tự ra xô (PlayMode giữ 23/24, màn 11 thua ở nước 21 như trước); hàng chờ có 0–2 xô theo bộ sinh xô. Đã thử "luôn đủ 2 xô" bằng xô mù dự phòng → bot thua màn 3, 6 → bỏ. Ảnh: `Blender/_Previews/SM_Ramp_1.png`, `SM_Ramp_InUnity_LV02_labels.png`, `SM_Ramp_InUnity_LV08_SmallBoat.png`. Xô trượt từ Ramp lên tàu: ✅ 2026-11-22 (đợt 2)
- [x] Camera vừa mọi cỡ lưới — làm sớm 2026-11-20 bằng `CameraFit` (thay Cinemachine + Target Group); thử màn 1 và lưới giả 22×22 (`Blender/_Previews/CameraFit_Fake22.png`). Còn chỉnh `_topReserve`/`_bottomReserve` khi có HUD + nút thật
- [x] `TL_Win` (cầu vồng giữa màn chơi trong suốt, cá nhảy, Signal → thắng) — 2026-11-23 (người dùng chọn shader `SG_Rainbow` thay vì UI Image): `WinSequence` = PlayableDirector + `TL_Win` 7 s: cầu vồng hiện dần chân phải → chân trái (0.2–1.6 s, mép quét sáng), 18 cá mini 6 màu nhảy khỏi mặt nước có gợn + bắn nước (0.4–3.8 s), pháo giấy sao (3.4 s), Signal `SIG_ShowWinPanel` lúc 3.8 s (bảng thắng nối ở giai đoạn 5). EV_LevelWon → Play, EV_LevelStarted → Stop (tắt lại hết). `WinSequence` đi theo khung nhìn (CameraFit). Lỗi gặp khi thử: Control track không chạy hạt con → đổi sang Activation + Play On Awake; cá vừa sinh đã chạm mặt phẳng va chạm → nâng điểm sinh 0.35 m, bán kính va chạm 0.01. Ảnh `Blender/_Previews/Win_Sheet.png` (màn 1: 0.8–4.3 s), `Win12_Sheet.png` (màn 12). PlayMode 48/48. 👀 chờ người dùng duyệt

**Xong khi:** ảnh Game view khớp GAME_DESIGN mục 4.

👀 Người dùng duyệt màu và cảm giác qua ảnh chụp màn 1, 8, 12.

---

## 5. UI

Trạng thái: chưa bắt đầu

- [ ] `Hud`: menu, tên màn, cá còn lại, banner hải lưu + đếm lượt, Hoàn tác / Gợi ý / Chơi lại
- [ ] `LevelSelect`: `LevelButton` theo `LevelCatalog`, ảnh `PIC_*`, sao, khoá
- [ ] `Win` (ruy-băng, sao bật lần lượt, ảnh tranh, thống kê), `Lose`, `Tutorial` (theo `LevelData.Tutorials`)
- [ ] `SaveData`: mở khoá, sao, hướng dẫn đã xem
- [ ] `SafeArea`, font Nunito đủ dấu, Animator Show/Hide cho panel

**Xong khi:** menu → chơi → thắng → màn sau; tắt mở lại vẫn giữ tiến độ.

👀 Người dùng duyệt bố cục trên Game view 1080×1920 và một máy tai thỏ.

---

## 6. Game feel & thiết bị

Trạng thái: chưa bắt đầu

- [ ] Chạm liên tục khi cá đang bay; rút ngắn đường bay
- [ ] Combo xô đầy liên tiếp: `EV_Combo`, tiếng cao dần, hiệu ứng mạnh dần
- [ ] Âm thanh thật cho mọi sự kiện (`RandomSound`), Audio Mixer
- [ ] Rung khi xô đầy / vật cản vỡ
- [ ] Build Android development; Profiler; đạt 60 fps máy tầm trung
- [ ] Chỉnh cỡ cá ở lưới 15 cột, độ rõ hướng hải lưu, độ đậm màu trên máy thật

**Xong khi:** 60 fps trên máy thật.

👀 Người dùng chơi trên điện thoại.

---

## 7. Mở rộng

Trạng thái: chưa bắt đầu · Thứ tự theo GAME_DESIGN mục 5 · Cách làm: ARCHITECTURE mục 11

- [ ] A. Bánh lái (người chơi xoay hướng, giới hạn lần)
- [ ] A. Xoáy nước cục bộ (`PF_Whirlpool`)
- [ ] B. Màn ô mục tiêu đổ đúng màu (`PF_TargetCell` + `FillTargets`)
- [ ] Cân bằng lại màn 4, 6, 11
- [ ] D. Booster: lưới quăng, mồi câu, thêm cần câu
- [ ] D. Thủy cung sưu tầm tranh, xu
- [ ] D. Ô ẩn, khoá–chìa

Mỗi mục: 👀 người dùng chốt thiết kế (cập nhật GAME_DESIGN) trước khi làm.
