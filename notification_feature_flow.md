# Flow Chức Năng Quản Lý Thông Báo (Admin CMS)

## Tổng Quan Hệ Thống

Chức năng quản lý thông báo cho phép Admin tạo, gửi, lên lịch, chỉnh sửa và theo dõi thống kê đọc thông báo đến 3 đối tượng: **Toàn hệ thống (Broadcast)**, **Cá nhân**, và **Nhóm người dùng**. Thông báo được gửi realtime qua Firebase Cloud Messaging (FCM) và lưu trữ vào DB để theo dõi báo cáo.

---

## Module 1 — Tải Danh Sách Thông Báo

```mermaid
sequenceDiagram
    participant Admin as 👤 Admin
    participant UI as NotificationsPage (CMS)
    participant API as POST /api/v1/admin/notifications (GET)
    participant DB as PostgreSQL

    Admin->>UI: Truy cập trang Quản lý thông báo
    UI->>API: GET /api/v1/admin/notifications?isSent=true&page=1&pageSize=20
    API->>DB: SELECT notifications WHERE isSent=true ORDER BY createdAt DESC
    DB-->>API: Danh sách Notification records
    API->>DB: SELECT COUNT(users) AS sentCount (nếu Broadcast)
    API->>DB: SELECT COUNT(notification_read_statuses) AS readCount
    API-->>UI: PagedResult<AdminNotificationDto> { sentCount, readCount, readRatio }
    UI-->>Admin: Hiển thị bảng "Đã gửi" với cột Tỷ lệ đọc (Progress bar)

    Admin->>UI: Click tab "Hàng chờ"
    UI->>API: GET /api/v1/admin/notifications?isSent=false
    API->>DB: SELECT notifications WHERE isSent=false
    DB-->>API: Danh sách thông báo chưa gửi
    API-->>UI: PagedResult
    UI-->>Admin: Hiển thị bảng "Hàng chờ" kèm thời gian hẹn gửi
```

---

## Module 2 — Gửi Thông Báo Ngay Lập Tức (3 Đối Tượng)

```mermaid
sequenceDiagram
    participant Admin as 👤 Admin
    participant UI as NotificationsPage (CMS)
    participant API as Backend API
    participant SVC as NotificationService
    participant DB as PostgreSQL
    participant FCM as Firebase FCM

    Admin->>UI: Click "Tạo thông báo mới" → mở Modal
    Admin->>UI: Điền Title, Body, Type
    Admin->>UI: Chọn đối tượng nhận

    alt Broadcast (Toàn hệ thống)
        Admin->>UI: Chọn "Tất cả" (userId=null, userIds=null)
        UI->>API: POST /api/v1/admin/notifications { title, body, type }
        API->>SVC: AdminSendNotificationAsync(req)
        SVC->>DB: INSERT INTO notifications (user_id=Guid.Empty, is_sent=true, sent_at=now) — 1 bản ghi duy nhất
        SVC->>DB: SELECT fcm_token FROM user_devices (tất cả thiết bị)
        SVC->>FCM: SendEachForMulticastAsync(tokens[], batch 500)
        FCM-->>SVC: Response (successCount / failureCount)
        API-->>UI: { success: true, data: "Đã gửi Broadcast..." }
        UI-->>Admin: Toast thành công

    else Gửi cho 1 người (Single)
        Admin->>UI: Chọn "Một người" → chọn user từ danh sách
        UI->>API: POST { title, body, type, userId: "uuid" }
        API->>SVC: AdminSendNotificationAsync(req)
        SVC->>DB: INSERT INTO notifications (user_id=userId, is_sent=true)
        SVC->>DB: SELECT fcm_token FROM user_devices WHERE user_id=userId
        SVC->>FCM: SendEachForMulticastAsync(tokens[])
        FCM-->>SVC: Response
        API-->>UI: { success: true }
        UI-->>Admin: Toast thành công

    else Gửi cho nhóm (Group)
        Admin->>UI: Chọn "Nhóm user" → chọn nhiều user
        UI->>API: POST { title, body, type, userIds: ["uuid1", "uuid2", ...] }
        API->>SVC: AdminSendNotificationAsync(req)
        SVC->>DB: INSERT INTO notifications (user_id=uid) x N bản ghi (1 cho mỗi user)
        loop Mỗi userId trong nhóm
            SVC->>DB: SELECT fcm_token FROM user_devices WHERE user_id=uid
        end
        SVC->>FCM: SendEachForMulticastAsync(allGroupTokens[], batch 500)
        FCM-->>SVC: Response
        API-->>UI: { success: true, data: "Đã gửi cho N người..." }
        UI-->>Admin: Toast thành công
    end

    UI->>UI: Gọi lại fetchSentNotifications() để refresh bảng
```

