# Luồng Hoạt Động (Flow) Thanh Toán Và Nạp Tiền Của Người Dùng

Tài liệu này mô tả chi tiết quy trình (flow) liên quan đến chức năng thanh toán sạc điện và nạp tiền vào ví của người dùng. Các luồng dưới đây bao gồm tất cả các bước tương tác từ ứng dụng (App) đến backend, database và hệ thống cổng thanh toán VNPay.

---

## 1. Luồng 1: Người dùng muốn sạc điện (Kiểm tra số dư Ví trước khi sạc)

### Khái quát:

Người dùng không thể bắt đầu một phiên sạc nếu ví không đủ số dư so với "Mức tiền sạc mục tiêu" (`TargetAmount`) mà người dùng tự chọn. Đây là bước kiểm tra an toàn để đảm bảo hệ thống không bị nợ xấu.

### Các bước hoạt động:

1. **Kiểm tra thông tin ví hiện tại**
   - **Frontend gọi API:** `GET /api/v1/wallets/me`
   - **Mục đích:** Để hiển thị số dư hiện tại của người dùng trước khi họ xác nhận sạc. Nếu API trả về `0` (hoặc số dư thấp), App sẽ hiển thị cảnh báo yêu cầu người dùng nạp thêm tiền.
   - **Quy trình nhầm:** Nếu người dùng chưa từng có ví, Backend sẽ tự động gọi logic `GetOrCreateByUserIdAsync` để khởi tạo cho họ một ví với số dư là `0 VNĐ`.

2. **Người dùng bắt đầu phiên sạc**
   - **Frontend gọi API:** `POST /api/v1/charging-sessions`
   - **Tham số truyền lên (Body):**
     ```json
     {
       "chargerId": "guid-cua-tru-sac",
       "targetAmount": 100000
     }
     ```
   - **Quy tắc bên trong Backend:**
     - Kiểm tra `TargetAmount` có phải ≥ `100.000` hay không?
     - Đọc số dư hiện có trong Ví của người dùng (Wallet Balance).
     - So sánh: Nếu `Wallet.Balance < TargetAmount` -> **Backend từ chối phiên sạc**, ném lỗi 400 Bad Request kèm thông báo "Số dư ví không đủ để bắt đầu lượt sạc với số tiền yêu cầu."
     - Nếu thỏa mãn tất cả: Backend tạo thành công một phiên sạc mang trạng thái `CREATED`.

---

## 2. Luồng 2: Nạp tiền vào Ví thông qua VNPay (Vòng đời của giao dịch Nạp tiền)

### Khái quát:

Để sạc được, người dùng cần chuẩn bị tiền trong ví. Việc nạp tiền sẽ được ủy quyền cho hệ thống VNPay.

### Các bước hoạt động:

1. **Khởi tạo giao dịch Nạp tiền**
   - **Frontend gọi API:** `POST /api/v1/wallets/me/topup/vnpay`
   - **Tham số truyền lên (Body):**
     ```json
     {
       "amount": 200000,
       "description": "Nạp 200k vào tài khoản"
     }
     ```
   - **Xử lý tại Backend:**
     - Thiết lập một đối tượng `PaymentTransaction` mang trạng thái `PENDING`, loại Cổng `VNPAY`.
     - Lưu Transaction này vào Database để chờ kết quả.
     - Sử dụng Class `VnPayLibrary` và `VnPayConfig` (Có chứa SecretKey) mã hóa chữ ký (HMACSHA512).
     - Trả về cho Frontend 1 link Redirect dạng chuỗi dài: `https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?vnp_Amount=20000000&vnp_TxnRef=...`
2. **Khách hàng chuyển hướng thanh toán**
   - Frontend thay vì thao tác trong ứng dụng sẽ mở link `PaymentUrl` (Vừa nhận về) thông qua một WebView hoặc Trình duyệt web máy tính.
   - Khách hàng điền thông tin thẻ ngân hàng thử nghiệm tại màn hình của VNPay.

3. **Cổng Sandbox VNPay đánh giá kết quả và phản hồi (IPN Webhook)**
   - **VNPay TỰ ĐỘNG gọi đến Backend bằng Webhook:** `GET /api/v1/payments/vnpay-ipn?...Các tham số kết quả do vnpay sinh ra...`
   - **Xử lý tại Backend (Webhook):**
     - Đọc chữ ký bảo mật ở cuối tin nhắn và so với khoá cấu hình ở backend để xác định yêu cầu gọi đến này đúng 100% đến từ tổ chức VNPay chứ không phải đường link hacker Fake.
     - Nếu "Thành công" (`vnp_ResponseCode == 00`):
       - Đổi `PaymentTransaction.Status` thành `SUCCESS`.
       - Lập tức cộng tiền (+ Amount) vào số dư của `Wallet`.
       - Sinh ra thêm một dòng nhật ký dòng tiền `WalletTransaction` dạng `TOPUP` nhằm có cơ sở minh chứng cộng tiền.
   - Luồng này chạy ngầm phía Server-To-Server.
