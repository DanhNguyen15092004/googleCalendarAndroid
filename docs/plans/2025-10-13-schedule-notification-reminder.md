# Feature Design: Schedule Notification Reminder

**Created**: 2025-10-13
**Author**: Claude
**Status**: Draft

---

## 1. Overview

### Feature Name
**Schedule Notification Reminder** - Nhắc nhở lịch học tự động

### Problem Statement
Sinh viên và giáo viên phải thường xuyên mở app để kiểm tra lịch học sắp tới. Điều này gây phiền toái và dễ bị quên giờ học, đặc biệt khi có nhiều lịch trong ngày.

### User Story
**As a** student/teacher
**I want to** receive automatic push notifications before my classes start
**So that** I don't have to manually check the app and won't miss any classes

### Success Criteria
- [ ] User nhận được notification trước lịch học xx phút (tùy user config sẽ có 1 combobox cho user chọn time) (configurable qua user_preferences)
- [ ] Notification hiển thị đầy đủ: Subject name, Location, Start time
- [ ] Notification gửi cho TẤT CẢ lịch học (không phân biệt loại)
- [ ] Lịch lặp lại (recurring) → Notification gửi mỗi tuần(tùy config xem user có muốn 1 tuần hay chỉ 1 ngày), không trùng lặp
- [ ] Background job chạy ổn định với Hangfire
- [ ] FCM push notification hoạt động trên Android
- [ ] Retry mechanism khi gửi thất bại (3 lần)
- [ ] User có thể bật/tắt notification trong settings
- [ ] Track notification history trong database

### Out of Scope (Không làm trong phase này)
- Snooze notification (nhắc lại sau X phút)
- Notification chỉ Android
- Notification cho deadline/assignments (chỉ lịch học)
- Notification cho group activities
- Custom notification content per schedule
- In-app notification center UI (chỉ push notification)

---

## 2. API Design

### Endpoints

#### 1. POST /api/device-tokens
**Description**: Register/Update FCM device token cho user hiện tại

**Request**:
```json
{
  "deviceToken": "fcm_token_string_here",
  "platform": "android",
  "deviceName": "Samsung Galaxy S23" // optional
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "id": "uuid",
    "userId": "user-uuid",
    "deviceToken": "fcm_token_string_here",
    "platform": "android",
    "isActive": true,
    "createdAt": "2025-10-13T10:00:00Z"
  },
  "message": "Device token registered successfully"
}
```

**Response** (400 Bad Request):
```json
{
  "success": false,
  "errors": ["Device token is required", "Invalid platform"]
}
```

**Response** (401 Unauthorized):
```json
{
  "success": false,
  "errors": ["Unauthorized"]
}
```

---

#### 2. DELETE /api/device-tokens/{id}
**Description**: Deactivate device token (khi user logout hoặc uninstall app)

**Response** (204 No Content)

**Response** (404 Not Found):
```json
{
  "success": false,
  "errors": ["Device token not found"]
}
```

---

#### 3. GET /api/notifications
**Description**: Lấy danh sách notification history của user (phân trang)

**Query Parameters**:
- `page` (int, default: 1)
- `pageSize` (int, default: 20, max: 100)
- `status` (string, optional: "sent", "failed", "pending")

**Request**:
```
GET /api/notifications?page=1&pageSize=20&status=sent
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "notificationId": "uuid",
        "scheduleId": "schedule-uuid",
        "notificationType": "schedule",
        "title": "Lịch học sắp bắt đầu",
        "message": "Toán - Phòng A101 - 08:00 AM",
        "triggerTime": "2025-10-13T07:59:00Z",
        "isSent": true,
        "sentAt": "2025-10-13T07:59:05Z",
        "isRead": false,
        "createdAt": "2025-10-13T07:58:00Z"
      }
    ],
    "totalCount": 45,
    "page": 1,
    "pageSize": 20,
    "totalPages": 3
  }
}
```

---

#### 4. PATCH /api/notifications/{id}/read
**Description**: Đánh dấu notification đã đọc

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "notificationId": "uuid",
    "isRead": true,
    "readAt": "2025-10-13T08:00:00Z"
  }
}
```

---

#### 5. PATCH /api/user-preferences/notification
**Description**: Update notification preferences (bật/tắt, thời gian nhắc trước)

**Request**:
```json
{
  "notificationEnabled": true,
  "notificationTimeBefore": 15 // phút
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "preferenceId": "uuid",
    "userId": "user-uuid",
    "notificationEnabled": true,
    "notificationTimeBefore": 15,
    "updatedAt": "2025-10-13T10:00:00Z"
  }
}
```

**Response** (400 Bad Request):
```json
{
  "success": false,
  "errors": ["notificationTimeBefore must be between 1 and 120 minutes"]
}
```

---

### DTOs

#### DeviceTokenDto
```csharp
public class RegisterDeviceTokenDto
{
    [Required]
    [StringLength(500)]
    public string DeviceToken { get; set; }

