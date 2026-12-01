# PHÂN TÍCH NGHIỆP VỤ: HỆ THỐNG QUẢN LÝ GIAO HÀNG ĐỒ ĂN (FOOD DELIVERY)

**Môn học:** Phát triển phần mềm hướng dịch vụ  
**Đề tài:** 23. Quản lý giao hàng đồ ăn (Food Delivery)  
**Kiến trúc áp dụng:** Layered Architecture (`.NET 9` – `API`, `Application`, `Domain`, `Infrastructure`)  
**Mục tiêu cốt lõi:** Quản lý đơn hàng, nhà hàng và shipper.

---

## 1. Phân tích nhiệm vụ và quyền hạn của từng tác nhân (RBAC)

Hệ thống gồm **4 tác nhân bắt buộc**, được phân quyền rõ ràng theo mô hình RBAC (Role-Based Access Control):

| Tác nhân (Role) | Vai trò tổng quát | Quyền hạn chính (Permissions) | Giới hạn quyền |
| :--- | :--- | :--- | :--- |
| **1. Admin** | Quản trị viên toàn hệ thống | - Quản lý người dùng, nhà hàng, shipper (duyệt/khóa/mở khóa, xóa mềm).<br>- Xem toàn bộ đơn hàng, giao hàng, hóa đơn.<br>- Điều phối/gán lại shipper khi shipper từ chối, quá hạn hoặc giao thất bại.<br>- Xử lý sự cố đơn hàng (hủy đơn ngoại lệ, duyệt hoàn tiền mô phỏng `RefundPending` ➔ `Refunded`).<br>- Xem Dashboard tổng hợp, báo cáo doanh thu toàn hệ thống, xuất Excel/CSV/PDF.<br>- Xem Audit Log (nhật ký thao tác hệ thống). | Không trực tiếp nấu/chuẩn bị món hay giao hàng thực tế. |
| **2. Nhà hàng (`Restaurant`)** | Chủ/nhân viên quản lý nhà hàng | - Quản lý thông tin nhà hàng của mình (giờ mở/đóng cửa, trạng thái hoạt động).<br>- Quản lý thực đơn (`Menus`), danh mục (`Categories`) và món ăn (`MenuItems`) của nhà hàng mình (Thêm, Sửa, Xóa mềm, hết món/còn món).<br>- Xem và xử lý đơn hàng gửi tới nhà hàng mình (Xác nhận / Từ chối / Chuyển trạng thái Đang chuẩn bị / Sẵn sàng giao).<br>- Xem doanh thu và đơn hàng hoàn thành của riêng nhà hàng mình. | Chỉ thao tác trên dữ liệu của **chính nhà hàng mình**; không xem/sửa được nhà hàng khác. |
| **3. Shipper** | Tài xế giao hàng | - Cập nhật trạng thái sẵn sàng nhận đơn (Online/Offline).<br>- Xem danh sách đơn được khách hàng chọn/điều phối tới mình sau khi nhà hàng đã xác nhận.<br>- Chấp nhận (`Accepted`) hoặc Từ chối (`Rejected`) đơn giao hàng.<br>- Cập nhật trạng thái giao hàng (`PickedUp`, `Delivering`, `Delivered`, `Failed` kèm lý do).<br>- Gửi vị trí GPS hiện tại (tọa độ `Lat/Lng`) trong quá trình giao.<br>- Xác nhận thu tiền COD (nếu đơn thanh toán COD). | Chỉ xem và cập nhật các lượt giao hàng (`Deliveries`) được phân công cho mình; không chỉnh sửa menu hay giá đơn hàng. |
| **4. Khách hàng (`Customer`)** | Người đặt đồ ăn | - Xem danh sách nhà hàng, tìm kiếm và xem thực đơn/món ăn.<br>- Tạo đơn hàng (chọn món, số lượng, địa chỉ nhận, ghi chú).<br>- Chọn Shipper khi đặt món (từ danh sách shipper khả dụng) và chọn phương thức thanh toán (`COD` hoặc `Online`).<br>- Chọn lại Shipper khác nếu Shipper trước từ chối.<br>- Thanh toán đơn hàng Online (mô phỏng).<br>- Theo dõi trạng thái đơn hàng theo thời gian thực (Realtime) và vị trí GPS của Shipper.<br>- Hủy đơn hàng khi nhà hàng chưa xác nhận (`Pending`). | Chỉ xem và thao tác trên **đơn hàng của chính mình**; không thay đổi được trạng thái xử lý của nhà hàng/shipper. |

---

## 2. Phân rã chức năng theo từng tác nhân