4. **Đưa khách hàng về ứng dụng của mình (Tùy chọn)**
   - Sandbox VNPay sau khi kết thúc, cũng redirect trình duyệt web của khách hàng về link mà nhà cung cấp đã chọn ban đầu `vnp_ReturnUrl`.
   - Frontend hứng link này, báo hiệu màn hình nạp "Thành công" và gọi lại API `GET /api/v1/wallets/me` để thấy ví đã được tăng balance.

---

## 3. Luồng 3: Thanh toán Hóa Đơn Sạc Bằng Ví (Sau khi sạc xong)

### Khái quát:

Đây là khâu cuối cùng. Sau khi quá trình sạc kết thúc thực tế (Từ trạm sạc gửi ACK báo dừng sạc thành công về backend qua MQTT). Backend đã chốt được số tiền tiêu hao và sinh ra thực thể `Invoice` với trạng thái là `UNPAID` (Chưa thanh toán).

### Các bước hoạt động:

1. **Lấy danh sách Hóa Đơn chưa thanh toán**
   - **Frontend gọi API:** `GET /api/v1/invoices?status=1` (1 là mã code của Status Chưa Thanh toán).
   - Hiển thị danh sách các Hóa đơn còn nợ của người dùng, cho phép người dùng click "Thanh toán".

2. **Người dùng thanh toán trực tiếp**
   - **Frontend gọi API:** `POST /api/v1/invoices/{invoiceId}/pay`
   - **Mục đích:** Người dùng đồng ý lấy tiến trong Ví điện tử trừ và chi trả cho Hóa Đơn.
   - **Xử lý trong Backend (`InvoiceService.cs`):**
     - Đọc thông tin Hóa Đơn tương ứng với ID, nếu Hóa đơn này _không phải_ của người dùng đó (Ví dụ cố tình lấy ID để can thiệp hóa đơn bên ngoài) -> chặn bằng mã `403`.
     - Nếu Hóa đơn đã được thanh toán (`PAID` hay `2`) -> chặn.
     - Kiểm tra số dư Ví: Tương tự như bước CreateSession, lại gọi `GetOrCreateByUserIdAsync` để xác minh. Nếu không có đủ tiền ở trong ví so với tổng tiền bị chốt ở Hóa đơn thì từ chối. (App lúc này sẽ bật Dialog yêu cầu "Bạn cần nạp thêm abc VNĐ để tất toán").
     - Hoàn thành giao dịch: Trừ tiền ở Ví người dùng (`Wallet.Balance -= Invoice.Amount`).
     - Lập bảng giao dịch: Tạo và ghi nhật ký 1 bản ghi `WalletTransaction` dạng `PAYMENT` (Thanh toán). Giá trị là âm (`- Amount`).
     - Đánh dấu trên DB: Đổi mục trạng thái của Hóa đơn thành `PAID` và ghi thời gian thanh toán `PaidAt`.
   - **Kết quả:** Trả về thông tin Hóa Đơn JSON mang trạng thái `PAID` cho Client cập nhật giao diện.

---

## 4. Luồng 4: Thanh toán Trực tiếp Hóa Đơn bằng thẻ VNPay (Không thông qua Ví)

### Khái quát:

Trường hợp khách hàng không muốn nạp tiền vào ví mà muốn dùng thẻ ngân hàng (VNPay) trả thẳng cho Hóa đơn đang nợ.

### Các bước hoạt động:

1. **Khởi tạo thanh toán hóa đơn bằng VNPay**
   - **Frontend gọi API:** `POST /api/v1/invoices/{invoiceId}/pay-vnpay`
   - **Xử lý tại Backend (`InvoiceService`):**
     - Đọc thông tin Hóa đơn (`status`, có phải của `user` đang thao tác không).
     - Thiết lập một thực thể `PaymentTransaction` mang loại (Type) là `INVOICE_PAYMENT`, gán `TargetId` bằng ID của Hóa đơn.
     - Sinh ra URL điều hướng sang cổng Sandbox giống hệt luồng Nạp Tiền.
   - **Kết quả:** Trả về cho Frontend link `PaymentUrl` của VNPay.

2. **Cổng Sandbox VNPay xác nhận và thực thi IPN Webhook**
   - Khách hàng điền thông tin thẻ trên giao diện VNPay.
   - Khi thành công, VNPay gọi ngầm lại webhook `GET /api/v1/payments/vnpay-ipn`.
   - **Xử lý tại Backend (`VnPayService` nhánh INVOICE_PAYMENT):**
     - Nhận thấy `transaction.Type == INVOICE_PAYMENT`, backend lấy `TargetId` ra để dò tìm Hóa đơn tương ứng.
     - Lập tức đổi trạng thái Hóa Đơn (`Invoice`) này sang `PAID` (Đã thanh toán) và lưu thời gian chốt `PaidAt = DateTime.UtcNow`.
     - Không can thiệp đổi số dư ví vì khách hàng dùng tiền ngoại vi trả thẳng chứ không Nạp vào ví.
   - Luồng kết thúc, hóa đơn được thanh toán xong xuôi.