---

## Module 3 — Lên Lịch Gửi Thông Báo (Scheduled)

```mermaid
sequenceDiagram
    participant Admin as 👤 Admin
    participant UI as NotificationsPage (CMS)
    participant API as Backend API
    participant SVC as NotificationService
    participant DB as PostgreSQL
    participant Worker as ScheduledNotificationWorker
    participant FCM as Firebase FCM

    Admin->>UI: Bật switch "Đặt lịch gửi"
    Admin->>UI: Chọn ngày & giờ gửi
    Admin->>UI: Click "Lên lịch gửi"
    UI->>API: POST /api/v1/admin/notifications { ..., scheduledAt: "2026-05-25T09:00:00Z" }
    API->>SVC: AdminSendNotificationAsync(req)
    SVC->>DB: INSERT INTO notifications (is_sent=false, scheduled_at='2026-05-25T09:00:00Z')
    API-->>UI: { success: true, data: "Đã lên lịch Broadcast..." }
    UI-->>Admin: Toast thành công, thông báo xuất hiện trong tab "Hàng chờ"

    Note over Worker: PeriodicTimer quét mỗi 30 giây
    Worker->>DB: SELECT * FROM notifications WHERE is_sent=false AND scheduled_at <= NOW()
    DB-->>Worker: Trả về thông báo đến hạn gửi

    loop Mỗi thông báo đến hạn
        alt Broadcast (UserId = Guid.Empty)
            Worker->>DB: SELECT fcm_token FROM user_devices (ALL)
            Worker->>FCM: SendEachForMulticastAsync(allTokens[], batch 500)
        else Cá nhân / Nhóm
            Worker->>DB: SELECT fcm_token FROM user_devices WHERE user_id=uid
            Worker->>FCM: SendEachForMulticastAsync(tokens[])
        end
        Worker->>DB: UPDATE notifications SET is_sent=true, sent_at=NOW()
    end

    Worker->>DB: SaveChangesAsync()
    Note over Worker: Log: "Processed N scheduled notifications"
```

---

## Module 4 — Chỉnh Sửa Thông Báo Chưa Gửi

```mermaid
sequenceDiagram
    participant Admin as 👤 Admin
    participant UI as NotificationsPage (CMS)
    participant API as Backend API
    participant DB as PostgreSQL
    participant FCM as Firebase FCM

    Admin->>UI: Click icon ✏️ trên thông báo ở tab "Hàng chờ"
    UI->>UI: Mở Modal chỉnh sửa với dữ liệu đã điền sẵn
    Admin->>UI: Sửa Title / Body / lịch hẹn
    Admin->>UI: Click "Lưu thay đổi"

    UI->>API: PUT /api/v1/admin/notifications/{id} { title, body, type, scheduledAt }
    API->>DB: SELECT notification WHERE id={id}

    alt Notification đã gửi (isSent=true)
        API-->>UI: 400 Bad Request "Không thể cập nhật thông báo đã gửi"
        UI-->>Admin: Thông báo lỗi
    else Notification chưa gửi
        alt scheduledAt trong tương lai
            API->>DB: UPDATE notifications SET title, body, scheduled_at (giữ is_sent=false)
            API-->>UI: { success: true, "Cập nhật thành công" }
        else scheduledAt đã qua hoặc không có lịch → Gửi ngay
            API->>DB: UPDATE notifications SET is_sent=true, sent_at=NOW(), scheduled_at=null
            API->>DB: SELECT fcm_token FROM user_devices (theo loại Broadcast/Single)
            API->>FCM: SendEachForMulticastAsync(tokens[])
            FCM-->>API: Response
            API-->>UI: { success: true }
        end
        UI->>UI: Đóng Modal, refresh danh sách
        UI-->>Admin: Toast thành công
    end
```