    [Required]
    [RegularExpression("^(android|ios)$")]
    public string Platform { get; set; }

    [StringLength(100)]
    public string DeviceName { get; set; }
}

public class DeviceTokenResponseDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string DeviceToken { get; set; }
    public string Platform { get; set; }
    public string DeviceName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

#### NotificationDto
```csharp
public class NotificationResponseDto
{
    public Guid NotificationId { get; set; }
    public Guid? ScheduleId { get; set; }
    public string NotificationType { get; set; }
    public string Title { get; set; }
    public string Message { get; set; }
    public DateTime TriggerTime { get; set; }
    public bool IsSent { get; set; }
    public DateTime? SentAt { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class NotificationListResponseDto
{
    public List<NotificationResponseDto> Items { get; set; }
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}
```

#### UserPreferencesDto
```csharp
public class UpdateNotificationPreferencesDto
{
    [Required]
    public bool NotificationEnabled { get; set; }

    [Range(1, 120, ErrorMessage = "Notification time before must be between 1 and 120 minutes")]
    public int NotificationTimeBefore { get; set; } = 15;
}

public class UserPreferencesResponseDto
{
    public Guid PreferenceId { get; set; }
    public Guid UserId { get; set; }
    public bool NotificationEnabled { get; set; }
    public int NotificationTimeBefore { get; set; }
    public string Theme { get; set; }
    public string Language { get; set; }
    public string CalendarView { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

---

### Background Job (Không phải HTTP API)

#### Hangfire Recurring Job: `CheckAndSendScheduleNotifications`
**Frequency**: Chạy mỗi **30 giây**

**Logic**:
1. Get current time (UTC)
2. Calculate time window: `now + 1 minute` đến `now + 120 minutes` (cover max notification_time_before)
3. Query schedules trong time window
4. Foreach schedule:
   - Get user preferences (notification_enabled, notification_time_before)
   - If notification disabled → skip
   - Calculate exact trigger time: `schedule.start_time - notification_time_before`
   - Check if trigger time in range `[now, now + 30s]`
   - Check if notification already sent for this schedule occurrence (date + time)
   - If not sent → Send FCM + Insert notification record
5. Handle retry for failed sends (max 3 times with exponential backoff)

**No HTTP endpoint** - Internal background job only

---

## 3. Database Changes

### New Table: device_tokens

```sql
CREATE TABLE device_tokens (
    device_token_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
    device_token VARCHAR(500) NOT NULL,
    platform VARCHAR(20) NOT NULL CHECK (platform IN ('android', 'ios')),
    device_name VARCHAR(100),
    is_active BOOLEAN DEFAULT true,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    last_used_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT unique_device_token UNIQUE(device_token)
);

CREATE INDEX idx_device_tokens_user ON device_tokens(user_id, is_active);
CREATE INDEX idx_device_tokens_active ON device_tokens(is_active);
```

**Reasoning**:
- Lưu FCM tokens cho từng device của user
- Một user có thể có nhiều devices (phone, tablet)
- `is_active` để soft delete khi user logout
- `last_used_at` để cleanup old tokens
- Unique constraint trên `device_token` để tránh duplicate

---

### Extend Existing Table: notifications

**Current schema** (from project context):
```sql
CREATE TABLE notifications (
    notification_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
    schedule_id UUID REFERENCES schedules(schedule_id) ON DELETE CASCADE,
    notification_type VARCHAR(30) NOT NULL,
    title VARCHAR(255) NOT NULL,
    message TEXT,
    trigger_time TIMESTAMP NOT NULL,
    is_sent BOOLEAN DEFAULT false,
    sent_at TIMESTAMP,
    is_read BOOLEAN DEFAULT false,
    read_at TIMESTAMP,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);
```

**Add new columns**:
```sql
ALTER TABLE notifications
ADD COLUMN retry_count INTEGER DEFAULT 0,
ADD COLUMN error_message TEXT,
ADD COLUMN fcm_message_id VARCHAR(255);