### 2.1. Nhóm chức năng chung (Authentication & Profile)
- Đăng ký tài khoản trên bảng `Users` chung (mặc định vai trò `Customer`; tài khoản `Restaurant`/`Shipper` do Admin cấp hoặc duyệt).
- Đăng nhập (cấp **JWT Token** chứa `UserId`, `Role`).
- Xem / cập nhật thông tin cá nhân, đổi mật khẩu.

### 2.2. Chức năng của Admin
1. **Quản lý Nhà hàng:** Tạo/duyệt nhà hàng, cập nhật trạng thái hoạt động, xóa mềm, khôi phục.
2. **Quản lý Shipper:** Tạo/duyệt hồ sơ shipper, xem trạng thái sẵn sàng, khóa/mở khóa, xóa mềm.
3. **Quản lý Đơn hàng & Điều phối Giao hàng:**
   - Xem tất cả đơn hàng, lọc theo trạng thái/thời gian/nhà hàng.
   - Điều phối/gán lại Shipper mới khi Shipper từ chối (`Rejected`) hoặc giao thất bại (`Failed`).
   - Xử lý đơn khi giao thất bại: cho phép giao lại, điều phối Shipper khác hoặc hủy đơn (`Cancelled`).
4. **Quản lý Hóa đơn & Hoàn tiền (`Invoices`):** Tra cứu hóa đơn, xác nhận đối soát thanh toán, xử lý hoàn tiền mô phỏng (`RefundPending` ➔ `Refunded`).
5. **Báo cáo & Dashboard:**
   - Dashboard tổng quan: Tổng đơn hàng, đơn hoàn thành, đơn hủy, tổng doanh thu theo ngày/tháng.
   - Xuất báo cáo doanh thu và danh sách đơn hàng ra **Excel, CSV, PDF**.
6. **Giám sát hệ thống:** Xem **Audit Log** (ai tạo/sửa/xóa bản ghi nào, lúc nào).

### 2.3. Chức năng của Nhà hàng (`Restaurant`)
1. **Quản lý Thông tin Nhà hàng:** Cập nhật mô tả, địa chỉ, trạng thái mở/đóng cửa.
2. **Quản lý Thực đơn & Món ăn (`Menus`, `Categories`, `MenuItems`):**
   - CRUD thực đơn (`Menus`), phân loại theo danh mục (`Categories`) và CRUD món ăn (`MenuItems`: tên món, mô tả, giá, hình ảnh, trạng thái còn hàng/hết hàng).
   - Hỗ trợ **Template Menu** (mẫu giao diện/bố cục thực đơn chuẩn hóa, dễ xem theo danh mục và nhập/xuất danh sách món).
3. **Xử lý Đơn hàng:**
   - Nhận thông báo đơn mới (Realtime).
   - Xác nhận đơn hàng (`Confirmed`) hoặc từ chối (`Cancelled` kèm lý do).
   - Cập nhật tiến độ: `Preparing` (Đang chuẩn bị) ➔ `ReadyForPickup` (Sẵn sàng giao).
4. **Thống kê Nhà hàng:** Xem số đơn hoàn thành và doanh thu của nhà hàng theo khoảng thời gian.

### 2.4. Chức năng của Shipper
1. **Quản lý Trạng thái làm việc:** Bật/tắt trạng thái sẵn sàng (`Available` / `Busy` / `Offline`).
2. **Nhận & Xử lý Giao hàng (`Deliveries`):**
   - Nhận thông báo khi có đơn được gán ở trạng thái `Assigned` (sau khi nhà hàng đã xác nhận đơn).
   - Xem chi tiết đơn (địa chỉ nhà hàng, địa chỉ khách, danh sách món, số tiền cần thu nếu COD).
   - Chấp nhận (`Accepted`) hoặc Từ chối (`Rejected` kèm lý do).
   - Cập nhật các mốc giao hàng: `PickedUp` (Đã lấy món) ➔ `Delivering` (Đang giao) ➔ `Delivered` (Giao thành công) hoặc `Failed` (Giao thất bại kèm lý do).
3. **Cập nhật GPS Tracking:** Gửi tọa độ `(Latitude, Longitude)` định kỳ lên hệ thống trong quá trình giao để lưu vị trí mới nhất vào `Deliveries` và phát Realtime.
4. **Thu hộ COD:** Xác nhận đã thu đủ tiền mặt từ khách khi giao thành công (`Delivered`) để cập nhật hóa đơn sang `Paid`.