---

## Module 5 — Xóa Thông Báo Chưa Gửi

```mermaid
sequenceDiagram
    participant Admin as 👤 Admin
    participant UI as NotificationsPage (CMS)
    participant API as Backend API
    participant DB as PostgreSQL

    Admin->>UI: Click icon 🗑️ trên thông báo ở tab "Hàng chờ"
    UI-->>Admin: Hiển thị Popconfirm "Bạn có chắc muốn xóa?"
    Admin->>UI: Xác nhận "OK"

    UI->>API: DELETE /api/v1/admin/notifications/{id}
    API->>DB: SELECT notification WHERE id={id}

    alt Notification đã gửi (isSent=true)
        API-->>UI: 400 Bad Request "Không thể xóa thông báo đã gửi"
        UI-->>Admin: Thông báo lỗi
    else Notification chưa gửi
        API->>DB: DELETE FROM notifications WHERE id={id}
        API-->>UI: { success: true, "Đã xóa thông báo chưa gửi" }
        UI->>UI: Refresh danh sách hàng chờ
        UI-->>Admin: Toast xóa thành công
    end
```

---

## Module 6 — Xem Chi Tiết & Thống Kê Đọc

```mermaid
sequenceDiagram
    participant Admin as 👤 Admin
    participant UI as NotificationsPage (CMS)
    participant Modal as NotificationDetailModal
    participant API as Backend API
    participant DB as PostgreSQL

    Admin->>UI: Click icon 👁️ xem chi tiết (cột "Chi tiết")
    UI->>API: GET /api/v1/admin/notifications/{id}
    API->>DB: SELECT notification WHERE id={id}

    alt Broadcast (userId = Guid.Empty)
        API->>DB: SELECT COUNT(*) FROM users → sentCount
        API->>DB: SELECT COUNT(*) FROM notification_read_statuses WHERE notification_id={id} → readCount
        API->>API: readRatio = readCount / sentCount * 100
    else Cá nhân (userId != Guid.Empty)
        Note over API: sentCount=1, readCount = isRead ? 1 : 0
    end

    API-->>UI: AdminNotificationDto { sentCount, readCount, readRatio, ... }
    UI->>Modal: Mở Modal với dữ liệu notification
    Modal-->>Admin: Hiển thị:\n- Tiêu đề, Nội dung, Loại\n- Đối tượng nhận (Broadcast / Cá nhân / Nhóm)\n- Thời gian hẹn gửi\n- Quy mô gửi (N người nhận)\n- Số lượt đọc (N lượt - X%)\n- Trạng thái đọc (nếu cá nhân)\n- Thời gian tạo
    Admin->>Modal: Click "Đóng"
    Modal-->>UI: Đóng Modal
```

---

## Module 7 — User Mobile Nhận & Đọc Thông Báo

