# Quy tắc prefab (gồm UI)

Danh sách prefab: ARCHITECTURE mục 5.

## Cấu trúc

- **Một prefab gốc cho mỗi loại (mỗi class)**: `PF_Fish`, `PF_Crate`, `PF_Stone`, `PF_Ice`, `PF_Bucket`, `PF_Boat`… **Biến thể** (màu, kích thước, số liệu) là **Prefab Variant**, tối đa 2 tầng. Không copy prefab rồi sửa.
- Phần hình dùng chung giữa các loại là **nested prefab** (ví dụ `PF_FishVisual` trong mọi prefab cá) → loại cá mới tái dùng hình, sửa hình một chỗ.
- Gốc prefab mang cặp **Mechanic + View** (`Fish` + `FishView`). Con chuẩn: `Visual` (nested: mesh + Animator), `VFX/`, `Audio/`, `Label` (TMP). Thay mesh từ Blender = thay trong `Visual`.
- Loại mới: tạo prefab gốc mới theo đúng con chuẩn trên, không làm variant của loại khác (variant không đổi được class).
- Collider đặt đúng Layer (`Fish`, `Bucket`) để `TapInput` raycast; không dùng collider cho thứ không chạm được.
- Phản hồi của prefab nối bằng `GameEventListener` / UnityEvent ngay trên prefab (ví dụ `PF_Bucket` nghe `Full` → `VFX/Stars.Play`, `Audio/Full.Play`).
- Pivot: cá ở tâm thân; xô, vật cản, khung ở tâm đáy. 1 ô lưới = 1 m. Vật nhiều ô: gốc ở tâm đáy ô gốc (x, z nhỏ nhất), `Cells` trải theo +x, +z.

## Sửa qua Unity MCP

- Công cụ (`rql-mutate`): sinh instance `editor | call InstantiatePrefab(path, {...})`; component `call AddComponent("Type")` rồi `set`; sửa asset prefab `editor | call OpenPrefab(path)` → `prefab | recurse children | ...` → `ClosePrefab()`; lưu thành prefab `call SaveAsPrefab(path)` (trên instance = Prefab Variant); lặp nhiều → một lệnh với `range(...)` hoặc danh sách literal. Nối UnityEvent mà RQL chưa làm được → `script-execute` (chạy một lần, không lưu code).
- Sửa asset prefab (prefab mode), không sửa instance trong scene rồi quên Apply.
- Override trên instance chỉ khi có chủ đích (ví dụ vị trí cá trong prefab màn); không override field logic ở instance.
- Sau khi sửa: `screenshot-isolated` / `screenshot-game-view` kiểm tra, `rql-query` `console | where logType == "Error"`.
- Đổi cấu trúc con của prefab gốc → kiểm tra mọi variant còn đúng.

## UI (uGUI)

- `PF_UI` gồm các panel prefab: `Hud`, `LevelSelect`, `Win`, `Lose`, `Tutorial`. Mỗi panel một prefab con.
- Nút nối **OnClick trong Inspector** thẳng vào `LevelSession` (`Undo`, `Hint`, `Restart`, `Next`…). Không viết script chỉ để bắt click.
- Hiện/ẩn, nảy, sao bật lần lượt: Animator trên panel (trigger `Show`/`Hide`), không tween bằng code.
- Canvas Scaler: Scale With Screen Size, 1080×1920, match 0.5; `SafeArea` cho Hud. Font Nunito (TMP font asset đủ dấu tiếng Việt). Vùng chạm ≥ 120 px.
- Thẻ chọn màn: prefab `LevelButton`, `LevelSelectView` sinh theo `LevelCatalog`.