### 2.5. Chức năng của Khách hàng (`Customer`)
1. **Khám phá & Tìm kiếm:** Xem danh sách nhà hàng, lọc theo khu vực/trạng thái mở cửa, xem **Thực đơn (`Menus`) & Món ăn (`MenuItems`)** theo danh mục (`Categories`).
2. **Đặt hàng & Chọn Shipper:**
   - Chọn món vào giỏ (quy tắc: **1 đơn hàng thuộc 1 nhà hàng duy nhất**).
   - Nhập địa chỉ giao hàng, số điện thoại liên hệ, ghi chú.
   - **Chọn Shipper** từ danh sách các shipper đang `Available`.
   - Chọn phương thức thanh toán: **COD** hoặc **Online**.
   - Nếu Shipper được chọn từ chối (`Rejected`), Khách hàng có thể **chọn lại Shipper khác**.
3. **Thanh toán Online (Mô phỏng):** Thực hiện thanh toán qua API & giao diện mô phỏng cổng thanh toán để cập nhật `PaymentStatus` của hóa đơn thành `Paid` (hoặc `Failed` cho phép thử lại).
4. **Theo dõi Đơn hàng (Realtime & GPS):**
   - Xem trạng thái đơn hàng và trạng thái giao hàng tự động cập nhật không cần tải lại trang.
   - Xem vị trí hiện tại của Shipper trên bản đồ.
   - Xem lịch sử đơn hàng và chi tiết hóa đơn (`Invoices`).
5. **Hủy đơn:** Hủy đơn hàng khi đơn vẫn đang ở trạng thái `Pending` (nếu đã thanh toán Online trước đó thì chuyển sang quy trình hoàn tiền mô phỏng).

---

## 3. Quy trình nghiệp vụ chính (Flow đặt hàng – giao hàng – thanh toán)

### 3.1. Sơ đồ luồng quy trình tổng thể

```mermaid
flowchart TD
    A["Khách hàng: Chọn nhà hàng, chọn món, chọn Shipper & PTTT"] --> B{"Phương thức thanh toán?"}
    B -- "COD" --> C["Tạo Order (Pending), OrderItems, Invoice (Unpaid) & Delivery (Pending)"]
    B -- "Online" --> D["Thanh toán Online mô phỏng"]
    D -- "Thành công" --> E["Tạo Order (Pending), OrderItems, Invoice (Paid) & Delivery (Pending)"]
    D -- "Thất bại" --> F["Invoice = Failed (Cho phép thanh toán lại hoặc hủy)"]

    C --> G["Nhà hàng: Nhận thông báo đơn mới (Realtime)"]
    E --> G

    G --> H{"Nhà hàng xác nhận?"}
    H -- "Từ chối" --> I["Order -> Cancelled, Delivery -> Cancelled"]
    I --> I1{"Invoice đã Paid?"}
    I1 -- "Có" --> I2["Invoice -> RefundPending -> Refunded"]
    I1 -- "Không" --> I3["Kết thúc đơn hủy"]

    H -- "Xác nhận" --> J["Order -> Confirmed, Delivery -> Assigned (Thông báo Shipper)"]

    J --> K{"Shipper phản hồi?"}
    K -- "Từ chối" --> L["Delivery -> Rejected; Khách chọn lại / Admin điều phối Shipper mới"]
    L --> J2["Tạo Delivery mới (Assigned) cho Shipper mới"]
    J2 --> K
    K -- "Chấp nhận" --> M["Delivery -> Accepted"]

    J --> N["Nhà hàng: Preparing -> ReadyForPickup"]
    M --> O["Shipper tới lấy món: Delivery -> PickedUp"]
    N --> O
    O --> P["Delivery -> Delivering & Order -> Delivering"]
    P --> Q["Shipper gửi GPS Tracking + Realtime Status"]
    Q --> R{"Giao hàng thành công?"}

    R -- "Thành công" --> S["Kiểm tra điều kiện thanh toán"]
    S -- "COD: Xác nhận thu tiền / Online: Đã Paid" --> T["Invoice = Paid, Delivery -> Delivered, Order -> Completed"]
    R -- "Thất bại" --> U["Delivery -> Failed (Ghi nhận lý do)"]
    U --> V{"Admin xử lý sự cố"}
    V -- "Giao lại / Đổi Shipper" --> J2
    V -- "Hủy đơn" --> I
```

### 3.2. Mô tả chi tiết các bước

1. **Đặt hàng (Customer):**
   - Khách hàng chọn 1 nhà hàng (`RestaurantId`), chọn các món trong thực đơn (`OrderItems`).
   - Hệ thống tính: `Tổng tiền = Tổng(Đơn giá × Số lượng) + Phí giao hàng`.
   - Khách hàng chọn **Shipper** từ danh sách Shipper khả dụng và chọn phương thức thanh toán (`COD` hoặc `Online`).
   - Hệ thống tạo đồng thời:
     - `Order` (`OrderStatus = Pending`)
     - `OrderItems`
     - `Invoice` (`PaymentStatus = Unpaid` nếu COD, hoặc cập nhật theo kết quả thanh toán Online)
     - `Delivery` (`DeliveryStatus = Pending`, gắn với `ShipperId` đã chọn).
   - **Nguyên tắc toàn vẹn:** Tại cùng một thời điểm, mỗi đơn hàng chỉ có **tối đa 1 `Delivery` đang hoạt động** (`Pending`, `Assigned`, `Accepted`, `PickedUp`, `Delivering`).
