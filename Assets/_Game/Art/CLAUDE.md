# Quy tắc Art trong Unity

## Màu (đã chốt — GAME_DESIGN mục 4)

- Tươi, sáng, rõ nét; nước xanh da trời; không tối, nhợt, nâu, "bẩn". Màu cá tách bạch.
- Màu cá lấy từ `FishColor`; không gõ hex trong shader/material khác.
- Không tone mapping, bloom, rim light, clearcoat. Shader cá/nước: Unlit + ánh sáng giả trong Shader Graph.

## Model

- FBX trong `Models/` là sản phẩm xuất từ `Blender/`; sửa ở Blender rồi xuất lại. Import settings do **Preset Manager** áp theo thư mục.
- Không import material/camera/light từ FBX; material gán trong prefab.

## Material & Shader

- Chỉ **Shader Graph** (`SG_*`). Thuộc tính `_PascalCase`.
- Cá: `M_Fish` gốc (`SG_Fish`) → **Material Variant** `M_Fish_<Mã>` mỗi màu (chỉ override `_BaseColor`). Sửa chung ở gốc. Variant lưu shader riêng: đổi shader của `M_Fish` thì gán lại shader cho cả 10 variant.
- Đồ vật (xô, giỏ; sau này thùng, đá, tàu): `M_Prop` (`SG_Prop`) lấy màu thật từ Color Attribute `Col` tô trong Blender × `_BaseColor` (trắng); phần nhận màu cá (dải băng) đổi `_BaseColor` bằng `MaterialPropertyBlock`. Không tạo material màu riêng cho từng vật. Vật trong suốt (băng): `M_Ice` (`SG_Ice`), alpha lấy từ `Col.a`.
- Giá trị toàn cục (hướng hải lưu) đặt bằng `Shader.SetGlobal*` chỉ trong `Current`.
- Không tạo material bằng code lúc chạy (giữ SRP Batcher). Vật ít (xô) mới dùng `MaterialPropertyBlock`.

## Animation

- Code điều khiển animation chỉ nằm trong file **View** (`FishView`, `BucketView`…), không trong Mechanic.

- Sinh vật (cá, hải âu): Action Blender → clip trong FBX. Đồ vật (tàu lắc, phao, xô nhún, huy hiệu nảy, "Đầy!"): clip tạo trong Unity, `Animations/A_*`.
- Animator ít tham số: `Energy` (float) + trigger động từ (`Swim`, `Fly`, `Arrive`, `Receive`, `Full`, `Hit`, `Break`, `Hint`, `Show`, `Hide`). Thêm tham số → ghi vào ARCHITECTURE mục 5.2.
- Clip được phép bật/tắt GameObject con và đổi thuộc tính material — dùng thay code.
- Animator trên đối tượng bị ẩn giữa chừng rồi dùng lại (cá, xô, hình xô đầy, mọi thứ trong kho dùng lại) phải bật **Write Default Values On Disable** — không thì lần bật lại Animator lấy tư thế lúc bị ẩn (ví dụ cỡ 0 sau POP) làm mặc định.
- Chuỗi thắng: `Timeline/TL_Win`; mốc hiện bảng thắng là Signal.

## VFX

- **Particle System** (không VFX Graph). Prefab `VFX_*`, Play On Awake tắt; gọi `Play()` từ UnityEvent.
- ≤ ~200 hạt mỗi hiệu ứng; atlas chung `Textures/T_VFX_Particles` + material `VFX/M_VFX_Particle` (`SG_Particle`). **Hạt chỉ dùng các sao và `Water_Bead`** (ô 2, 4–7 của lưới 4 × 2); giọt khác trong atlas không dùng. Gợn nước làm bằng `SG_Ripple`, không bằng hạt. Vệt bay cá: giọt màu biển + sao nhỏ. Ngoại lệ: vệt gió dùng sprite `SPR_Wind_*` của atlas `Textures/T_CloudWind` (material `VFX/M_VFX_CloudWind`); mảnh vật cản vỡ là hạt **Mesh** (`SM_Crate_Cell`/`SM_Crate_Brace` + `M_Prop`, `SM_IceCell` + `M_Ice`), không cần sprite mới.
- Hạt gắn trên prefab đặt trong con `VFX/` **tắt sẵn** (nhiều cá → không tốn gì khi đứng yên); View bật khi cần. Ngoại lệ: vật cản ít nên `VFX/` để bật (hạt chỉ phát khi `Emit`/`Play`); sao lấp lánh của băng lặp sẵn trong `Visual/Block`.

## Hiệu năng

< 100k tam giác, < 100 draw call, texture ≤ 512, nén ASTC. Ngoại lệ (người dùng duyệt 2026-11-25): dải bối cảnh `T_Scenery_*` 1024×512 vì trải hết bề ngang màn hình. Kiểm bằng Frame Debugger khi thêm shader/material.