CREATE INDEX idx_notifications_pending ON notifications(is_sent, trigger_time) WHERE is_sent = false;
CREATE INDEX idx_notifications_user_read ON notifications(user_id, is_read, created_at DESC);
```

**Reasoning**:
- `retry_count`: Track số lần retry (max 3)
- `error_message`: Lưu lỗi nếu FCM fail
- `fcm_message_id`: FCM response message ID (để tracking/debugging)
- Index `idx_notifications_pending`: Optimize query cho background job tìm notifications chưa gửi
- Index `idx_notifications_user_read`: Optimize query GET /api/notifications

---

### No Changes to Existing Tables

**user_preferences** - Already has required columns:
- `notification_enabled` (BOOLEAN)
- `notification_time_before` (INTEGER) - phút

**schedules** - No changes needed:
- Already has `start_time`, `end_time`, `is_recurring`, `recurrence_rule`

---

### Migration Plan

#### Migration 1: Create device_tokens table
**File**: `Migrations/YYYYMMDDHHMMSS_CreateDeviceTokensTable.cs`

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.CreateTable(
        name: "device_tokens",
        columns: table => new
        {
            device_token_id = table.Column<Guid>(nullable: false),
            user_id = table.Column<Guid>(nullable: false),
            device_token = table.Column<string>(maxLength: 500, nullable: false),
            platform = table.Column<string>(maxLength: 20, nullable: false),
            device_name = table.Column<string>(maxLength: 100, nullable: true),
            is_active = table.Column<bool>(nullable: false, defaultValue: true),
            created_at = table.Column<DateTime>(nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
            updated_at = table.Column<DateTime>(nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
            last_used_at = table.Column<DateTime>(nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
        },
        constraints: table =>
        {
            table.PrimaryKey("PK_device_tokens", x => x.device_token_id);
            table.ForeignKey(
                name: "FK_device_tokens_users_user_id",
                column: x => x.user_id,
                principalTable: "users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Cascade);
            table.CheckConstraint("CK_device_tokens_platform", "platform IN ('android', 'ios')");
        });

    migrationBuilder.CreateIndex(
        name: "idx_device_tokens_user",
        table: "device_tokens",
        columns: new[] { "user_id", "is_active" });

    migrationBuilder.CreateIndex(
        name: "idx_device_tokens_active",
        table: "device_tokens",
        column: "is_active");

    migrationBuilder.CreateIndex(
        name: "unique_device_token",
        table: "device_tokens",
        column: "device_token",
        unique: true);
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropTable(name: "device_tokens");
}
```

**Steps**:
1. Create migration: `dotnet ef migrations add CreateDeviceTokensTable`
2. Review generated migration
3. Test on local DB: `dotnet ef database update`
4. Verify table created: Check in SSMS

---

#### Migration 2: Extend notifications table
**File**: `Migrations/YYYYMMDDHHMMSS_ExtendNotificationsTable.cs`

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.AddColumn<int>(
        name: "retry_count",
        table: "notifications",
        nullable: false,
        defaultValue: 0);

    migrationBuilder.AddColumn<string>(
        name: "error_message",
        table: "notifications",
        nullable: true);

    migrationBuilder.AddColumn<string>(
        name: "fcm_message_id",
        table: "notifications",
        maxLength: 255,
        nullable: true);

    migrationBuilder.CreateIndex(
        name: "idx_notifications_pending",
        table: "notifications",
        columns: new[] { "is_sent", "trigger_time" },
        filter: "is_sent = 0");

    migrationBuilder.CreateIndex(
        name: "idx_notifications_user_read",
        table: "notifications",
        columns: new[] { "user_id", "is_read", "created_at" });
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropIndex(name: "idx_notifications_pending", table: "notifications");
    migrationBuilder.DropIndex(name: "idx_notifications_user_read", table: "notifications");

    migrationBuilder.DropColumn(name: "retry_count", table: "notifications");
    migrationBuilder.DropColumn(name: "error_message", table: "notifications");
    migrationBuilder.DropColumn(name: "fcm_message_id", table: "notifications");
}
```

**Steps**:
1. Create migration: `dotnet ef migrations add ExtendNotificationsTable`
2. Review generated migration
3. Test on local DB: `dotnet ef database update`
4. Verify columns added: Check in SSMS

---

### Rollback Plan

**If migration 1 fails**:
```bash
dotnet ef database update [PreviousMigrationName]
dotnet ef migrations remove
```

**If migration 2 fails**:
```bash
dotnet ef database update CreateDeviceTokensTable
dotnet ef migrations remove
```

**If data corruption occurs**:
- device_tokens: Safe to truncate (will regenerate on next mobile login)
- notifications: Do NOT truncate (history data)
  - Only rollback schema changes, keep existing data

---

### Data Cleanup Strategy

**Old device tokens** (optional, for production):
```sql
-- Deactivate tokens not used in 90 days
UPDATE device_tokens
SET is_active = false
WHERE last_used_at < NOW() - INTERVAL '90 days'
AND is_active = true;

-- Delete inactive tokens after 180 days
DELETE FROM device_tokens
WHERE is_active = false
AND updated_at < NOW() - INTERVAL '180 days';
```

**Old notifications** (optional, for production):
```sql
-- Archive notifications older than 6 months
DELETE FROM notifications
WHERE created_at < NOW() - INTERVAL '6 months'
AND is_sent = true;
```

---