2. **Thanh toán ban đầu:**
   - **Nếu chọn `COD`:** `Invoice.PaymentStatus = Unpaid`, đơn hàng chờ Nhà hàng xác nhận.
   - **Nếu chọn `Online`:** Khách hàng thực hiện thanh toán qua giao diện/API mô phỏng. Nếu thành công, `Invoice.PaymentStatus = Paid`; nếu thất bại, `Invoice.PaymentStatus = Failed` (cho phép thanh toán lại trước khi nhà hàng xử lý).
3. **Xác nhận & Chuẩn bị món (Restaurant):**
   - Nhà hàng nhận đơn mới (`Pending`), bấm **Xác nhận** (`OrderStatus = Confirmed`) hoặc **Từ chối** (`OrderStatus = Cancelled`).
   - Ngay khi Nhà hàng xác nhận (`Confirmed`), hệ thống chuyển `DeliveryStatus` từ `Pending` sang `Assigned` và gửi thông báo cho Shipper đã chọn.
   - Song song đó, Nhà hàng chuyển tiến độ nấu: `Preparing` ➔ `ReadyForPickup`.
   - Nếu Nhà hàng từ chối đơn (hoặc Khách hủy khi `Pending`) mà `Invoice` đã ở trạng thái `Paid`, hệ thống chuyển `Invoice.PaymentStatus = RefundPending` để thực hiện hoàn tiền mô phỏng (`Refunded`), đồng thời hủy `Delivery` (`Cancelled`).
4. **Nhận đơn, Giao hàng & GPS Tracking (Shipper):**
   - Shipper xem đơn ở trạng thái `Assigned` và bấm **Chấp nhận (`Accepted`)** hoặc **Từ chối (`Rejected`)**.
   - Nếu `Rejected`: Khách hàng chọn Shipper khác hoặc Admin điều phối lại (tạo `Delivery` mới với trạng thái `Assigned` sau khi `Delivery` cũ đã đóng ở `Rejected`).
   - Khi món đã sẵn sàng (`ReadyForPickup`) và Shipper đã chấp nhận (`Accepted`), Shipper lấy món (`DeliveryStatus = PickedUp`) và bắt đầu giao (`DeliveryStatus = Delivering`, đồng bộ `OrderStatus = Delivering`).
   - Trong quá trình giao, Shipper gửi tọa độ GPS định kỳ; hệ thống lưu vị trí mới nhất vào `Deliveries` và phát Realtime qua SignalR.
5. **Hoàn tất / Xử lý giao thất bại & Đối soát thanh toán:**
   - **Giao thành công:** Nếu là `COD`, Shipper xác nhận đã thu tiền mặt ➔ `Invoice.PaymentStatus = Paid`. Khi điều kiện thanh toán đã đáp ứng (`Paid`), `DeliveryStatus` chuyển thành `Delivered` và `OrderStatus` chuyển thành `Completed`.
   - **Giao thất bại:** Shipper chuyển `DeliveryStatus = Failed` và bắt buộc ghi nhận lý do (không gọi được khách, sai địa chỉ...). `OrderStatus` **không** dùng trạng thái `Failed`, mà chờ **Admin** xử lý: cho giao lại, điều phối Shipper khác, hoặc hủy đơn (`OrderStatus = Cancelled` + hoàn tiền nếu đã thanh toán Online).

---

## 4. Quản lý trạng thái tách biệt: Đơn hàng, Giao hàng và Thanh toán

Để nghiệp vụ rõ ràng, không chồng chéo và dễ mở rộng, hệ thống tách làm **3 nhóm trạng thái độc lập**:

### 4.1. Trạng thái Đơn hàng (`OrderStatus` trên bảng `Orders`)

*Lưu ý: Không sử dụng `Failed` trong `OrderStatus`.*

