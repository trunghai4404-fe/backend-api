# Loyalty, Voucher, Point, Redeem Voucher API Guide

Tai lieu nay tong hop cac endpoint vua them cho frontend tich hop module:

- Membership Tier
- Point System
- Voucher Template
- User Voucher
- Redeem Voucher
- Apply Voucher vao Invoice

Base URL mac dinh:

```text
http://localhost:5178
```

Tat ca endpoint ben duoi tra ve wrapper:

```json
{
  "success": true,
  "message": "optional message",
  "data": {}
}
```

Khi loi:

```json
{
  "success": false,
  "message": "Mo ta loi",
  "errorCode": "ERROR_CODE"
}
```

## Auth

User endpoints can JWT:

```http
Authorization: Bearer <access_token>
```

Admin endpoints can role:

```text
ADMIN hoac OPERATOR
```

## Enums

### PointTransactionType

```text
EARN
REDEEM
REFUND_DEDUCT
EXPIRE
ADJUST
```

### VoucherDiscountType

```text
FIXED_AMOUNT
PERCENTAGE
```

### VoucherApplicableType

```text
CHARGING_INVOICE
BOOKING
TOPUP
```

### UserVoucherStatus

```text
AVAILABLE
USED
EXPIRED
CANCELLED
```

### VoucherIssuedFrom

```text
ADMIN_CAMPAIGN
POINT_REDEEM
MEMBERSHIP_REWARD
SYSTEM_EVENT
```

### VoucherRedemptionStatus

```text
SUCCESS
FAILED
CANCELLED
```

### VoucherCampaignAudienceType

```text
ONE_USER
SELECTED_USERS
ALL_USERS
TIER_CODES
MIN_TIER_LEVEL
```

### VoucherCampaignStatus

```text
COMPLETED
CANCELLED
```

## User APIs

### 1. Lay membership cua user hien tai

Dung de hien thi hang thanh vien, diem hien co, tong diem tich luy.

```http
GET /api/v1/loyalty/membership
```

Response:

```json
{
  "success": true,
  "data": {
    "id": "uuid",
    "userId": "uuid",
    "tier": {
      "id": "uuid",
      "code": "BRONZE",
      "name": "Bronze",
      "level": 0,
      "minLifetimePoints": 0,
      "pointMultiplier": 1.0,
      "chargingDiscountPercent": 0,
      "bookingDiscountPercent": 0,
      "priorityBooking": false,
      "benefitDescription": "Hang mac dinh",
      "isActive": true,
      "createdAt": "2026-05-21T00:00:00Z",
      "updatedAt": null
    },
    "currentPoints": 1200,
    "lifetimePoints": 3500,
    "redeemedPoints": 500,
    "expiredPoints": 0,
    "lastEarnedPointsAt": "2026-05-21T10:00:00Z",
    "tierAchievedAt": "2026-05-21T10:00:00Z",
    "createdAt": "2026-05-21T10:00:00Z",
    "updatedAt": "2026-05-21T10:00:00Z"
  }
}
```

### 2. Lay lich su diem cua user hien tai

Dung cho man hinh lich su diem.

```http
GET /api/v1/loyalty/point-transactions?type=EARN&page=1&pageSize=20
```

Query params:

| Param | Type | Required | Mo ta |
| --- | --- | --- | --- |
| type | PointTransactionType | No | Loc theo loai giao dich diem |
| page | int | No | Mac dinh 1 |
| pageSize | int | No | Mac dinh 20, toi da 100 |

Response:

```json
{
  "success": true,
  "data": {
    "page": 1,
    "pageSize": 20,
    "total": 1,
    "items": [
      {
        "id": "uuid",
        "userId": "uuid",
        "membershipId": "uuid",
        "type": "EARN",
        "points": 1000,
        "balanceAfter": 2500,
        "sourceType": "INVOICE",
        "sourceId": "invoice-uuid",
        "description": "Tich diem tu hoa don ...",
        "expiredAt": "2027-05-21T10:00:00Z",
        "createdAt": "2026-05-21T10:00:00Z"
      }
    ]
  }
}
```

