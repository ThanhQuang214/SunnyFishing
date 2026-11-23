# Sunny Fishing — Thiết kế game

Nguồn sự thật cho **luật chơi, màn chơi và định hướng hình ảnh**. Luật đã chốt từ bản prototype web v5; các component gameplay phải khớp tài liệu này. Đổi luật → sửa file này trước, rồi sửa component + PlayMode test.

---

## 1. Tóm tắt

Giải đố casual, **màn hình dọc 9:16**, góc nhìn 2.5D (camera trực giao nghiêng 47°).
Mỗi màn là một **tranh pixel**, mỗi ô của tranh là **một chú cá**. Người chơi chạm vào đàn cá → cá bơi theo **hải lưu** lên **xô** cùng màu trên **tàu cá**. Đưa hết cá lên tàu là thắng.

Bố cục màn hình (trên → dưới): HUD · tàu cá + xô · khung lưới gỗ nổi chứa cá · 3 nút trợ giúp.

---

## 2. Luật chơi

1. **Hải lưu (hướng thoát chung):** trái / trên / phải / dưới. Cá chỉ ra được khi ô *ngay trước* nó theo hướng đó trống hoặc nằm ngoài lưới.
2. **Chạm lấy cả đàn:** chạm một cá → cả đàn cùng màu liền nhau (4 hướng) đi ra, **lớp ngoài trước**, tới khi hết chỗ trong các xô cùng màu trên tàu hoặc con kế tiếp bị chặn.
3. **Tàu và xô:** tàu có **3 chỗ** (màn "tàu nhỏ": 2). Xô tự lên tàu từ hàng đợi (hiện 2 xô/giỏ kế tiếp đứng trên **Ramp** — sàn gỗ nhỏ ngay dưới bên trái tàu; nhỏ hơn xô trên tàu để không làm người chơi phân tâm; xô gần tàu hơn lên trước). Xô đầy → cất đi, xô kế tiếp vào thay. Hàng đợi chỉ dịch khi xô trước đã lên tàu xong. **Xô lấy lần lượt từ danh sách xô cố định của màn** (đổi 2026-11-20; trước là sinh theo trạng thái bàn): chơi lại luôn ra cùng dãy xô, Ramp luôn hiện 2 xô kế tiếp (ít hơn khi gần hết danh sách). Danh sách được tạo bằng bộ sinh xô bên dưới + bot kiểm tra thắng được.
4. **Giỏ cá đổ (pre-filled):** chiếm một chỗ trên tàu tới khi hết cá. Chạm giỏ rồi:
   - chạm xô cùng màu → đổ vào xô, hoặc
   - chạm một đàn cùng màu đang thoát được → **thả ra biển**: cá rơi vào ô trống trong bán kính 2.
   - Giỏ `sea` (biểu tượng sóng) không có xô riêng: phải thả ra biển (hoặc đổ vào xô cùng màu đang có).
5. **Màn xoay:** sau `rot` lượt, hướng hải lưu xoay theo chiều kim đồng hồ.
6. **Vật cản** (lưới = tranh + 1 ô nước viền quanh; vật cản đặt trên ô nước, ưu tiên ngay trước cá):
   - **Thùng gỗ:** khối chữ nhật (1×2, 2×2…), vỡ không để lại gì.
   - **Đá:** thanh 1×2 / 1×3, **không phá được**, chỉ có ở màn xoay.
   - **Băng:** phủ 3–6 cá cùng màu; tan thì mở khoá cả nhóm.
   - Mỗi xô đầy trừ 1 vào bộ đếm của **mọi** thùng/băng; về 0 thì vỡ/tan.
7. **Thắng / thua:** thắng khi hết cá trên lưới và trong giỏ. Thua khi không còn nước đi nào tạo tiến triển.
8. **Lưới an toàn:**
   - Màn xoay bị kẹt khi còn ≤ 2 lượt nữa mới đổi hướng → đổi luôn (1 lần mỗi màn).
   - Bàn bị vật cản khoá hết, hoặc tàu còn chỗ mà không sinh được xô → mọi bộ đếm vật cản giảm 1.