| Mã trạng thái | Tên tiếng Việt | Ý nghĩa | Tác nhân được phép chuyển tới | Điều kiện chuyển đổi |
| :--- | :--- | :--- | :--- | :--- |
| `Pending` | Chờ xác nhận | Đơn vừa tạo, chờ nhà hàng duyệt | Hệ thống (khi `Customer` đặt đơn) | Có ít nhất 1 món, đã chọn Shipper |
| `Confirmed` | Đã xác nhận | Nhà hàng đồng ý nhận đơn | `Restaurant` | Đơn đang ở `Pending` (nếu Online cần đã `Paid`) |
| `Preparing` | Đang chuẩn bị | Nhà hàng đang chế biến món | `Restaurant` | Đơn đang ở `Confirmed` |
| `ReadyForPickup` | Sẵn sàng giao | Món đã làm xong, chờ shipper lấy | `Restaurant` | Đơn đang ở `Preparing` |
| `Delivering` | Đang giao hàng | Shipper đã lấy món và đang giao | `Shipper` | Đơn ở `ReadyForPickup` và `Delivery` đang ở `PickedUp` |
| `Completed` | Hoàn thành | Khách đã nhận hàng và thanh toán xong | `Shipper` | `Delivery` đạt `Delivered` và `Invoice.PaymentStatus == Paid` |
| `Cancelled` | Đã hủy | Đơn bị hủy | `Customer`, `Restaurant`, `Admin` | `Customer`/`Restaurant` chỉ hủy khi `Pending`; `Admin` hủy ngoại lệ khi có lý do (kể cả sau `Delivery.Failed`) |

```mermaid
stateDiagram-v2
    [*] --> Pending: Khách đặt đơn
    Pending --> Confirmed: Nhà hàng xác nhận
    Pending --> Cancelled: Khách hủy / Nhà hàng từ chối / Admin hủy

    Confirmed --> Preparing: Nhà hàng bắt đầu nấu
    Confirmed --> Cancelled: Admin hủy (ngoại lệ)

    Preparing --> ReadyForPickup: Nhà hàng làm xong món
    ReadyForPickup --> Delivering: Shipper đã lấy món & bắt đầu giao
    Delivering --> Completed: Giao thành công & Invoice = Paid
    Delivering --> Cancelled: Admin hủy sau khi giao thất bại

    Completed --> [*]
    Cancelled --> [*]
```

### 4.2. Trạng thái Giao hàng (`DeliveryStatus` trên bảng `Deliveries`)

| Mã trạng thái | Tên tiếng Việt | Ý nghĩa | Tác nhân được phép chuyển tới | Điều kiện chuyển đổi |
| :--- | :--- | :--- | :--- | :--- |
| `Pending` | Chờ phân công | Delivery tạo cùng Order, chờ nhà hàng xác nhận | Hệ thống | Tự động tạo khi `Customer` đặt đơn |
| `Assigned` | Đã gán Shipper | Đã gửi yêu cầu tới Shipper được chọn | Hệ thống / `Admin` | `Order` đã `Confirmed` (hoặc khi gán lại Shipper mới) |
| `Accepted` | Đã nhận đơn | Shipper đồng ý giao đơn này | `Shipper` | `Delivery` đang ở `Assigned` |
| `Rejected` | Từ chối | Shipper từ chối nhận đơn | `Shipper` | `Delivery` đang ở `Assigned`, có lý do từ chối |
| `PickedUp` | Đã lấy món | Shipper đã nhận đồ ăn tại quán | `Shipper` | `Delivery` ở `Accepted` và `Order` ở `ReadyForPickup` |
| `Delivering` | Đang giao | Shipper đang di chuyển giao cho khách | `Shipper` | `Delivery` đang ở `PickedUp` |
| `Delivered` | Giao thành công | Đã giao tận tay khách hàng | `Shipper` | `Delivery` ở `Delivering` (và thu đủ COD nếu là COD) |
| `Failed` | Giao thất bại | Không giao được hàng (bom hàng, không liên lạc được...) | `Shipper` | `Delivery` ở `Delivering`, bắt buộc ghi lý do |
| `Cancelled` | Đã hủy giao | Lượt giao hàng bị hủy | Hệ thống / `Admin` | Khi `Order` chuyển sang `Cancelled` trước khi giao xong |

```mermaid
stateDiagram-v2
    [*] --> Pending: Tạo cùng Order
    Pending --> Assigned: Nhà hàng xác nhận Order
    Pending --> Cancelled: Order bị hủy khi Pending

    Assigned --> Accepted: Shipper nhận đơn
    Assigned --> Rejected: Shipper từ chối
    Assigned --> Cancelled: Order bị hủy

    Rejected --> [*]: Đóng lượt giao cũ, tạo Delivery mới nếu chọn lại Shipper

    Accepted --> PickedUp: Order ReadyForPickup & Shipper lấy món
    Accepted --> Cancelled: Admin hủy Order

    PickedUp --> Delivering: Bắt đầu di chuyển giao
    Delivering --> Delivered: Giao thành công
    Delivering --> Failed: Giao thất bại (ghi lý do)

    Failed --> [*]: Admin xử lý (Tạo Delivery mới hoặc Hủy Order)
    Delivered --> [*]
    Cancelled --> [*]
```