### 3. Lay voucher cua user hien tai

Dung cho vi voucher cua user.

```http
GET /api/v1/loyalty/vouchers?status=AVAILABLE&page=1&pageSize=20
```

Query params:

| Param | Type | Required | Mo ta |
| --- | --- | --- | --- |
| status | UserVoucherStatus | No | AVAILABLE, USED, EXPIRED, CANCELLED |
| page | int | No | Mac dinh 1 |
| pageSize | int | No | Mac dinh 20 |

Response item:

```json
{
  "id": "uuid",
  "userId": "uuid",
  "voucherTemplateId": "uuid",
  "campaignId": "campaign-uuid",
  "templateCode": "DISCOUNT_10K",
  "templateName": "Giam 10K",
  "voucherCode": "DISCOUNT_10K-ABC1234567",
  "status": "AVAILABLE",
  "issuedFrom": "POINT_REDEEM",
  "discountType": "FIXED_AMOUNT",
  "discountValue": 10000,
  "maxDiscountAmount": null,
  "minInvoiceAmount": 50000,
  "applicableType": "CHARGING_INVOICE",
  "expiredAt": "2026-06-20T10:00:00Z",
  "usedAt": null,
  "invoiceId": null,
  "createdAt": "2026-05-21T10:00:00Z"
}
```

### 4. Lay danh sach goi doi diem lay voucher

Dung cho man hinh redeem voucher. Endpoint nay chi tra cac goi active.

```http
GET /api/v1/loyalty/voucher-exchange-options?page=1&pageSize=20
```

Response item:

```json
{
  "id": "uuid",
  "voucherTemplateId": "uuid",
  "voucherTemplateCode": "DISCOUNT_10K",
  "voucherTemplateName": "Giam 10K",
  "name": "Doi 1000 diem lay voucher 10K",
  "pointsRequired": 1000,
  "quantityLimit": 500,
  "redeemedCount": 12,
  "requiredTierId": null,
  "requiredTierCode": null,
  "validDays": 30,
  "isActive": true,
  "startAt": null,
  "endAt": null,
  "createdAt": "2026-05-21T10:00:00Z"
}
```

### 5. Doi diem lay voucher

Dung khi user bam nut doi voucher. Backend se:

- Kiem tra goi con active.
- Kiem tra hang toi thieu neu co.
- Kiem tra user du diem.
- Tru diem.
- Tao user voucher.
- Ghi voucher redemption.
- Ghi point transaction type `REDEEM`.

```http
POST /api/v1/loyalty/redeem-voucher
```

Payload:

```json
{
  "exchangeOptionId": "uuid"
}
```

Response data la `UserVoucherDto`:

```json
{
  "success": true,
  "message": "Doi voucher thanh cong",
  "data": {
    "id": "user-voucher-uuid",
    "voucherCode": "DISCOUNT_10K-ABC1234567",
    "status": "AVAILABLE",
    "issuedFrom": "POINT_REDEEM",
    "expiredAt": "2026-06-20T10:00:00Z"
  }
}
```

Loi thuong gap:

```json
{
  "success": false,
  "message": "So diem hien co khong du de doi voucher.",
  "errorCode": "REDEEM_ERROR"
}
```

### 6. Lay lich su redeem cua user hien tai

```http
GET /api/v1/loyalty/voucher-redemptions?page=1&pageSize=20
```

Response item:

```json
{
  "id": "uuid",
  "userId": "uuid",
  "exchangeOptionId": "uuid",
  "userVoucherId": "uuid",
  "pointsUsed": 1000,
  "status": "SUCCESS",
  "redeemedAt": "2026-05-21T10:00:00Z"
}
```

## Invoice Voucher APIs

### 7. Preview apply voucher vao invoice

Dung khi user chon voucher truoc khi thanh toan. Endpoint nay chi tinh thu, chua mark voucher used.

```http
POST /api/v1/invoices/{invoiceId}/apply-voucher
```

Path params:

| Param | Type | Mo ta |
| --- | --- | --- |
| invoiceId | uuid | ID hoa don can apply voucher |

Payload co the gui `userVoucherId` hoac `voucherCode`:

```json
{
  "userVoucherId": "uuid",
  "voucherCode": null
}
```

Hoac:

```json
{
  "voucherCode": "DISCOUNT_10K-ABC1234567"
}
```

Response:

```json
{
  "success": true,
  "data": {
    "invoiceId": "uuid",
    "userVoucherId": "uuid",
    "voucherCode": "DISCOUNT_10K-ABC1234567",
    "originalAmount": 100000,
    "discountAmount": 10000,
    "finalAmount": 90000,
    "currency": "VND"
  }
}
```

Loi thuong gap:

```json
{
  "success": false,
  "message": "Voucher khong kha dung.",
  "errorCode": "VOUCHER_ERROR"
}
```

### 8. Thanh toan invoice bang vi, optional voucher

Neu gui voucher, backend se validate voucher, cap nhat amount can tra, tru vi theo final amount, mark voucher `USED`, cap diem theo so tien thuc tra.

```http
POST /api/v1/invoices/{invoiceId}/pay
```

Payload khong dung voucher:

```json
{}
```

Payload dung voucher:

```json
{
  "userVoucherId": "uuid",
  "voucherCode": null
}
```

Response:

```json
{
  "success": true,
  "message": "Thanh toan hoa don thanh cong",
  "data": {
    "id": "invoice-uuid",
    "sessionId": "session-uuid",
    "amount": 90000,
    "currency": "VND",
    "status": "PAID",
    "paidAt": "2026-05-21T10:00:00Z",
    "createdAt": "2026-05-21T09:50:00Z",
    "updatedAt": "2026-05-21T10:00:00Z"
  }
}
```

### 9. Thanh toan invoice bang VNPay, optional voucher

Neu voucher lam final amount = 0, backend se thanh toan invoice ngay va tra `paymentUrl` rong. Neu final amount > 0, backend tao payment URL VNPay theo final amount.

```http
POST /api/v1/invoices/{invoiceId}/pay-vnpay
```

Payload:

```json
{
  "voucherCode": "DISCOUNT_10K-ABC1234567"
}
```

Response khi can redirect VNPay:

```json
{
  "success": true,
  "data": {
    "success": true,
    "message": "Tao link thanh toan hoa don VNPay thanh cong",
    "paymentUrl": "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?...",
    "transactionId": "uuid"
  }
}
```

Response khi voucher giam het tien:

```json
{
  "success": true,
  "data": {
    "success": true,
    "message": "Hoa don da duoc thanh toan bang voucher.",
    "paymentUrl": "",
    "transactionId": "00000000-0000-0000-0000-000000000000"
  }
}
```

## Admin APIs

### 10. CRUD Membership Tier

Dung cho admin cau hinh hang thanh vien.

```http
GET    /api/v1/admin/membership-tiers?isActive=true
GET    /api/v1/admin/membership-tiers/{id}
POST   /api/v1/admin/membership-tiers
PUT    /api/v1/admin/membership-tiers/{id}
DELETE /api/v1/admin/membership-tiers/{id}
```

Create/Update payload:

```json
{
  "code": "SILVER",
  "name": "Silver",
  "level": 1,
  "minLifetimePoints": 50000,
  "pointMultiplier": 1.1,
  "chargingDiscountPercent": 2,
  "bookingDiscountPercent": 5,
  "priorityBooking": false,
  "benefitDescription": "Tich diem nhanh hon va giam phi booking",
  "isActive": true
}
```

### 11. CRUD User Membership

Dung cho admin xem/sua membership va diem cua user.

```http
GET    /api/v1/admin/user-memberships?userId={uuid}&page=1&pageSize=20
POST   /api/v1/admin/user-memberships
PUT    /api/v1/admin/user-memberships/{id}
DELETE /api/v1/admin/user-memberships/{id}
```

Create/Update payload:

