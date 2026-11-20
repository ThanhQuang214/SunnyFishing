# Quy tắc Blender

File nguồn model. Unity chỉ thấy FBX xuất ra `Assets/_Game/Art/Models/`. Danh sách model, loại, bone/action, ngân sách tam giác: ARCHITECTURE mục 9.

## Thiết lập chung

- Blender 5.1+ (Blender MCP chính thức yêu cầu 5.1+). Đơn vị Metric, Unit Scale 1.0. **1 m = 1 ô lưới.**
- Kích thước tham chiếu: cá khối vuông bo tròn — thân 0.60 × 0.50 × 0.58 (dài × cao × rộng), cả vây/đuôi 0.83 × 0.675 × 0.82; đặt gốc ở tâm thân. Cá mini = 0.3 lần cá. Nguồn: `Fish_v2.blend`. Xô, vật cản, khung đặt gốc ở **tâm đáy**.
- Hướng: mặt trước của vật nhìn về **−Y** (Front View, Numpad 1) → vào Unity nhìn về +Z. Cá: đầu hướng −Y.
- **Camera game nhìn về +Z nên thấy mặt −Z của vật = phía +Y trong Blender.** Chi tiết cần quay về người chơi (huy hiệu, nhãn) đặt ở +Y; chi tiết không được che (quai xô) đặt ở −Y. Ảnh duyệt góc game: camera ở phía +Y, nghiêng 47°, nhìn về −Y.
- Apply toàn bộ Rotation & Scale trước khi xuất (Ctrl+A).
- Low-poly, shading mượt bằng Shade Auto Smooth; bo cạnh bằng Bevel modifier (apply khi xuất). Không subdivision nặng.

## Màu bằng Color Attribute (không texture)

- Mỗi model có Color Attribute tên `Col` (Face Corner, Byte Color).
- Cá dùng kênh làm **mặt nạ** cho `SG_Fish` (màu thật do palette ở Unity quyết định):
  - **R** = vây (1 ở vây, 0 nơi khác)
  - **G** = lòng trắng mắt
  - **B** = con ngươi
  - thân = (0,0,0). Tách cạnh giữa các vùng để giá trị không bị nhoè.
- Đồ vật (tàu, thùng, đá, xô): tô màu thật vào `Col`, chọn tông theo GAME_DESIGN mục 4.
- Xuất FBX với Vertex Colors = **sRGB** (đổi 2026-11-20): Unity hiện byte màu đỉnh y như lưu (`SG_Prop`/`SG_Ice` không đổi hệ màu), nên xuất Linear làm màu trung bình tối hẳn đi (xám `6F8094` → `29374C`). Mặt nạ cá 0/1 xuất kiểu nào cũng như nhau; alpha của `Col` (băng) giữ nguyên. Đã chuyển exporter của Props_v2, Crates, Stones, Ice, GridFrame, Decor, Boat, Gull; `Fish_v2` (mặt nạ) chưa cần đổi.

## Collection & xuất

- Mỗi asset một Collection, tên = tên asset Unity (`SK_Fish`, `SM_Crate_2x2`). Mỗi asset một đối tượng gốc tên giống Collection.
- Mỗi Collection có **Collection Exporter → FBX**, đường dẫn `//../Assets/_Game/Art/Models/<Nhóm>/<Tên>.fbx`.
- Cài đặt FBX: Selected Objects off (exporter tự lấy Collection), Apply Scalings = FBX All, Forward = −Z, Up = Y, **Apply Transform** bật, Mesh + Armature, Add Leaf Bones tắt, Bake Animation bật, All Actions bật, NLA Strips tắt (tránh clip trùng).
- Thêm exporter bằng code: `bpy.ops.collection.exporter_add(name="IO_FH_fbx")` trong `context.temp_override(collection=...)`. Cảnh báo `does not support blend relative "//"` khi gán `filepath` là vô hại — Collection Exporter vẫn giải đường dẫn tương đối đúng.
- **Đã kiểm (2026-11-18, Blender 5.2.3):** với cài đặt trên, preset Unity `PR_Model_Models` phải **tắt `bakeAxisConversion`** (Blender đã đổi trục trong dữ liệu; bật thêm ở Unity sẽ lật thành −Z). Kết quả: mặt −Y trong Blender → +Z trong Unity, rotation (0,0,0), scale (1,1,1).
- Xuất bằng `File → Export All Collections`. Không dùng script Python để xuất.
- Không để camera, light, object nháp trong Collection xuất. Đồ nháp để trong Collection `_WIP` (không có exporter).