### 4.3. Trạng thái Thanh toán (`PaymentStatus` trên bảng `Invoices`)

| Mã trạng thái | Tên tiếng Việt | Ý nghĩa | Áp dụng cho | Quy tắc chuyển đổi |
| :--- | :--- | :--- | :--- | :--- |
| `Unpaid` | Chưa thanh toán | Hóa đơn mới tạo chưa thu tiền | `COD`, `Online` | Trạng thái khởi tạo mặc định khi tạo hóa đơn |
| `Paid` | Đã thanh toán | Đã thu tiền thành công | `COD`, `Online` | `Online`: cổng mô phỏng báo thành công; `COD`: Shipper xác nhận đã thu tiền khi giao xong |
| `Failed` | Thanh toán thất bại | Giao dịch Online không thành công | `Online` | Cổng mô phỏng trả về lỗi; cho phép khách thanh toán lại |
| `RefundPending` | Chờ hoàn tiền | Cần hoàn tiền cho khách | `Online` | Khi đơn đã `Paid` bị từ chối/hủy (`Cancelled`) |
| `Refunded` | Đã hoàn tiền | Đã hoàn tiền xong (mô phỏng) | `Online` | Từ `RefundPending` sau khi hệ thống/Admin xác nhận hoàn tiền |

**Quy tắc ràng buộc giữa Thanh toán và Đơn hàng:**
- **Không được đánh dấu `OrderStatus = Completed`** nếu `Invoice.PaymentStatus != Paid`.
- Với đơn `Online`, nếu nhà hàng từ chối đơn hoặc Admin hủy đơn khi `Invoice.PaymentStatus == Paid`, hệ thống tự động chuyển hóa đơn sang `RefundPending` để thực hiện quy trình mô phỏng hoàn tiền sang `Refunded`.

---

## 5. Quy trình chọn, phân công Shipper và cấu trúc Menu

### 5.1. Quy trình chọn và phân công Shipper
1. **Lọc danh sách Shipper khả dụng:** Hệ thống hiển thị các `Shippers` có `IsAvailable = true` (đang Online, không bị khóa) và chưa vượt ngưỡng đơn đang giao.
2. **Khách hàng chọn Shipper khi đặt hàng:** Khách hàng chọn 1 Shipper; hệ thống tạo `Order` và `Delivery` (`Pending`). Khi Nhà hàng xác nhận đơn (`Confirmed`), `Delivery` chuyển sang `Assigned`.
3. **Shipper phản hồi (`Accepted` / `Rejected`):**
   - Nếu `Accepted`: Tiếp tục quy trình lấy món và giao hàng.
   - Nếu `Rejected`: Đơn hàng vẫn giữ tiến độ của Nhà hàng; **Khách hàng** được chọn lại Shipper khác hoặc **Admin** điều phối lại. Hệ thống đóng `Delivery` cũ (`Rejected`) và tạo `Delivery` mới (`Assigned`) — **không bao giờ tồn tại 2 `Delivery` đang hoạt động cho cùng 1 `Order`**.
4. **Xử lý khi giao thất bại (`DeliveryStatus = Failed`):** Shipper ghi nhận lý do thất bại. **Admin** xem xét và thực hiện một trong 3 phương án: (1) Cho giao lại, (2) Điều phối Shipper khác (tạo `Delivery` mới), hoặc (3) Hủy đơn hàng (`OrderStatus = Cancelled`).

### 5.2. Cấu trúc phân cấp Menu (`Menus`, `MenuItems`, `Categories`)

Để vừa bám sát danh sách dữ liệu chính của giảng viên (`restaurants`, `menus`, `orders`, `order_items`, `shippers`, `deliveries`, `invoices`), vừa tránh trùng lặp dữ liệu và hỗ trợ tốt sản phẩm bàn giao **Template Menu**, cấu trúc thực đơn được thiết kế rõ ràng gồm 3 bảng:

| Bảng | Vai trò | Quan hệ |
| :--- | :--- | :--- |
| **`Menus`** | Đại diện cho **thực đơn của nhà hàng** (ví dụ: *Thực đơn chính*, *Thực đơn sáng*, *Combo trưa*). | `Restaurants (1) — (N) Menus` |
| **`Categories`** | Đại diện cho **danh mục món ăn** (ví dụ: *Món chính*, *Đồ uống*, *Tráng miệng*, *Món phụ*). | `Categories (1) — (N) MenuItems` |
| **`MenuItems`** | Đại diện cho **từng món ăn cụ thể** (tên món, giá bán, mô tả, hình ảnh, trạng thái còn/hết hàng). | `Menus (1) — (N) MenuItems`<br>`MenuItems (1) — (N) OrderItems` |

