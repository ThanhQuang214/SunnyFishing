# Sunny Fishing — Unity 2022.3.62f + URP 14

Game giải đố casual màn hình dọc: tranh pixel làm từ cá, chạm đàn cá để chúng bơi theo hải lưu vào xô trên tàu.

## Đọc trước

- `Docs/GAME_DESIGN.md` — luật, màn, hình ảnh (nguồn sự thật về luật).
- `Docs/ARCHITECTURE.md` — prefab, component, luồng chơi, cách mở rộng.
- `Docs/ROADMAP.md` — đang ở giai đoạn nào, việc tiếp theo. Làm đúng thứ tự, đánh dấu `[x]` khi xong, dừng ở điểm 👀 để người dùng duyệt.
- `CLAUDE.md` trong `Scripts/`, `Prefabs/`, `Levels/`, `Art/`, `Blender/` — quy tắc riêng từng nơi.
- Hỏi về cấu trúc / "sửa X ảnh hưởng gì": đọc `graphify-out/GRAPH_REPORT.md`, dùng `/graphify query|path|explain` trước khi grep.

## Quy tắc vàng

1. **Prefab & GameObject trước, code sau.** Cần gì → tìm cách làm bằng prefab, variant, component có sẵn, Inspector, UnityEvent, Animator, Timeline, Particle, Shader Graph. Chỉ viết code khi đó là **hành vi mới**.
2. **Mọi thao tác Editor qua MCP for Unity** (bảng dưới). Không sửa tay YAML (`.unity .prefab .asset .mat .controller .playable`), không tự tạo `.meta`.
3. **File nhỏ, một vai trò:** mỗi file chỉ là **Mechanic** (luật), **View** (animation/hình/tiếng) hoặc **Data** (SO). File ≤ 300 dòng (mục tiêu ~150), hàm ≤ 30 dòng, không hàm phức tạp. Chi tiết: `Assets/_Game/Scripts/CLAUDE.md`.
4. **Mở rộng bằng kế thừa:** loại mới = class con của `Fish` / `Obstacle` / `Zone` / `PlayerAction` / `WinCondition` (view: `ItemView`) + prefab gốc mới; biến thể = Prefab Variant. Không sửa `Board` để thêm loại (ARCHITECTURE mục 6.1).
5. **Số liệu không nằm trong code:** field Inspector, `GameConfig`, `FishColor`, `LevelCatalog`.
6. **Không đổi luật ngầm:** đổi luật → sửa `GAME_DESIGN.md` → sửa component → chạy PlayMode test.
7. **Không thêm package / asset bên thứ ba** khi chưa hỏi.
8. **Không dùng API Unity 2023+/6** (`Awaitable`, Audio Random Container…); chưa chắc → kiểm bằng `unity_reflect`. C# 9, tránh `record`/`init`.

## Làm việc qua MCP

**MCP for Unity** — skill `unity-mcp-orchestrator` đã cài: theo skill đó về cách gọi công cụ. Quy ước riêng của dự án:

- **Đầu phiên:** đọc `mcpforunity://editor/state` và `mcpforunity://project/info`. Bật nhóm công cụ cần dùng bằng `manage_tools(action="activate")`: `docs`, `testing`, `vfx`, `animation`, `probuilder`, `scripting_ext` (`profiling` khi cần). **Không bật `asset_gen`** (model chỉ từ Blender MCP chính thức và Meshy web) và không dùng `manage_ui` (dự án dùng uGUI).
- **Tra API:** `unity_reflect` (tin nhất) → asset trong project → `unity_docs`. Dùng để chắc API có trong 2022.3.
- **Script:** `create_script` / `script_apply_edits` (tự compile, không gọi `refresh_unity`) → chờ `editor/state` hết compile → `read_console(types=["error"])` sạch mới làm tiếp. Gặp `stale_file` → `get_sha` rồi thử lại.
- **Prefab:** sinh instance bằng `manage_gameobject(action="create", prefab_path=...)`; sửa asset prefab, override trên instance chỉ khi có chủ đích.
- **Lặp nhiều** (dựng màn, tạo variant màu): `batch_execute`, mỗi lô ≤ 25 lệnh, `fail_fast=True` khi các bước phụ thuộc nhau.
- **Kiểm tra hình:** `manage_camera(action="screenshot", include_image=True)`, `max_resolution` 256–512; nhiều góc dùng `screenshot_multiview`.
- **Công cụ không làm được** (nối UnityEvent, tạo Prefab Variant…): `execute_code` chạy một lần, không lưu code. Thao tác lặp lại qua nhiều phiên → đề xuất custom tool `[McpForUnityTool]` trong `Scripts/Editor/` (hỏi trước). Vẫn không được → hướng dẫn người dùng kéo thả trong Inspector.

- **Blender MCP:** theo `Blender/CLAUDE.md`. Không chỉnh mesh trong Unity.
- **Meshy:** người dùng tạo trên web, đặt GLB vào `Blender/_Imports/`; Claude chỉ xử lý tiếp trong Blender.
- **graphify:** sau mỗi đợt sửa code hoặc tài liệu → `/graphify . --update`. Đồ thị thấy code (cả cây kế thừa) và tài liệu, **không thấy prefab/asset** → cấu trúc prefab phải luôn đúng trong bảng ARCHITECTURE mục 5.

## Cách làm việc

- Việc lớn (cơ chế mới, đổi cấu trúc prefab): nêu kế hoạch ngắn, hỏi trước.
- Thêm/đổi prefab, component, sự kiện → cập nhật bảng trong `ARCHITECTURE.md`.
- Thêm/sửa màn → cập nhật bảng màn trong `GAME_DESIGN.md`, chạy `LevelPlaythroughTests`.
- Trả lời và viết tài liệu tiếng Việt; tên code, asset, thư mục tiếng Anh.

## Không làm

- Không tạo scene mỗi màn (màn là prefab; scene thử để `Scenes/Sandbox/`).
- Không `FindObjectOfType`, `GameObject.Find`, singleton tĩnh; tham chiếu nối qua Inspector hoặc `GetComponentInChildren` trong cùng prefab.
- Không `Destroy` đối tượng trong màn đang chơi (dùng `SetActive(false)` để hoàn tác được).
- Không post-processing, tone mapping, bloom mạnh (lệch màu cá đã chốt).
- Không xoá/ghi đè file trong `Blender/` khi chưa được yêu cầu.