9. **Trợ giúp mỗi màn:** 5 lần hoàn tác, 3 gợi ý. **Sao:** dùng hoàn tác ≤ 1 → 3 sao; ≤ 3 → 2 sao; còn lại 1 sao.

### Bộ sinh xô (công cụ tạo danh sách xô cố định cho từng màn; theo trạng thái bàn, seed cố định)

Không chạy lúc chơi. Công cụ cho bot tham lam chơi với bộ sinh này, ghi dãy xô nhận được thành danh sách của màn, rồi kiểm lại: bot phải thắng khi xô lấy từ danh sách (xô lên tàu ngay khi có chỗ). Không đạt thì thử seed kế tiếp. Công cụ (`BucketListTool.Search`) xếp hạng nhiều seed theo tỉ lệ thắng bot ngẫu nhiên và số xô lẻ (sức chứa ≤ 2); chọn seed theo độ khó mong muốn của màn, rồi `Apply` ghi vào màn.


| Tham số | Ý nghĩa |
|---|---|
| (luật nền) | Chỉ chọn màu còn ≥ 1 cá lấy được ngay (trừ xô "mù"). |
| `slack` | Tổng "thiếu hụt" cho phép: số cá mà các xô trên tàu + hàng đợi cần nhưng chưa lấy được. |
| `blind` | Trọng số chọn màu chưa lấy được ngay nhưng nằm trong `depth` lớp phía trước. |
| `depth` | Số lớp nhìn trước cho xô mù (mặc định 1). |
| `maxDef` | Số xô thiếu hụt cùng lúc; lúc mở màn luôn ≤ slots − 1. |
| `cap` | Khoảng sức chứa xô; phần dư nhỏ được gộp vào xô cuối. |

---

## 3. Mười hai màn

| # | Tranh | Hướng | Xoay | Tàu | Cap | slack/blind/maxDef | Vật cản / đặc biệt | Hướng dẫn |
|---|---|---|---|---|---|---|---|---|
| 1 | Trái tim | ← | – | 3 | 8–12 | 3/0/1 | | tap, boat |
| 2 | Cây nấm | ← | – | 3 | 10–14 | 1/0/2 | | queue |
| 3 | Dưa hấu | → | – | 3 | 11–16 | 4/4/3 | 2 thùng | crate |
| 4 | Vịt vàng | ↑ | – | 3 | 12–18 | 7/6/3 | 3 thùng, 3 băng | ice |
| 5 | Bông hoa | ← | – | 3 | 12–17 | 5/6/3 | giỏ hồng 7, 2 thùng | pre |
| 6 | Mèo mướp | ↓ | – | 3 | 11–16 | 4/4/3 | 3 thùng, 3 băng | |
| 7 | Cầu vồng | ← | 8 | 3 | 11–17 | 2/2/2 | 3 đá | rot |
| 8 | Cá voi | → | – | 2 | 12–18 | 6/6/2 | giỏ xanh dương 8 + giỏ ngọc 7 (chỉ ra biển), băng, 2 thùng | small, sea |
| 9 | Thuyền buồm | ↑ | 7 | 3 | 13–19 | 8/9/3 | 3 đá, 2 thùng | |
| 10 | Bạch tuộc | ← | – | 3 | 14–20 | 8/9/3 | giỏ tím 9, 2 thùng, 2 băng | |
| 11 | Rùa biển | ↓ | 4 | 2 | 15–21 | 12/12/2, depth 2 | 3 đá, 1 thùng, 3 băng | |
| 12 | Hải đăng | ← | 6 | 3 | 14–21 | 8/8/3 | 3 đá, 2 thùng, 2 băng, giỏ đỏ 8 | |

