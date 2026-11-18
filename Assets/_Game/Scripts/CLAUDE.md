# Quy tắc script

Danh sách file và cây kế thừa: ARCHITECTURE mục 6. Trước khi sửa một class: `/graphify explain "<Tên>"`.

## Trước khi viết code

Làm được bằng cái nào thì **không viết code**: Prefab/Variant/field Inspector → UnityEvent gọi hàm có sẵn (`ParticleSystem.Play`, `Animator.SetTrigger`, `SetActive`, `RandomSound.Play`) → Animator/Clip/Timeline → Spline Animate, Cinemachine, Collider, Shader Graph.

## Một file một vai trò

| Vai trò | Thư mục | Được làm | Không được làm |
|---|---|---|---|
| **Mechanic** | `Mechanics/` | Luật, trạng thái, `Save`/`Load`, phát C# event (`Taken`, `Hit`…) | Animator, ParticleSystem, AudioSource, tween, coroutine hình |
| **View** | `Views/` | Nghe event của mechanic cùng prefab → animation, hạt, tiếng, số hiển thị | Đổi trạng thái game, gọi luật |
| **Data** | `Data/` | Field + getter đơn giản (ScriptableObject, `SaveData`) | Logic |
| Events / UI | `Events/`, `UI/` | Kênh `GameEvent`, listener; hiển thị uGUI | Luật |

Đối tượng có cả luật và hình → **hai file** trên cùng prefab: `Fish` + `FishView`, `Bucket` + `BucketView`.

## Kích thước & độ phức tạp

- File **≤ 300 dòng** (mục tiêu ~150). Hàm **≤ 30 dòng**, lồng **≤ 2 cấp** (`if` trong `for`, không sâu hơn), **≤ 3 tham số**.
- Một hàm một việc, tên động từ rõ nghĩa (`GetSchool`, `ReserveSlot`). Dùng return sớm thay vì `if` lồng.
- Không: đệ quy (flood fill dùng `Queue`), chuỗi LINQ dài, reflection, generic tự định nghĩa, delegate lồng, `partial` để giấu file dài.
- Vượt giới hạn → tách: theo vai trò (Mechanic/View), theo `PlayerAction` con, hoặc theo lớp con.

## Kế thừa

- Lớp cha có sẵn: `BoardItem` (→ `Fish`, `Obstacle`, `Zone`), `PlayerAction`, `Bucket`, `WinCondition`, `ItemView`.
- Loại mới = class con, override 1–3 hàm ảo. Thiếu hàm ảo → thêm **một** hàm vào lớp cha, mặc định giữ hành vi cũ, ghi vào cây ARCHITECTURE 6.1.
- Tối đa 2 tầng dưới lớp cha. Không `is`/`as`/`switch` theo kiểu cụ thể ở `Board`, `LevelSession`, `HintFinder`.
- Chỉ khác số liệu → field + Prefab Variant, không tạo class con.
- Lớp cha `abstract`; mỗi hàm ảo có chú thích một dòng: khi nào được gọi.

## Viết component

- Field `[SerializeField] private` + `[Tooltip]` tiếng Việt; `[Header]`, `[Range]`, `[Min]`. Không field `public`.
- Hàm gọi từ Inspector (Button, UnityEvent, Signal): `public void`, ≤ 1 tham số kiểu đơn giản.
- Tham chiếu: Inspector, hoặc `GetComponent(InChildren)` trong cùng prefab ở `Awake`. Không `Find*`, không singleton.
- Luật qua hàm ảo lớp cha; mechanic → view qua C# event cùng prefab; phản hồi toàn cục qua `GameEvent`.
- Chuỗi hình (bơi → lặn → bay): coroutine trong View, thời gian/đường cong từ `GameConfig`.
- Không `Destroy` trong màn (`SetActive(false)`); trạng thái riêng → override `Save`/`Load`, gọi `base`.
- Không `Update()` để chờ trạng thái; không cấp phát mỗi khung hình.
- Dữ liệu sai → `Debug.LogError(..., this)`.
- Tên tiếng Anh; chú thích tiếng Việt ngắn, chỉ nói **tại sao**.

## Sau khi viết

`script-update-or-create` → chờ compile (`rql-query` `editor | select isCompiling`) → Console không lỗi (`console | where logType == "Error"`) → gắn vào prefab qua MCP (`rql-mutate` `call AddComponent`) → cập nhật ARCHITECTURE mục 5–6 → đổi gameplay thì `tests-run` → `/graphify . --update`.