```json
{
  "userId": "uuid",
  "tierId": "uuid",
  "currentPoints": 1000,
  "lifetimePoints": 1000,
  "redeemedPoints": 0,
  "expiredPoints": 0
}
```

### 12. Admin dieu chinh diem

Dung khi admin cong/tru diem thu cong. `points` duong la cong, am la tru.

```http
POST /api/v1/admin/points/adjust
```

Payload:

```json
{
  "userId": "uuid",
  "points": 500,
  "description": "Cong diem khuyen mai"
}
```

Response data la `PointTransactionDto`.

### 13. Admin xem lich su diem

```http
GET /api/v1/admin/point-transactions?userId={uuid}&type=EARN&page=1&pageSize=20
```

Query params:

| Param | Type | Required | Mo ta |
| --- | --- | --- | --- |
| userId | uuid | No | Loc theo user |
| type | PointTransactionType | No | Loc theo loai giao dich |
| page | int | No | Mac dinh 1 |
| pageSize | int | No | Mac dinh 20 |

### 14. CRUD Voucher Template

Dung cho admin tao template voucher goc.

```http
GET    /api/v1/admin/voucher-templates?isActive=true&page=1&pageSize=20
GET    /api/v1/admin/voucher-templates/{id}
POST   /api/v1/admin/voucher-templates
PUT    /api/v1/admin/voucher-templates/{id}
DELETE /api/v1/admin/voucher-templates/{id}
```

Payload FIXED_AMOUNT:

```json
{
  "code": "DISCOUNT_10K",
  "name": "Giam 10K",
  "description": "Giam 10.000 VND cho hoa don sac",
  "discountType": "FIXED_AMOUNT",
  "discountValue": 10000,
  "maxDiscountAmount": null,
  "minInvoiceAmount": 50000,
  "applicableType": "CHARGING_INVOICE",
  "usageLimit": 1000,
  "isActive": true
}
```

Payload PERCENTAGE:

```json
{
  "code": "DISCOUNT_10_PERCENT",
  "name": "Giam 10%",
  "description": "Giam 10% toi da 20000 VND",
  "discountType": "PERCENTAGE",
  "discountValue": 10,
  "maxDiscountAmount": 20000,
  "minInvoiceAmount": 100000,
  "applicableType": "CHARGING_INVOICE",
  "usageLimit": null,
  "isActive": true
}
```

### 15. Phat Voucher Cho User / Nhom User / Tat Ca User

Dung cho admin phat voucher theo chien dich. Endpoint nay se tao `voucher_campaigns` va sinh `user_vouchers` cho tung user nam trong tap nhan.

```http
GET    /api/v1/admin/user-vouchers?userId={uuid}&status=AVAILABLE&page=1&pageSize=20
GET    /api/v1/admin/user-vouchers/{id}
POST   /api/v1/admin/user-vouchers
PUT    /api/v1/admin/user-vouchers/{id}
DELETE /api/v1/admin/user-vouchers/{id}
```

#### Phat cho 1 user

Khi `audienceType = ONE_USER`, moi lan phat se sinh ma rieng cho user do. Neu gui `voucherCode`, code do chi duoc trung voi user khac, khong duoc trung trong cung user.

```json
{
  "voucherTemplateId": "uuid",
  "audienceType": "ONE_USER",
  "userId": "uuid",
  "voucherCode": null,
  "issuedFrom": "ADMIN_CAMPAIGN",
  "expiredAt": "2026-06-20T10:00:00Z",
  "validDays": null,
  "campaignName": "Tang voucher cho 1 user",
  "useSharedCode": false
}
```

#### Phat cho nhom user duoc chon

Khi `audienceType = SELECTED_USERS`, backend mac dinh dung chung 1 voucher code cho ca nhom neu `useSharedCode = true` hoac khong gui field nay.

```json
{
  "voucherTemplateId": "uuid",
  "audienceType": "SELECTED_USERS",
  "userIds": [
    "user-uuid-1",
    "user-uuid-2"
  ],
  "voucherCode": "SUMMER20",
  "issuedFrom": "ADMIN_CAMPAIGN",
  "validDays": 30,
  "campaignName": "Summer campaign cho nhom user",
  "useSharedCode": true
}
```