- Tranh tối đa **20×20** (lưới tới 22×22 kể cả viền nước; đổi 2026-11-20, trước là 13×14). Nên dùng 13–16 cột cho màn thường, 17–20 cho màn đặc biệt. 12 màn hiện có: tranh ≤ 13×14, tổng cá mỗi màn 49–124. Camera tự vừa khung lưới + tàu theo từng màn (ô nhỏ nhất ở lưới 22 cột ≈ 3 mm trên máy rộng 7 cm). Tranh trên ~115 cá vượt ngân sách tam giác của cá hiện tại → cần cá nhẹ hơn / tắt Animator khi đứng yên (đo trên máy thật).
- **Mốc cân bằng của bản web** (tham khảo độ khó tương đối; bản Unity dùng bot khác nên số sẽ khác — bot 16 ván, đảo seed sinh xô): Monte Carlo thắng 100% mọi màn. Bot ngẫu nhiên thắng (%) theo màn 1→12: `100, 100, 75, 100, 88, 100, 63, 63, 75, 69, 88, 56`.
- **Bản Unity** (`LevelPlaythroughTests`, 2026-11-18; vị trí vật cản và chuỗi xô khớp bản web vì cùng seed):
  - Bot tham lam (`MoveSearch`, nhìn trước 2 nước = `bestMove` bản web) thắng 11/12. **Màn 11 thua** (sau 21 nước) — bản web cũng thua; giữ seed 113, ghi là ngoại lệ đã biết, chờ xử lý cùng đợt cân bằng màn 4, 6, 11 (thử trên web: seed 114–123 bot đều thắng).
  - Bot ngẫu nhiên thắng (%) theo màn 1→12: `100, 100, 50, 94, 88, 94, 38, 31, 94, 62, 94, 62`. Màn 4, 6, 9, 11 dễ so với vị trí; màn 7, 8 khó nhất.
- **Danh sách xô cố định** (2026-11-20, `LevelData.Buckets`, 11–22 xô mỗi màn; tổng sức chứa từng màu = số cá màu đó): ghi bằng bot tham lam với bộ sinh xô seed gốc, màn 11 dùng seed 114 (seed 113 bot thua). Bot tham lam thắng **12/12**. Bot ngẫu nhiên (16 ván, chỉ khác lựa chọn ngẫu nhiên vì dãy xô cố định) thắng (%) theo màn 1→12: `100, 100, 19, 100, 25, 88, 44, 69, 50, 12, 56, 69` — màn 3, 5, 10 khó hơn hẳn trước (xô lên tàu ngay, không chờ) → xem lại ở giai đoạn B (chọn dãy bền hơn).
  - **2026-11-22 (giai đoạn B, `BucketListTool`):** thử 15 seed mỗi màn 3, 5, 10 — cùng một bản đồ, chỉ đổi seed mà tỉ lệ bot ngẫu nhiên đi từ 12% tới 100%; vài seed chính bộ sinh cũng thua (công cụ loại). Người dùng chọn seed **gần mốc bản web**: màn 3 seed 50 (24 xô), màn 5 seed 64 (22 xô), màn 10 seed 103 (14 xô). Bot tham lam 12/12; bot ngẫu nhiên (%) theo màn 1→12: `100, 100, 81, 100, 88, 88, 44, 69, 50, 75, 56, 69`. Tổng sức chứa từng màu = số cá ở cả 12 màn (`BucketCapacityMatchesFish`).
- Thông số rất nhạy (ví dụ màn 6 với tàu 2 chỗ + xô to thì không giải được) → mọi thay đổi phải chạy lại test cân bằng.

---

## 4. Định hướng hình ảnh

**Đã chốt:** tươi, sáng, rõ nét. Nền nước xanh da trời. **Không** tối, không nhợt/bệch, không nâu hay màu "bẩn"; các màu cá phải tách bạch. Đã thử và loại: tông ấm cam đậm, pastel nhợt, rim light, clearcoat.

### Bảng màu cá