**Lý do lựa chọn thiết kế này:**
- Tách bạch **Thực đơn (`Menus`)** và **Món ăn (`MenuItems`)** giúp 1 nhà hàng quản lý được nhiều thực đơn (hoặc 1 thực đơn mặc định) mà không bị lặp thông tin tiêu đề/mô tả thực đơn trên từng dòng món ăn.
- Tách **`Categories`** giúp lọc món ăn nhanh, hiển thị **Template Menu** theo nhóm danh mục trực quan và thuận tiện khi cache Redis hoặc xuất báo cáo.
- `OrderItems` tham chiếu trực tiếp đến `MenuItems` (kèm lưu snapshot `UnitPrice` và `ItemName` tại thời điểm đặt để không bị sai lệch hóa đơn nếu sau này quán đổi giá).

---

## 6. Đề xuất phạm vi triển khai (Phù hợp 1 sinh viên làm cá nhân)

### 6.1. Phân biệt Chức năng Bắt buộc vs. Chức năng Mở rộng

| Nhóm | Chức năng Bắt buộc (Làm trước, ưu tiên hoàn thiện 100%) | Chức năng Mở rộng (Làm thêm nếu còn thời gian) |
| :--- | :--- | :--- |
| **Xác thực & Phân quyền** | - Đăng ký, Đăng nhập JWT.<br>- Phân quyền RBAC cho 4 vai trò: `Admin`, `Restaurant`, `Shipper`, `Customer`. | - Refresh Token, Quên mật khẩu qua Email, Đăng nhập Google. |
| **Dữ liệu & Nghiệp vụ cốt lõi** | - CRUD Nhà hàng (`Restaurants`), Thực đơn (`Menus`), Danh mục (`Categories`), Món ăn (`MenuItems`) có Soft Delete.<br>- Đặt món (`Orders`, `OrderItems`), chọn Shipper (`Shippers`), tạo và điều phối giao hàng (`Deliveries`).<br>- Quy trình trạng thái tách biệt `OrderStatus`, `DeliveryStatus`, `PaymentStatus`.<br>- Thanh toán `COD` và `Online` (API & giao diện mô phỏng + hoàn tiền mô phỏng) trên `Invoices`. | - Mã giảm giá (Voucher/Coupon).<br>- Đánh giá sao & bình luận nhà hàng/shipper.<br>- Tính phí ship động theo khoảng cách thực tế. |
| **Báo cáo & Xuất file** | - Dashboard đơn hàng & doanh thu (Admin, Nhà hàng).<br>- Xuất báo cáo **Excel, CSV, PDF**. | - Biểu đồ nâng cao theo từng danh mục món ăn. |
| **Realtime & GPS** | - **SignalR** cập nhật trạng thái `Order` và `Delivery` tức thì.<br>- **Deliveries** lưu tọa độ GPS mới nhất (`CurrentLatitude`, `CurrentLongitude`, `LastLocationUpdatedAt`), hiển thị lên bản đồ **Leaflet (OpenStreetMap)** kèm nút giả lập di chuyển GPS. | - Bảng `DeliveryLocations` lưu toàn bộ lịch sử tọa độ di chuyển.<br>- Vẽ tuyến đường thực tế (Routing API), tự động tính ETA. |
| **Kỹ thuật môn học** | - API Versioning (`v1`), Swagger, Postman.<br>- Audit Log, Soft Delete, Logging, Health Check.<br>- Redis Cache (cache danh sách nhà hàng/menu).<br>- Seed >= 2.000 bản ghi.<br>- Unit Test, Integration Test, Docker, GitHub Actions CI/CD. | - Tối ưu hiệu năng nâng cao, triển khai lên Cloud VPS/Azure. |

### 6.2. Đề xuất triển khai Realtime Update & GPS Tracking cho Bài tập lớn

1. **Realtime Update (ASP.NET Core SignalR):**
   - Tích hợp sẵn trong `.NET 9` qua `OrderTrackingHub` (phân Group theo `order-{orderId}`, `restaurant-{restaurantId}`, `shipper-{shipperId}`).
   - Khi có thay đổi về `OrderStatus`, `DeliveryStatus` hoặc `PaymentStatus`, Service gọi `IHubContext<OrderTrackingHub>` đẩy sự kiện tức thì tới Frontend.