#### Phat cho tat ca user active

```json
{
  "voucherTemplateId": "uuid",
  "audienceType": "ALL_USERS",
  "voucherCode": "ALLUSER20K",
  "issuedFrom": "ADMIN_CAMPAIGN",
  "validDays": 30,
  "campaignName": "Tang voucher cho tat ca user",
  "useSharedCode": true
}
```

#### Phat theo rank cu the

```json
{
  "voucherTemplateId": "uuid",
  "audienceType": "TIER_CODES",
  "tierCodes": ["GOLD", "PLATINUM"],
  "voucherCode": "VIP20K",
  "issuedFrom": "MEMBERSHIP_REWARD",
  "validDays": 30,
  "campaignName": "Thuong voucher VIP",
  "useSharedCode": true
}
```

#### Phat tu rank tro len

```json
{
  "voucherTemplateId": "uuid",
  "audienceType": "MIN_TIER_LEVEL",
  "minTierLevel": 2,
  "voucherCode": "GOLDPLUS20K",
  "issuedFrom": "MEMBERSHIP_REWARD",
  "validDays": 30,
  "campaignName": "Thuong Gold tro len",
  "useSharedCode": true
}
```

Response:

```json
{
  "success": true,
  "message": "Phat voucher thanh cong",
  "data": {
    "campaign": {
      "id": "campaign-uuid",
      "voucherTemplateId": "template-uuid",
      "voucherTemplateCode": "DISCOUNT_20K",
      "voucherTemplateName": "Giam 20K",
      "name": "Tang voucher cho tat ca user",
      "audienceType": "ALL_USERS",
      "audienceConfigJson": "{\"validDays\":30}",
      "sharedVoucherCode": "ALLUSER20K",
      "useSharedCode": true,
      "issuedFrom": "ADMIN_CAMPAIGN",
      "expiredAt": "2026-06-21T00:00:00Z",
      "totalTargetUsers": 1200,
      "issuedCount": 1190,
      "skippedCount": 10,
      "status": "COMPLETED",
      "createdByUserId": "admin-uuid",
      "createdAt": "2026-05-22T10:00:00Z",
      "updatedAt": "2026-05-22T10:00:00Z"
    },
    "totalTargetUsers": 1200,
    "issuedCount": 1190,
    "skippedCount": 10,
    "sharedVoucherCode": "ALLUSER20K",
    "issuedVouchers": [
      {
        "id": "user-voucher-uuid",
        "userId": "user-uuid",
        "campaignId": "campaign-uuid",
        "voucherCode": "ALLUSER20K",
        "status": "AVAILABLE"
      }
    ]
  }
}
```

Ghi chu quan trong:

- `voucherCode = null`: backend tu sinh code.
- Phat cho 1 user: code rieng cho user.
- Phat cho nhom/tat ca/theo rank: co the dung chung code. Moi user van co 1 row `user_vouchers` rieng, nen user A dung voucher khong lam user B mat voucher.
- Backend khong cho trung `voucherCode` trong cung 1 user.
- `skippedCount`: so user bi bo qua, thuong do user da co voucher cung ma.
- `validDays`: neu gui field nay, backend tu tinh `expiredAt = now + validDays`.
- `expiredAt`: neu gui truc tiep thi uu tien hon `validDays`.

Update/Delete user voucher van dung payload cu:

```json
{
  "userId": "uuid",
  "voucherTemplateId": "uuid",
  "voucherCode": "CUSTOM20K",
  "status": "AVAILABLE",
  "issuedFrom": "ADMIN_CAMPAIGN",
  "expiredAt": "2026-06-20T10:00:00Z",
  "invoiceId": null
}
```

### 15.1. Quan ly chien dich voucher

Dung de admin xem lai cac lan phat voucher hang loat, so user target, so voucher da phat, so user bi skip.

```http
GET  /api/v1/admin/voucher-campaigns?status=COMPLETED&page=1&pageSize=20
GET  /api/v1/admin/voucher-campaigns/{id}
POST /api/v1/admin/voucher-campaigns/{id}/cancel
```

