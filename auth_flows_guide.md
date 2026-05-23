# Hướng Dẫn Tích Hợp Các Luồng Nghiệp Vụ Xác Thực Vào Mobile App

Tài liệu này hướng dẫn chi tiết cách tích hợp các luồng hoạt động: **Quên mật khẩu**, **Đổi email**, **Đổi số điện thoại (SĐT)** và **Xác thực lại (Verify/Resend OTP)** từ hệ thống Backend API vào ứng dụng Mobile.

---

## 📌 Thông Tin Chung (Common Setup)

*   **Base URL:** `http://<domain_hoac_ip>/api/v1`
*   **Content-Type:** `application/json`
*   **Authentication (JWT):** Đối với các API yêu cầu đăng nhập, cần gửi Token ở Header:
    ```http
    Authorization: Bearer <your_access_token>
    ```

---

## 1. Luồng Hoạt Động: Quên Mật Khẩu (Forgot Password)

Luồng này cho phép người dùng đặt lại mật khẩu bằng cách xác thực qua mã OTP được gửi về Email/Số điện thoại đã đăng ký.

### 🔄 Sơ đồ hoạt động (Mermaid)

```mermaid
sequenceDiagram
    actor User as Người dùng (Mobile App)
    participant App as Mobile App
    participant API as Backend API
    participant Email as Email Service

    User->>App: Nhập Email/SĐT & nhấn "Gửi mã OTP"
    App->>API: POST /auth/forgot-password/request-otp (PhoneOrEmail)
    API->>API: Tìm kiếm User & Sinh OTP mới (RESET_PASSWORD)
    API-->>Email: Gửi email OTP đặt lại mật khẩu
    API-->>App: Trả về 200 OK (Thông báo đã gửi OTP)
    App->>User: Hiển thị màn hình nhập OTP & Mật khẩu mới

    User->>App: Nhập OTP & Mật khẩu mới
    App->>API: POST /auth/forgot-password/confirm (PhoneOrEmail, Code, NewPassword)
    API->>API: Kiểm tra OTP & Cập nhật PasswordHash mới
    API-->>App: Trả về 200 OK (Đặt lại mật khẩu thành công)
    App->>User: Thông báo thành công & Chuyển đến màn Đăng nhập
```

### 📋 Chi tiết các API Tích Hợp

#### Bước 1: Yêu cầu gửi mã OTP đặt lại mật khẩu
*   **Endpoint:** `POST /auth/forgot-password/request-otp`
*   **Authentication:** Không yêu cầu (Public)
*   **Request Body (JSON):**
    ```json
    {
      "phoneOrEmail": "user@example.com"
    }
    ```
*   **Response (Thành công - 200 OK):**
    ```json
    {
      "success": true,
      "message": "OTP đặt lại mật khẩu đã được gửi.",
      "data": null
    }
    ```

#### Bước 2: Xác nhận OTP và đặt mật khẩu mới
*   **Endpoint:** `POST /auth/forgot-password/confirm`
*   **Authentication:** Không yêu cầu (Public)
*   **Request Body (JSON):**
    ```json
    {
      "phoneOrEmail": "user@example.com",
      "code": "123456",
      "newPassword": "MyNewSecurePassword123!"
    }
    ```
*   **Response (Thành công - 200 OK):**
    ```json
    {
      "success": true,
      "message": "Đặt lại mật khẩu thành công.",
      "data": null
    }
    ```

> [!WARNING]
> **Giới hạn nhập sai:** Nếu nhập sai OTP quá 5 lần (`AttemptCount >= 5`), OTP đó sẽ bị khóa. Người dùng sẽ cần yêu cầu lại OTP mới để tiếp tục.

---

## 2. Luồng Hoạt Động: Đổi Email (Change Email)

Khi người dùng đang đăng nhập và muốn thay đổi Email liên kết với tài khoản. Email mới sẽ được lưu ở trạng thái chờ xác thực (`PendingEmail`), tài khoản sẽ tạm thời bị hủy xác thực (`IsVerified = false`) cho đến khi nhập mã OTP gửi tới Email cũ để xác nhận.

### 🔄 Sơ đồ hoạt động (Mermaid)

```mermaid
sequenceDiagram
    actor User as Người dùng (Mobile App)
    participant App as Mobile App
    participant API as Backend API
    participant Email as Email Service

    User->>App: Nhập Email mới & Yêu cầu cập nhật
    App->>API: PUT /users/me (Gửi kèm JWT, body chứa Email mới)
    API->>API: 1. Kiểm tra Email mới trùng lặp<br/>2. Lưu vào PendingEmail<br/>3. Set IsVerified = false<br/>4. Sinh OTP (VERIFY_EMAIL_CHANGE)
    API-->>Email: Gửi OTP xác thực đổi Email đến Email cũ (user.Email)
    API-->>App: Trả về 200 OK (Vui lòng xác thực OTP)
    App->>User: Hiển thị màn hình nhập OTP

    User->>App: Nhập OTP
    App->>API: POST /users/me/verify-email-change (Code)
    API->>API: 1. Kiểm tra OTP khớp khớp?<br/>2. Cập nhật user.Email = PendingEmail<br/>3. Set PendingEmail = null<br/>4. Set IsVerified = true
    API-->>App: Trả về 200 OK (Đổi email thành công)
    App->>User: Thông báo thành công
```

