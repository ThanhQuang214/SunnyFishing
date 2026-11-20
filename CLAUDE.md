# Sunny Fishing — Unity 2022.3.62f + URP 14

Game giải đố casual màn hình dọc: tranh pixel làm từ cá, chạm đàn cá để chúng bơi theo hải lưu vào xô trên tàu.

## Đọc trước

- `Docs/GAME_DESIGN.md` — luật, màn, hình ảnh (nguồn sự thật về luật).
- `Docs/ARCHITECTURE.md` — prefab, component, luồng chơi, cách mở rộng.
- `Docs/ROADMAP.md` — đang ở giai đoạn nào, việc tiếp theo. Làm đúng thứ tự, đánh dấu `[x]` khi xong, dừng ở điểm 👀 để người dùng duyệt.
- `CLAUDE.md` trong `Scripts/`, `Prefabs/`, `Levels/`, `Art/`, `Blender/` — quy tắc riêng từng nơi.
- Hỏi về cấu trúc / "sửa X ảnh hưởng gì": đọc bảng ARCHITECTURE mục 5–7 và grep code. Câu hỏi phụ thuộc phức tạp trong code (cây kế thừa, ai gọi gì) → có thể dùng `/graphify query|path|explain` (tùy chọn).

## Quy tắc vàng

1. **Prefab & GameObject trước, code sau.** Cần gì → tìm cách làm bằng prefab, variant, component có sẵn, Inspector, UnityEvent, Animator, Timeline, Particle, Shader Graph. Chỉ viết code khi đó là **hành vi mới**.
2. **Mọi thao tác Editor qua Unity MCP — AI Game Developer** (mục dưới). Không sửa tay YAML (`.unity .prefab .asset .mat .controller .playable`), không tự tạo `.meta`.
3. **File nhỏ, một vai trò:** mỗi file chỉ là **Mechanic** (luật), **View** (animation/hình/tiếng) hoặc **Data** (SO). File ≤ 300 dòng (mục tiêu ~150), hàm ≤ 30 dòng, không hàm phức tạp. Chi tiết: `Assets/_Game/Scripts/CLAUDE.md`.
4. **Mở rộng bằng kế thừa:** loại mới = class con của `Fish` / `Obstacle` / `Zone` / `PlayerAction` / `WinCondition` (view: `ItemView`) + prefab gốc mới; biến thể = Prefab Variant. Không sửa `Board` để thêm loại (ARCHITECTURE mục 6.1).
5. **Số liệu không nằm trong code:** field Inspector, `GameConfig`, `FishColor`, `LevelData`, `LevelCatalog`.
6. **Không đổi luật ngầm:** đổi luật → sửa `GAME_DESIGN.md` → sửa component → chạy PlayMode test.
7. **Không thêm package / asset bên thứ ba** khi chưa hỏi.
8. **Không dùng API Unity 2023+/6** (`Awaitable`, Audio Random Container…); chưa chắc → kiểm bằng `rql-schema` hoặc reflection trong `script-execute`. C# 9, tránh `record`/`init`.

## Làm việc qua MCP

**AI Game Developer** (Unity-MCP, server `ai-game-developer` trong `.mcp.json`). Cách viết truy vấn: skill `unity-rql`. Quy ước riêng của dự án:

- **Đầu phiên:** `rql-query`: `editor | select isPlaying isCompiling`, `scenes | select name path isDirty`, `console | where logType == "Error"`. Công cụ ẩn xem bằng `unity-tool-list`; cần công cụ ẩn → nhờ người dùng bật trong *Window > AI Game Dev > Tools* (không tự đổi). **Không dùng công cụ sinh asset bằng AI** (model chỉ từ Blender MCP chính thức và Meshy web); UI chỉ uGUI.
- **Đọc / sửa Editor:** đọc bằng `rql-query` (một truy vấn chính xác thay vì nhiều lần gọi); sửa bằng `rql-mutate` (tạo GameObject, thêm component, gán field, prefab, material, layer, Project Settings…; `dry_run=true` để xem trước). Mỗi lần gọi là một bước Undo, tự lưu.
- **Tra API:** `rql-schema("<Type>")` cho thành viên của component; `script-execute` với reflection khi cần chắc API có trong 2022.3.
- **Script:** `script-update-or-create` (kiểm cú pháp, tự compile) → `rql-query` thấy `isCompiling == false` → Console không có lỗi mới làm tiếp. Đọc: `script-read`. Nguồn `console` của RQL có thể giữ lỗi compile cũ đã hết; nghi ngờ thì kiểm bằng `script-execute`: `EditorUtility.scriptCompilationFailed` và `UnityEditor.LogEntries.GetCount()`.
- **Prefab:** sinh instance `editor | call InstantiatePrefab(path, {parent, position})`; sửa asset prefab qua `OpenPrefab` … `ClosePrefab`; override trên instance chỉ khi có chủ đích.
- **Lặp nhiều** (dựng màn, tạo variant màu): một lệnh `rql-mutate` với `range(...)` hoặc danh sách literal (≤ 200 đích, `max_targets` tới 1000).
- **Kiểm tra hình:** `screenshot-game-view`, `screenshot-isolated` (`cameraView="Composite"` cho nhiều góc).
- **Công cụ không làm được** (nối UnityEvent, tạo Prefab Variant, Preset…): `script-execute` chạy một lần, không lưu code. Thao tác lặp lại qua nhiều phiên → đề xuất custom tool `[AiToolType]`/`[AiTool]` trong `Scripts/Editor/` (skill `unity-skill-create`, hỏi trước). Vẫn không được → hướng dẫn người dùng kéo thả trong Inspector.
- **Test:** `tests-run` (`testMode="PlayMode"`); mọi scene đang mở phải được lưu trước.

- **Blender MCP:** theo `Blender/CLAUDE.md`. Không chỉnh mesh trong Unity.
- **Meshy:** người dùng tạo trên web, đặt GLB vào `Blender/_Imports/`; Claude chỉ xử lý tiếp trong Blender.
- **graphify (tùy chọn):** không bắt buộc cập nhật sau mỗi đợt sửa; chỉ chạy `/graphify . --update` ở cuối mỗi giai đoạn (theo ROADMAP) hoặc trước khi cần hỏi đồ thị (lean mode mặc định: chỉ sửa code thì không tốn token LLM; tài liệu ít thì trích xuất inline, không gọi subagent). `ROADMAP.md`, `README.md` không nằm trong đồ thị (`.graphifyignore`) — đọc trực tiếp. Đồ thị thấy code (cả cây kế thừa) và tài liệu, **không thấy prefab/asset** → cấu trúc prefab phải luôn đúng trong bảng ARCHITECTURE mục 5.

## Cách làm việc

- Việc lớn (cơ chế mới, đổi cấu trúc prefab): nêu kế hoạch ngắn, hỏi trước.
- Thêm/đổi prefab, component, sự kiện → cập nhật bảng trong `ARCHITECTURE.md`.
- Thêm/sửa màn → cập nhật bảng màn trong `GAME_DESIGN.md`, chạy `LevelPlaythroughTests`.
- Trả lời và viết tài liệu tiếng Việt; tên code, asset, thư mục tiếng Anh.

## Không làm

- Không tạo scene hay prefab mỗi màn: màn là asset `LevelData` (`Levels/Data/`), dựng lúc chạy vào prefab chung `LV_Base`; scene thử để `Scenes/Sandbox/`.
- Không `FindObjectOfType`, `GameObject.Find`, singleton tĩnh; tham chiếu nối qua Inspector hoặc `GetComponentInChildren` trong cùng prefab.
- Không `Destroy` đối tượng trong màn đang chơi (dùng `SetActive(false)` để hoàn tác được).
- Không post-processing, tone mapping, bloom mạnh (lệch màu cá đã chốt).
- Không xoá/ghi đè file trong `Blender/` khi chưa được yêu cầu.
