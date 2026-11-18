# Sunny Fishing

Game giải đố casual màn hình dọc: mỗi màn là một tranh pixel làm từ cá; chạm đàn cá để chúng bơi theo hải lưu lên xô trên tàu.

**Unity 2022.3.62f · URP 14 · Blender 5.1+ · Android/iOS.** Làm cùng Claude Code qua **Unity MCP — AI Game Developer** (truy vấn RQL, skill `unity-rql`), **Blender MCP** (chính thức), **graphify**; model chi tiết tạo trên **Meshy web**.

## Hướng xây dựng

- **Prefab & GameObject là trung tâm:** màn chơi, tàu, xô, cá, vật cản đều là prefab dựng trong Editor; script là component nhỏ.
- **Inspector thay code:** số liệu là field/ScriptableObject; âm thanh, hạt, animation nối bằng UnityEvent.
- **Mở rộng bằng asset:** màn mới, màu mới, vật cản mới = prefab/variant mới.

## Tài liệu

| File | Nội dung |
|---|---|
| [`Docs/GAME_DESIGN.md`](Docs/GAME_DESIGN.md) | Luật, bộ sinh xô, 12 màn, định hướng hình ảnh, hướng phát triển |
| [`Docs/ARCHITECTURE.md`](Docs/ARCHITECTURE.md) | Thư mục, scene, prefab, component, luồng chơi, dữ liệu, model, test, mở rộng |
| [`Docs/ROADMAP.md`](Docs/ROADMAP.md) | 7 giai đoạn: việc cần làm, tiêu chí xong, điểm duyệt, câu lệnh |
| [`CLAUDE.md`](CLAUDE.md) | Quy tắc chung cho Claude Code |
| [`Assets/_Game/Scripts/CLAUDE.md`](Assets/_Game/Scripts/CLAUDE.md) | Khi nào được viết code, cách viết component |
| [`Assets/_Game/Prefabs/CLAUDE.md`](Assets/_Game/Prefabs/CLAUDE.md) | Cấu trúc prefab, variant, sửa qua MCP, UI uGUI |
| [`Assets/_Game/Levels/CLAUDE.md`](Assets/_Game/Levels/CLAUDE.md) | Dựng prefab màn, kiểm tra độ khó |
| [`Assets/_Game/Art/CLAUDE.md`](Assets/_Game/Art/CLAUDE.md) | Màu, material, Shader Graph, animation, VFX |
| [`Blender/CLAUDE.md`](Blender/CLAUDE.md) | Quy ước Blender, Blender MCP, xử lý model Meshy |
| `Docs/Reference/` | `engine.js`, `levels.js` bản web (chỉ đọc) |

## Triển khai vào Unity project

1. **Dọn bản cũ** (nếu đã chép bộ tài liệu trước đây): xoá `Docs/SETUP.md`, `Assets/_Game/Scripts/Core/`, `Assets/_Game/Data/CLAUDE.md`, `Assets/_Game/UI/CLAUDE.md` cùng file `.meta` của chúng.
2. **Chép bộ mới:** đóng Unity → giải nén zip vào **gốc project** (cùng cấp `Assets/`) → chọn ghi đè. Unity sẽ tự tạo `.meta` cho các `CLAUDE.md` trong `Assets/` (bình thường).
3. **Mã tham chiếu:** đặt `engine.js`, `levels.js` vào `Docs/Reference/` (xem README trong đó).
4. **Git:** `git lfs install` (một lần) → `git add -A` → `git commit -m "Tài liệu Sunny Fishing"`.
5. **graphify:** trong Claude Code tại gốc project chạy `/graphify .`; nếu chưa làm thì chạy `graphify claude install` ở terminal (giữ một mục graphify trong `CLAUDE.md`).
6. **Mở Unity + Blender**, mở Claude Code tại gốc project, gõ `/mcp` kiểm tra `ai-game-developer` (Unity) và Blender MCP đều connected. `.mcp.json` không nằm trong git (URL riêng từng máy): máy mới thì cấu hình lại trong Unity *Window > AI Game Dev* (skill `unity-initial-setup`).
7. **Bắt đầu** bằng câu lệnh dưới.

## Bắt đầu

Giao cho Claude Code:
> Làm giai đoạn 1 trong `Docs/ROADMAP.md` qua Unity MCP. Mỗi việc xong thì đánh dấu.
