# Quy tắc màn chơi

Mỗi màn là **một prefab** `LV_XX_Name.prefab`, variant của `LV_Base`. Cấu trúc và field: ARCHITECTURE mục 5.1. Luật và thông số: GAME_DESIGN mục 2–3.

## Dựng màn (qua Unity MCP)

1. Tạo Prefab Variant của `LV_Base`, đặt tên theo số + tên tranh tiếng Anh.
2. Đặt `PF_Fish_<Màu>` dưới `Fish/`, toạ độ **x, z nguyên** (y = 0, độ cao cá do prefab lo). Lưới = tranh + 1 ô nước viền; tranh tối đa **20×20** (lưới tới 22×22; màn thường nên 13–16 cột). Camera tự vừa khung + tàu nên không cần chỉnh camera theo màn. Màn trên ~115 cá: báo người dùng (ngân sách tam giác).
3. Vật cản dưới `Obstacles/` trên ô nước, ưu tiên ngay trước cá theo hướng thoát; đá chỉ ở màn có xoay. Băng phủ 3–6 cá cùng màu.
4. Giỏ dưới `Baskets/`, thứ tự con = thứ tự vào tàu.
5. Điền `LevelInfo` (tên, ảnh `PIC_*`, prefab tàu), `Current`, `BucketSpawner`.
6. Dựng `Frame` **rộng tối thiểu 15 ô** (phao câu của tàu phải rơi trong khung): lưới ≤ 15 cột → cột góc W/E ở tâm ngang `Board.Bounds` (cá ±1 ô, gộp vật cản) ± 7.575; lưới rộng hơn → khung ôm sát lưới, cột góc cách tâm ô ngoài cùng 0.575 như cạnh S/N. Cạnh S/N luôn cách tâm ô ngoài cùng 0.575. Cạnh S/N chép mẫu thanh của màn 3, cạnh W/E bù theo chiều cao; đồ trang trí chỉ đặt dưới cạnh S. Chi tiết: ARCHITECTURE mục 5.1 (`Frame`).
7. Thêm vào `Config/LevelCatalog`.

- Port 12 màn web: đọc tranh và thông số trong `Docs/Reference/levels.js`; sinh cá bằng một lệnh `rql-mutate` (danh sách `[prefab, [x, 0, z]]` | `call editor.InstantiatePrefab(...)` vào `Fish/` của prefab màn đang mở); chụp `screenshot-isolated` (`cameraView="Top"`) so với tranh. Không viết công cụ Editor chỉ để làm việc này.
- Sửa tay: kéo thả / nhân bản cá trong Scene view với grid snapping 1 m (tuỳ chọn Tile Palette + GameObject Brush).
- `Pictures/PIC_*.png`: ảnh thu nhỏ cho menu (1 px = 1 cá, đúng màu palette), import dạng Sprite, Point filter, không nén.

## Sau khi thêm/sửa

- Chạy `LevelPlaythroughTests`: bot tham lam phải thắng; ghi tỉ lệ thắng bot ngẫu nhiên. Màn sau nên khó hơn màn trước, trừ màn "nghỉ" có chủ đích.
- `seed` cố định; đổi seed = đổi độ khó → chạy lại test.
- Cập nhật dòng tương ứng ở bảng màn GAME_DESIGN mục 3.
- Không sửa `LV_Base` khi chỉ cần đổi một màn.