## Rig & Action

- Rig tối giản: cá 3 bone (`Root`, `Body`, `Tail`), hải âu 6 bone (`Root`, `Body`, `Wing.L` → `WingTip.L`, `Wing.R` → `WingTip.R`; khớp gập ở giữa cánh, weight chuyển dần để cánh uốn như sóng khi đầu cánh trễ pha). Không IK, không constraint khi xuất.
- Action tên `<Đối tượng>_<Động tác>` (`Fish_Idle`, `Fish_Swim`, `Fish_Fly`, `Gull_Flap`, `Gull_Glide`); khung đầu = khung cuối để lặp mượt; 24 fps.
- Mỗi Action dùng Fake User để không mất khi lưu.
- Đồ vật chỉ lắc/nhún (tàu, phao, xô) **không** làm Action ở đây — làm clip trong Unity.

## Làm việc qua Blender MCP (server chính thức của Blender Lab)

Server chính thức chỉ có công cụ xem, tra tài liệu, chụp/render và chạy Python — **không** có công cụ dựng hình hay xuất file riêng. Mọi thao tác dựng làm bằng `execute_blender_code`, nên phải tra API trước và làm từng bước nhỏ.

| Việc | Công cụ |
|---|---|
| Đúng file chưa, đã lưu chưa | `get_blendfile_summary_path_info` |
| Trong scene có gì | `get_objects_summary` (cây Collection + object), `get_blendfile_summary_datablocks` |
| Chi tiết một object | `get_object_detail_summary` (`name`) |
| Tra API trước khi viết code | `get_python_api_docs` (`identifier`, hỗ trợ `bpy.ops.mesh.*`), `search_api_docs`, `search_manual_docs` |
| Dựng / sửa | `execute_blender_code` |
| Nhìn kết quả | `jump_to_view3d_object_by_name` → `get_screenshot_of_area_as_image`; bố cục cửa sổ: `get_screenshot_of_window_as_json` |
| Ảnh duyệt cho người dùng | `render_thumbnail_to_path` / `render_viewport_to_path` → `Blender/_Previews/<Tên>_<n>.png` |
| Kiểm file khác mà không mở | các công cụ `*_for_cli` (`blend_file`), ví dụ `get_blendfile_summary_missing_files_for_cli` |

### Thứ tự làm việc

1. **Xem trước:** `get_blendfile_summary_path_info` + `get_objects_summary`. Sai file `.blend` hoặc file có thay đổi chưa lưu không phải của mình → dừng, hỏi.
2. **Tra API:** API Blender đổi giữa các bản — trước khi dùng một toán tử/thuộc tính chưa chắc, tra bằng `get_python_api_docs` hoặc `search_api_docs`. Không viết bpy theo trí nhớ.
3. **Làm từng bước nhỏ:** mỗi lần `execute_blender_code` chỉ một việc (tạo thân, thêm vây, tô `Col`, thêm bone…), đặt tên đúng quy ước ngay từ đầu, code ngắn dễ đọc. Không gửi một đoạn dài dựng cả model.
4. **Tự kiểm tra bằng ảnh:** sau mỗi bước chính, `jump_to_view3d_object_by_name` rồi `get_screenshot_of_area_as_image` (góc Front + góc nghiêng ~47° giống camera game), so với GAME_DESIGN mục 4: dáng cá, màu tươi, không tối/bẩn.
5. **Duyệt:** xong một model → `render_thumbnail_to_path` vào `Blender/_Previews/`, gửi người dùng duyệt trước khi sang model kế tiếp.
6. **Kiểm số liệu:** `get_object_detail_summary` — số tam giác trong ngân sách, kích thước, có Color Attribute `Col`, Action đúng tên.
7. **Lưu & xuất:** lưu `.blend` (thay đổi lớn → `<Tên>_v2.blend`). Xuất bằng **Collection Exporters**: tra tên toán tử "export all collections" qua `search_api_docs` rồi gọi nó bằng `execute_blender_code`. Không tự viết lệnh xuất FBX với tham số riêng — cài đặt xuất nằm trong exporter của từng Collection.
8. **Sang Unity:** Unity MCP kiểm tra FBX vừa import (scale 1, hướng +Z, clip) và cập nhật prefab.

