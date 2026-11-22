# Quy tắc màn chơi

Mỗi màn là **một asset `LevelData`** trong `Levels/Data/LV_XX_Name.asset` (đổi 2026-11-20; trước là prefab variant của `LV_Base`). Lúc chạy `LevelLoader` sinh prefab chung `LV_Base`, `LevelBuilder` dựng cá/vật cản/giỏ, `FrameBuilder` dựng khung gỗ. Cấu trúc và field: ARCHITECTURE mục 5.1. Luật và thông số: GAME_DESIGN mục 2–3.

## Thêm / sửa màn

1. Mở *Window → SunnyFishing → Level Editor*: **Mới…** hoặc **Nhập PNG…** (ảnh pixel ≤ 20×20, 1 px = 1 cá, trong suốt = nước) → lưu vào `Levels/Data/`, tên theo số + tên tranh tiếng Anh. Tô sửa trên lưới, **Xuất PIC_\*** tạo ảnh menu, **Thêm vào Catalog**. Chế độ **Vật cản** đặt thùng/đá/băng; cột phải sửa giỏ, luật, hiển thị và **liệt kê lỗi** (`LevelValidator`) — sửa hết lỗi đỏ trước khi ghi danh sách xô.
2. `Rows`: bản đồ chữ từ trên xuống, **gồm 1 ô nước viền** quanh tranh. `.` = nước, chữ cái = mã `FishColor` (R O Y G B P K W N C). Tranh tối đa **20×20** (lưới 22×22); màn thường 13–16 cột. Trên ~115 cá: báo người dùng (ngân sách tam giác).
3. `Obstacles`: ô gốc tính theo lưới của `Rows` (0,0 = góc dưới trái), ưu tiên ô nước ngay trước cá theo hướng thoát. Thùng/đá ghi `Size` (phải có prefab cỡ đó trong `Config/LevelKit`); băng ghi `Cells` (phủ 3–6 cá cùng màu), số đếm hiện ở ô đầu. Đá chỉ ở màn có xoay.
4. `Baskets`: thứ tự = thứ tự vào tàu.
5. Luật: prefab tàu, hướng hải lưu, số lượt mỗi lần xoay; hiển thị: tên, ảnh `PIC_*`, thẻ hướng dẫn.
6. `Buckets`: danh sách xô cố định. Ghi bằng công cụ — không gõ tay. Trong Level Editor: khối **Danh sách xô** → **Tìm seed** (tự bật Play Mode) → chọn seed theo độ khó mong muốn trong bảng → **Ghi**; **▶ Chơi thử** để chơi màn đang sửa. Qua MCP: Play Mode scene `Main`, `script-execute` `SunnyFishing.Editor.BucketListTool.Search(<chỉ số màn>, <seed đầu>, 15)` → chờ Console `[BucketList] xong` → đọc `BucketListTool.Report` → chọn seed theo độ khó mong muốn → `Apply(<chỉ số màn>, <seed>)`. Không thử quá nhiều seed trong một lần gọi tự viết (mỗi seed dựng ~19 màn). Danh sách trống thì màn chạy bằng bộ sinh theo trạng thái (chỉ để ghi danh sách).
7. Thêm vào `Config/LevelCatalog`.

- Khung gỗ, căn giữa, camera đều tự động — không chỉnh theo màn.
- `Pictures/PIC_*.png`: ảnh thu nhỏ cho menu (1 px = 1 cá, đúng màu palette), import dạng Sprite, Point filter, không nén.
- Không sửa `LV_Base` khi chỉ cần đổi một màn. Không tạo prefab màn mới.

## Sau khi thêm/sửa

- Chạy `LevelPlaythroughTests`: bot tham lam phải thắng với danh sách xô đã lưu; ghi tỉ lệ thắng bot ngẫu nhiên. Màn sau nên khó hơn màn trước, trừ màn "nghỉ" có chủ đích.
- Đổi bản đồ / vật cản / giỏ → ghi lại danh sách xô rồi chạy lại test.
- Cập nhật dòng tương ứng ở bảng màn GAME_DESIGN mục 3.