### 📋 Chi tiết các API Tích Hợp

#### Bước 1: Yêu cầu đổi Email (Cập nhật Profile)
*   **Endpoint:** `PUT /users/me`
*   **Authentication:** **Yêu cầu JWT** (Bearer Token)
*   **Request Body (JSON):**
    ```json
    {
      "email": "new_email@example.com"
    }
    ```
*   **Response (Thành công - 200 OK):**
    ```json
    {
      "success": true,
      "message": "Đã gửi yêu cầu cập nhật. Vui lòng xác thực OTP để hoàn tất.",
      "data": null
    }
    ```

#### Bước 2: Xác thực mã OTP để kích hoạt Email mới
*   **Endpoint:** `POST /users/me/verify-email-change`
*   **Authentication:** **Yêu cầu JWT** (Bearer Token)
*   **Request Body (JSON):**
    ```json
    {
      "code": "123456"
    }
    ```
*   **Response (Thành công - 200 OK):**
    ```json
    {
      "success": true,
      "message": "Đổi email thành công.",
      "data": null
    }
    ```

> [!IMPORTANT]
> **Cơ chế gửi OTP:** Theo logic Backend hiện tại, mã OTP đổi email (`VERIFY_EMAIL_CHANGE`) sẽ được gửi đến **Email hiện tại (Email cũ)** đang hoạt động của người dùng (`user.Email`) nhằm bảo mật, xác thực rằng chính chủ sở hữu tài khoản đang thực hiện thay đổi này.

---

## 3. Luồng Hoạt Động: Đổi Số Điện Thoại (Change Phone)

Tương tự như đổi Email, Số điện thoại mới sẽ được lưu tạm vào `PendingPhone`. Mã OTP xác thực sẽ được gửi qua Email hiện tại để xác nhận thay đổi này.

### 🔄 Sơ đồ hoạt động (Mermaid)

```mermaid
sequenceDiagram
    actor User as Người dùng (Mobile App)
    participant App as Mobile App
    participant API as Backend API
    participant Email as Email Service

    User->>App: Nhập SĐT mới & Yêu cầu cập nhật
    App->>API: PUT /users/me (Gửi kèm JWT, body chứa SĐT mới)
    API->>API: 1. Kiểm tra SĐT trùng lặp<br/>2. Lưu vào PendingPhone<br/>3. Set IsVerified = false<br/>4. Sinh OTP (VERIFY_INFO_CHANGE)
    API-->>Email: Gửi OTP đổi thông tin đến Email của user
    API-->>App: Trả về 200 OK (Vui lòng xác thực OTP)
    App->>User: Hiển thị màn hình nhập OTP

    User->>App: Nhập OTP
    App->>API: POST /users/me/verify-phone-change (Code)
    API->>API: 1. Kiểm tra OTP khớp?<br/>2. Cập nhật user.Phone = PendingPhone<br/>3. Set PendingPhone = null<br/>4. Set IsVerified = true
    API-->>App: Trả về 200 OK (Đổi số điện thoại thành công)
    App->>User: Thông báo đổi SĐT thành công
```

### 📋 Chi tiết các API Tích Hợp

#### Bước 1: Yêu cầu đổi Số điện thoại (Cập nhật Profile)
*   **Endpoint:** `PUT /users/me`
*   **Authentication:** **Yêu cầu JWT** (Bearer Token)
*   **Request Body (JSON):**
    ```json
    {
      "phone": "0987654321"
    }
    ```
*   **Response (Thành công - 200 OK):**
    ```json
    {
      "success": true,
      "message": "Đã gửi yêu cầu cập nhật. Vui lòng xác thực OTP để hoàn tất.",
      "data": null
    }
    ```

#### Bước 2: Xác thực mã OTP để kích hoạt Số điện thoại mới
*   **Endpoint:** `POST /users/me/verify-phone-change`
*   **Authentication:** **Yêu cầu JWT** (Bearer Token)
*   **Request Body (JSON):**
    ```json
    {
      "code": "123456"
    }
    ```
*   **Response (Thành công - 200 OK):**
    ```json
    {
      "success": true,
      "message": "Đổi số điện thoại thành công.",
      "data": null
    }
    ```