| Mã | Màu | Hex |
|---|---|---|
| R | Đỏ | `#ff3346` |
| O | Cam | `#ff8a1c` |
| Y | Vàng | `#ffcf0a` |
| G | Xanh lá | `#22c45a` |
| B | Xanh dương | `#1f7dff` |
| P | Tím | `#8b4dff` |
| K | Hồng | `#ff8fd8` |
| W | Kem | `#fff0b3` |
| N | Xanh nõn chuối | `#a8e01a` |
| C | Ngọc | `#00cfc1` |

Nước: gradient `#42aefb → #92dff5`.

### Đối tượng

| Đối tượng | Mô tả |
|---|---|
| **Nước** | Một mặt nước duy nhất (`SG_Water`), đáy cát nhìn xuyên qua nhẹ. Sóng nhẹ, vân sáng đáy (caustics, loang theo mảng — không phủ đều kiểu bể bơi), vệt hải lưu chạy theo hướng thoát, bóng mây trôi, lấp lánh. Không tone mapping, độ đục ~0.86. |
| **Cá** | Khối vuông bo tròn kiểu đất sét mềm (thân 0.60 × 0.50 × 0.58 ô, cả vây 0.83 dài), vây lưng cong kiểu vây cá mập, đuôi chẻ đứng, 2 vây ngực nhỏ, mắt tròn lồi ở mặt trước. Bụng sáng nhẹ, lưng đậm nhẹ cùng tông (mặt trên vẫn giữ đúng màu bảng), vảy cung mờ hai bên sườn, vây sáng hơn. Giữ ~85% màu gốc, nổi trên mặt nước; trong game phóng ×1.3 để cá gần kín ô (tranh pixel liền mạch, vây/đuôi chạm nhẹ ô bên). |
| **Cá thoát được** | Bơi tại chỗ, vẫy nhanh, nghiêng mình, có gợn tròn dưới thân. Cá bị chặn: động nhẹ, giữ nguyên màu. |
| **Cá bay vào xô** | Bơi 1 ô → lặn nhẹ (gợn 2 vòng + bắn nước) → bật lên (tia nước theo hướng bay) → bay vòng lên tàu, nhỏ dần. Vệt bay: giọt nước màu biển nhạt dần + sao 4 cánh nhỏ. |
| **Xô** | Xô kim loại bạc (vành cuộn, 2 gờ đáy, quai tròn to gập về phía xa camera), **dải băng màu cá** rất rộng phủ ~2/3 thân (màu của xô); bên trong là **nước xanh biển** có gợn (không mang màu cá), cá nhỏ màu cá bơi vòng (số con theo số cá đã ở trong xô, tối đa 5; giỏ: theo số cá còn lại; cá đang bay tới chỉ hiện khi rơi vào). Huy hiệu = **số cá còn cần** (tính cả cá đang bay tới — trừ khi cá rơi vào; nảy khi đổi, nhịp khi ≤ 2, ✓ khi đầy — tạm hiện chữ "Đầy!" vì font tạm chưa có ✓). Xô mới trượt vòng cung từ Ramp lên chỗ trống sau khi xô đầy POP. Nhận cá: rung/nhún + toé nước. Đầy: đứng nguyên cỡ tới khi cá cuối rơi vào → nảy, toả sao, chữ "Đầy!" → xoay một vòng → POP (bụi nước + sao bung ra) rồi biến mất (đổi 2026-11-22 theo góp ý). |
| **Giỏ cá** | Xô gỗ kiểu đất sét (thanh gỗ nâu vàng, mép lượn, 2 tai cầm hai bên), dải băng màu cá phủ ~2/3 thân, nước xanh bên trong, có số cá bên trong; giỏ `sea` có biểu tượng sóng trên dải băng. |
| **Thùng gỗ** | Gỗ có đai, số đếm. Trúng (cùng lúc xô hiện "Đầy!"): nhún, số nảy, vài mảnh gỗ văng. Vỡ: phồng rồi bẹp xuống, bụi nước + sao + mảnh gỗ (khối nhỏ, thanh chéo) văng ra khắp vùng thùng. |
| **Đá** | Xám có rêu. |
| **Băng** | Xanh `#86cfff`, độ đục 0.8, vết nứt, viền trắng, vệt loá, sao lấp lánh; cá bên trong ngả xanh ~30%. Trúng: nhún, số nảy, vài mảnh băng. Tan: bẹp xuống, mảnh băng + bụi nước + nhiều sao. |
| **Tàu** | Đỏ–trắng–sọc xanh, cabin mái xanh, cờ bay theo gió, 2 cần câu có phao (thỉnh thoảng chìm tạo gợn — mỗi cần một lần trong vòng 10 s), lắc theo sóng (nghiêng nhẹ quanh trục qua hai phao nên phao đứng yên, xô lắc cùng boong), vệt sóng quanh thân (vòng elip mờ lan ra). |
| **Bối cảnh** | Mây trắng mờ (sprite `T_CloudWind`) trôi chậm trái → phải ở dải trống trên tàu và dưới khung, thấp hơn hải âu, không đè lên khung chơi; 6 hải âu (vỗ cánh / lượn, mỗi con lệch nhịp) bay vòng ở dải trống trên tàu và dưới khung, ra khỏi mép màn hình rồi quay lại — không bay qua xô và tranh; vệt gió trắng mờ lướt trái → phải, dải mũi tên ở mép thoát (nét «« trắng mờ sát mép trong khung, dưới cá, dải sáng chạy ra ngoài; xoay hướng thì mờ đi rồi hiện ở mép mới). |
| **Thắng** | Cầu vồng (sprite `T_Rainbow`) hiện ở **giữa màn chơi**, trong suốt (~60%), quay về camera, rộng gần bằng khung; hiện dần từ chân phải sang chân trái (mép quét sáng, ~1.4 s), 18 cá nhảy khỏi mặt biển (6 màu, nhảy lệch nhịp trong ~2 s) có gợn + bắn nước lúc lên và lúc rơi, pháo giấy sao lúc 3.4 s → ~3.8 s sau hiện bảng thắng (ruy-băng theo số sao, sao bật lần lượt, ảnh tranh kiểu polaroid, thống kê, pháo giấy). Cầu vồng **không được che thân tàu**. |
| **UI** | Font Nunito. HUD: menu, tên màn, số cá còn lại; banner hải lưu + đếm lượt xoay; 3 nút Hoàn tác / Gợi ý / Chơi lại. Menu chọn màn có ảnh thu nhỏ + sao. Thẻ hướng dẫn = hình minh hoạ + một dòng chữ. |