```mermaid
sequenceDiagram
    participant User as 📱 Người dùng
    participant App as Mobile App (Expo)
    participant FCM as Firebase FCM
    participant API as Backend API
    participant DB as PostgreSQL

    FCM->>App: Push Notification (title, body, data payload)
    App->>User: Hiển thị notification trên thanh thông báo

    User->>App: Mở app → vào mục Thông báo
    App->>API: GET /api/v1/notifications?page=1&pageSize=20
    API->>DB: SELECT notifications WHERE (user_id=userId OR user_id=Guid.Empty)\n AND is_sent=true AND created_at >= user.created_at
    API->>DB: SELECT * FROM notification_read_statuses WHERE user_id=userId (Broadcast)
    Note over API: Ghép trạng thái isRead/readAt từ read_statuses vào Broadcast items
    API-->>App: PagedResult<NotificationDto> { isRead, readAt, ... }
    App-->>User: Hiển thị danh sách (icon 🔴 chưa đọc / ✅ đã đọc)

    User->>App: Tap vào thông báo → đọc
    App->>API: PUT /api/v1/notifications/{id}/read

    alt Thông báo Broadcast (userId = Guid.Empty)
        API->>DB: INSERT INTO notification_read_statuses (notification_id, user_id, read_at=NOW())
    else Thông báo cá nhân
        API->>DB: UPDATE notifications SET is_read=true, read_at=NOW() WHERE id={id}
    end

    API-->>App: { success: true }
    App-->>User: Cập nhật UI (badge đếm giảm, thông báo đổi sang đã đọc)

    App->>API: GET /api/v1/notifications/unread-count
    API->>DB: COUNT(cá nhân chưa đọc) + COUNT(Broadcast chưa có trong read_statuses)
    API-->>App: { unreadCount: N }
    App-->>User: Cập nhật badge số chưa đọc trên icon tab
```

---

## Sơ Đồ Dữ Liệu Tổng Hợp

```mermaid
erDiagram
    NOTIFICATIONS {
        uuid id PK
        uuid user_id "Guid.Empty = Broadcast"
        varchar title
        text body
        varchar type "SYSTEM/PAYMENT/BOOKING/USER/ALERT"
        jsonb data
        boolean is_sent
        timestamptz scheduled_at
        timestamptz sent_at
        boolean is_read "Chỉ dùng cho cá nhân"
        timestamptz read_at "Chỉ dùng cho cá nhân"
        timestamptz created_at
    }

    NOTIFICATION_READ_STATUSES {
        uuid id PK
        uuid notification_id FK
        uuid user_id FK
        timestamptz read_at
        timestamptz created_at
    }

    USERS {
        uuid id PK
        varchar full_name
        timestamptz created_at
    }

    USER_DEVICES {
        uuid id PK
        uuid user_id FK
        varchar fcm_token
        varchar device_name
        varchar device_os
        timestamptz last_used_at
    }

    NOTIFICATIONS ||--o{ NOTIFICATION_READ_STATUSES : "Broadcast read tracking"
    USERS ||--o{ NOTIFICATION_READ_STATUSES : "User đã đọc"
    USERS ||--o{ USER_DEVICES : "Thiết bị đã đăng ký"
    USERS ||--o{ NOTIFICATIONS : "Thông báo cá nhân"
```

---

## Quy Tắc Nghiệp Vụ Quan Trọng

| Tình huống | Hành vi hệ thống |
|---|---|
| Broadcast gửi ngay | 1 bản ghi `notifications` (user_id = Guid.Empty) + FCM đến tất cả thiết bị |
| Broadcast lên lịch | 1 bản ghi, Worker quét 30s, gửi FCM khi đến giờ |
| Nhóm gửi ngay | N bản ghi (mỗi user 1 bản ghi) + FCM đến từng token |
| Cá nhân gửi ngay | 1 bản ghi (user_id cụ thể) + FCM đến thiết bị của user đó |
| User đọc Broadcast | Chèn bản ghi vào `notification_read_statuses`, không sửa bảng `notifications` |
| User đọc cá nhân | Cập nhật `is_read=true` trực tiếp trên bảng `notifications` |
| Admin xem sentCount | Đếm tổng users trong hệ thống (Broadcast) hoặc = 1 (cá nhân) |
| Admin xem readRatio | `readCount / sentCount * 100`, làm tròn 2 chữ số thập phân |
| Xóa/Sửa đã gửi | Bị từ chối (400 Bad Request) — chỉ được phép với thông báo chưa gửi |