2. **GPS Tracking (Lưu tọa độ mới nhất + Tùy chọn lịch sử):**
   - **Phần bắt buộc để demo:** Bảng `Deliveries` lưu vị trí GPS mới nhất của Shipper (`CurrentLatitude`, `CurrentLongitude`, `LastLocationUpdatedAt`). Khi Shipper gọi API/SignalR `UpdateLocation`, backend cập nhật tọa độ mới nhất vào `Deliveries` và phát sự kiện `ShipperLocationUpdated` lên bản đồ **Leaflet.js + OpenStreetMap** (miễn phí, không cần API Key). Giao diện Shipper có nút **"Giả lập di chuyển GPS"** để demo trực tiếp khi bảo vệ.
   - **Phần mở rộng:** Bổ sung bảng `DeliveryLocations` (`Id`, `DeliveryId`, `Latitude`, `Longitude`, `RecordedAt`) nếu muốn lưu lại toàn bộ lịch sử hành trình tọa độ để vẽ lại quãng đường đã đi.
3. **Sản phẩm bàn giao giao diện (Frontend HTML/CSS/JS thuần):**
   - **Flow đặt hàng – giao hàng:** Trang đặt món cho Khách hàng + màn hình xử lý cho Nhà hàng + màn hình nhận/giao đơn cho Shipper.
   - **Template Menu:** Giao diện hiển thị Thực đơn theo danh mục + CRUD món ăn cho Nhà hàng.
   - **Dashboard Đơn hàng:** Bảng tổng hợp đơn hàng theo trạng thái, doanh thu theo ngày/tháng, nút xuất Excel/CSV/PDF.

---

## 7. Các quyết định đã thống nhất trước khi thiết kế Database

Các quy tắc và phạm vi dưới đây đã được chốt làm căn cứ trực tiếp cho **Nhiệm vụ 03: Thiết kế Database & Entities**:

1. **Tài khoản và Phân quyền (`Users` & RBAC):**
   - Sử dụng **một bảng `Users` chung** để quản lý thông tin đăng nhập, cấp phát **JWT** và phân quyền **RBAC** cho cả 4 tác nhân (`Admin`, `Restaurant`, `Shipper`, `Customer`).
   - Bảng `Restaurants` liên kết **1-1** với `Users`.
   - Bảng `Shippers` liên kết **1-1** với `Users`.
   - `Admin` và `Customer` sử dụng trực tiếp tài khoản trong bảng `Users`, không bắt buộc phải tạo bảng riêng.
2. **Đơn hàng (`Orders`):**
   - Mỗi đơn hàng chỉ thuộc về **một nhà hàng duy nhất** (`Orders.RestaurantId`).
   - Không sử dụng trạng thái `Failed` trong `OrderStatus`.
3. **Thanh toán (`Invoices` & `PaymentStatus`):**
   - Hỗ trợ **COD** và **Online** (API & giao diện mô phỏng tách biệt để sẵn sàng nâng cấp Sandbox sau này).
   - Tách `PaymentStatus` (`Unpaid`, `Paid`, `Failed`, `RefundPending`, `Refunded`) khỏi `OrderStatus`.
   - Có quy trình mô phỏng hoàn tiền khi đơn đã thanh toán Online bị từ chối/hủy; không đánh dấu `OrderStatus = Completed` khi chưa `Paid`.
4. **Cấu trúc Menu & GPS Tracking:**
   - Tách rõ `Menus` (thực đơn), `Categories` (danh mục) và `MenuItems` (món ăn).
   - `Deliveries` lưu tọa độ GPS mới nhất để demo Realtime; đề xuất `DeliveryLocations` là bảng mở rộng lưu lịch sử tọa độ.
5. **Dữ liệu mẫu (Seed Data):**
   - Tổng số bản ghi mẫu tối thiểu **2.000 bản ghi**, phân bổ hợp lý qua `Users`, `Restaurants`, `Menus`, `Categories`, `MenuItems`, `Shippers`, `Orders`, `OrderItems`, `Deliveries` và `Invoices`, đảm bảo toàn vẹn khóa chính/khóa ngoại.
6. **Phân công Shipper (`Deliveries` & `DeliveryStatus`):**
   - Tạo `Delivery` (`Pending`) ngay khi Khách hàng đặt đơn và chọn Shipper; chuyển `Assigned` khi Nhà hàng xác nhận đơn.
   - Quản lý trạng thái giao hàng độc lập qua `DeliveryStatus` (`Pending`, `Assigned`, `Accepted`, `Rejected`, `PickedUp`, `Delivering`, `Delivered`, `Failed`, `Cancelled`).
   - Không tạo nhiều `Delivery` đang hoạt động đồng thời cho cùng 1 đơn hàng. Khi `Rejected` hoặc `Failed`, Khách hàng chọn lại hoặc Admin điều phối lại.