---

## 5. Hướng phát triển (thứ tự đề xuất: C → A → B → chỉnh màn 4, 6, 11 → D)

- **C. Game feel trước tiên:** chạm liên tục không chờ cá bay; đường bay ngắn hơn; combo khi đầy xô liên tiếp (tiếng cao dần); rung (haptics); "xô đầy" là khoảnh khắc mạnh nhất về âm thanh/rung.
- **A. Hải lưu thành chữ ký:** "bánh lái" cho người chơi tự xoay hướng (giới hạn số lần); xoáy nước cục bộ (vùng có hướng thoát riêng).
- **B. Giỏ đổ ra biển thành trụ cột:** màn có ô mục tiêu phải đổ đúng màu; đổ cá để nối hai đàn cùng màu.
- **D. Meta biển:** bộ sưu tập tranh = "thủy cung"; xu; booster: lưới quăng (lấy một đàn bị chặn), mồi câu (gọi xô màu tự chọn), thêm cần câu (+1 chỗ trên tàu); ô ẩn, khoá–chìa.
- **Cân bằng:** màn 4, 6, 11 đang dễ so với vị trí.
- **Cần kiểm tra trên điện thoại thật:** FPS, cỡ cá ở lưới 15 cột, độ rõ hướng hải lưu, độ đậm màu.