> [!IMPORTANT]
> **Điều kiện tiên quyết:** Backend gửi OTP xác thực số điện thoại (`VERIFY_INFO_CHANGE`) qua **Email** của người dùng (`user.Email`). Vì vậy, tài khoản bắt buộc phải có Email hợp lệ đã xác thực để nhận được mã này.

---

## 4. Luồng Hoạt Động: Xác Thực Lại Tài Khoản (Re-verify / Registration / Resend OTP)

Luồng này áp dụng khi người dùng:
1.  Đăng ký tài khoản mới nhưng chưa xác thực OTP để kích hoạt.
2.  Đăng nhập và nhận được mã lỗi `EMAIL_NOT_VERIFIED` từ API đăng nhập (vì tài khoản chưa verify).
3.  Cần bấm nút "Gửi lại OTP" vì mã OTP cũ đã hết hạn 5 phút.

### 🔄 Sơ đồ hoạt động (Mermaid)

```mermaid
sequenceDiagram
    actor User as Người dùng (Mobile App)
    participant App as Mobile App
    participant API as Backend API
    participant Email as Email Service

    alt Trường hợp Đăng nhập chưa Verify
        App->>API: POST /auth/login
        API-->>App: Trả về ErrorCode: "EMAIL_NOT_VERIFIED"
        App->>User: Hiển thị màn hình Xác thực OTP & nút "Gửi lại OTP"
    end

    opt Khi nhấn "Gửi lại OTP" hoặc mã cũ hết hạn
        User->>App: Nhấn nút "Gửi lại mã"
        App->>API: POST /auth/request-otp (PhoneOrEmail, Purpose = "REGISTER")
        API->>API: Sinh OTP mới cho REGISTER
        API-->>Email: Gửi OTP kích hoạt tài khoản
        API-->>App: Trả về 200 OK (OTP đã được gửi)
    end

    User->>App: Nhập OTP nhận được
    App->>API: POST /auth/verify-otp (PhoneOrEmail, Purpose = "REGISTER", Code)
    API->>API: Kiểm tra OTP & Kích hoạt IsVerified = true
    API-->>App: Trả về 200 OK (Xác thực OTP thành công)
    App->>User: Thông báo thành công & cho phép Đăng nhập lại
```

### 📋 Chi tiết các API Tích Hợp

#### Bước 1: Yêu cầu gửi lại mã OTP (Resend OTP)
*   **Endpoint:** `POST /auth/request-otp`
*   **Authentication:** Không yêu cầu (Public)
*   **Request Body (JSON):**
    ```json
    {
      "phoneOrEmail": "user@example.com",
      "purpose": "REGISTER"
    }
    ```
*   **Response (Thành công - 200 OK):**
    ```json
    {
      "success": true,
      "message": "OTP đã được gửi.",
      "data": null
    }
    ```

#### Bước 2: Xác thực mã OTP kích hoạt tài khoản (Verify OTP)
*   **Endpoint:** `POST /auth/verify-otp`
*   **Authentication:** Không yêu cầu (Public)
*   **Request Body (JSON):**
    ```json
    {
      "phoneOrEmail": "user@example.com",
      "purpose": "REGISTER",
      "code": "123456"
    }
    ```
*   **Response (Thành công - 200 OK):**
    ```json
    {
      "success": true,
      "message": "Xác thực OTP thành công.",
      "data": null
    }
    ```

---

## 💡 Lưu ý chung cho Mobile App

1.  **Quản lý Trạng thái Đăng Nhập khi Đổi Email/SĐT:**
    *   Khi người dùng gọi `PUT /users/me` để thay đổi email hoặc số điện thoại, Backend sẽ lập tức chuyển trạng thái của user thành `IsVerified = false`.
    *   Lúc này, nếu người dùng tắt app hoặc đăng xuất, khi đăng nhập lại, API Login sẽ trả về mã lỗi `"EMAIL_NOT_VERIFIED"`. 
    *   Do đó, App cần có màn hình xử lý trạng thái chưa xác thực này để dẫn người dùng đến màn nhập OTP xác thực lại tài khoản (Mục 4).

2.  **Thời hạn OTP:**
    *   Mã OTP chỉ tồn tại trong vòng **5 phút** và tối đa **5 lần nhập sai**.
    *   Mobile App nên hiển thị đếm ngược thời gian (Countdown 5 phút) để người dùng biết khi nào mã hết hiệu lực và kích hoạt nút "Gửi lại OTP".

3.  **Xác định Purpose khi xác thực:**
    *   Hãy truyền đúng giá trị `purpose` tương ứng với từng luồng trong API `request-otp` hoặc `verify-otp`:
        *   `REGISTER`: Đăng ký & Kích hoạt tài khoản.
        *   `RESET_PASSWORD`: Đặt lại mật khẩu bị quên.
        *   `VERIFY_EMAIL_CHANGE`: Thay đổi Email.
        *   `VERIFY_INFO_CHANGE`: Thay đổi Số điện thoại.