Cancel campaign se:

- Set campaign status = `CANCELLED`.
- Chuyen cac `user_vouchers` thuoc campaign do va con `AVAILABLE` sang `CANCELLED`.
- Voucher da `USED` khong bi doi trang thai.

Response item:

```json
{
  "id": "campaign-uuid",
  "voucherTemplateId": "template-uuid",
  "voucherTemplateCode": "DISCOUNT_20K",
  "voucherTemplateName": "Giam 20K",
  "name": "Tang voucher cho tat ca user",
  "audienceType": "ALL_USERS",
  "audienceConfigJson": "{\"validDays\":30}",
  "sharedVoucherCode": "ALLUSER20K",
  "useSharedCode": true,
  "issuedFrom": "ADMIN_CAMPAIGN",
  "expiredAt": "2026-06-21T00:00:00Z",
  "totalTargetUsers": 1200,
  "issuedCount": 1190,
  "skippedCount": 10,
  "status": "COMPLETED",
  "createdByUserId": "admin-uuid",
  "createdAt": "2026-05-22T10:00:00Z",
  "updatedAt": "2026-05-22T10:00:00Z"
}
```

### 16. CRUD Voucher Exchange Option

Dung cho admin tao goi doi diem lay voucher.

```http
GET    /api/v1/admin/voucher-exchange-options?isActive=true&page=1&pageSize=20
GET    /api/v1/admin/voucher-exchange-options/{id}
POST   /api/v1/admin/voucher-exchange-options
PUT    /api/v1/admin/voucher-exchange-options/{id}
DELETE /api/v1/admin/voucher-exchange-options/{id}
```

Payload:

```json
{
  "voucherTemplateId": "uuid",
  "name": "Doi 1000 diem lay voucher 10K",
  "pointsRequired": 1000,
  "quantityLimit": 500,
  "requiredTierId": null,
  "validDays": 30,
  "isActive": true,
  "startAt": "2026-05-21T00:00:00Z",
  "endAt": "2026-06-21T00:00:00Z"
}
```

Ghi chu:

- `requiredTierId = null`: moi hang deu doi duoc.
- `quantityLimit = null`: khong gioi han so luot doi.
- `validDays`: so ngay voucher user co hieu luc sau khi redeem.

### 17. Admin xem lich su redeem

```http
GET /api/v1/admin/voucher-redemptions?userId={uuid}&page=1&pageSize=20
```

Query params:

| Param | Type | Required | Mo ta |
| --- | --- | --- | --- |
| userId | uuid | No | Loc theo user |
| page | int | No | Mac dinh 1 |
| pageSize | int | No | Mac dinh 20 |

## Business Rules

### Cong diem sau thanh toan invoice

Chi cong diem khi invoice `PAID`.

```text
base_points = floor(final_amount / 1000) * 10
earned_points = floor(base_points * membership_tiers.point_multiplier)
```

`final_amount` la so tien thuc tra sau voucher va discount.

### Len hang

Xet hang theo `lifetimePoints`.

Seed mac dinh:

| Tier | Min Lifetime Points | Multiplier |
| --- | ---: | ---: |
| BRONZE | 0 | 1.00 |
| SILVER | 50000 | 1.10 |
| GOLD | 200000 | 1.25 |
| PLATINUM | 500000 | 1.50 |

### Redeem voucher

Khi redeem thanh cong:

- Tru `currentPoints`.
- Cong `redeemedPoints`.
- Tao `user_vouchers`.
- Tao `voucher_redemptions`.
- Tao `point_transactions` type `REDEEM`.

### Dung voucher

Voucher chi bi mark `USED` sau khi invoice thanh toan thanh cong.

Neu preview voucher xong nhung user chua thanh toan, voucher van `AVAILABLE`.

### VNPay callback

Voi VNPay, diem va voucher duoc xu ly khi IPN xac nhan payment success. Backend co check idempotent theo `invoiceId` de tranh cong diem nhieu lan.