### Không làm

- Không tự tải model/texture từ nguồn ngoài. Model AI chỉ nhận từ **Meshy do người dùng tạo trên web** và đặt trong `_Imports/`, cho các asset có cột Nguồn = "Meshy web" ở ARCHITECTURE mục 9.
- Không xoá Collection, Action, object không do mình tạo trong phiên này.
- Không đổi Unit Scale hay cài đặt exporter của Collection đã có khi chưa hỏi.
- Không chạy code sửa scene qua `*_for_cli` (chỉ dùng để xem); sửa luôn làm trên phiên Blender đang mở để người dùng thấy và Ctrl+Z được.

## Model từ Meshy (người dùng tạo trên web)

File gốc: `Blender/_Imports/<Tên>/*.glb` (+ `prompt.txt`). **Không sửa, không xoá** file trong `_Imports/`. Các bước Claude làm qua Blender MCP, mỗi bước một lần `execute_blender_code`, chụp ảnh kiểm tra sau mỗi bước:

1. **Nhập:** mở `.blend` đích (ví dụ `Boat.blend`), nhập GLB vào Collection `_WIP`.
2. **Gom & dọn:** gộp các mảnh thành một object (trừ phần cần chuyển động riêng, ví dụ cánh hải âu), xoá camera/light/empty thừa, Merge by Distance, sửa normal.
3. **Đặt chuẩn:** gốc ở tâm đáy, mặt trước nhìn −Y, scale theo kích thước thật trong game (tàu rộng gần bằng lưới 15 ô), Apply Rotation & Scale.
4. **Giảm mặt:** Decimate (Collapse) tới ngân sách trong ARCHITECTURE mục 9; giữ silhouette, ưu tiên giảm ở mặt dưới/mặt khuất.
5. **Màu:** tạo Color Attribute `Col`, **bake Diffuse (Color) từ texture gốc sang `Col`** bằng Cycles; sau đó chỉnh màu `Col` cho khớp bảng màu/định hướng (tươi, không tối/bẩn, tàu đỏ–trắng–sọc xanh). Xoá image texture và material gốc.
6. **Rig (nếu cần):** rig tay theo quy ước bên trên, weight paint, tạo Action. Meshy không rig được động vật.
7. **Hoàn tất:** đổi tên theo quy ước, chuyển từ `_WIP` sang Collection asset, gắn Collection Exporter, render ảnh duyệt, rồi xuất như model tự dựng.

Kết quả không đạt (méo, quá nhiều chi tiết vụn, giảm mặt hỏng dáng) → báo người dùng và đề xuất prompt mới, không cố sửa tay quá nhiều.

## Kiểm tra trước khi bàn giao

- Lần đầu thiết lập exporter: xuất một khối có mũi tên, xác nhận trong Unity mũi tên chỉ +Z, scale (1,1,1), rotation (0,0,0).
- Số tam giác trong ngân sách (Statistics overlay).
- Mở prefab trong Unity xem mặt nạ màu cá hiển thị đúng vùng.
- Không ghi đè `.blend` khi chưa được yêu cầu — lưu bản mới `<Tên>_v2.blend` nếu thay đổi lớn.
