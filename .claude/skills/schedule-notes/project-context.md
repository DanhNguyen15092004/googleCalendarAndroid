# SKILL: Project Context - Schedule & Notes Management System

## 🎯 Project Overview
Ứng dụng quản lý thời khóa biểu và ghi chú học tập cho sinh viên với các tính năng:
- Quản lý lịch học thông minh
- Ghi chú nâng cao (rich text, hình ảnh, file đính kèm)
- Chia sẻ ghi chú nhóm real-time
- Đồng bộ Google Calendar
- AI suggestions (Google Gemini)
- Thông báo native Android

## 🛠️ Tech Stack

### Backend
- **Framework**: .NET 9 (ASP.NET Core Web API)
- **ORM**: Entity Framework Core (Code-First)
- **Database**: SQL Server (SSMS)
- **Real-time**: SignalR (chỉ cho chia sẻ ghi chú nhóm)
- **Authentication**: JWT (Access Token + Refresh Token)
- **AI**: Google Gemini API
- **File Storage**: [TBD - Local/Azure Blob/AWS S3]

### Mobile
- **Framework**: Flutter
- **Notification**: Native Android Notification (không dùng Firebase)

### External Integrations
- **Google Calendar API**: Đồng bộ một chiều (app → Google Calendar)
- **Google Gemini**: AI suggestions và phân tích lịch học
- **Export**: iCalendar format (.ics)

## 📊 Database Schema Overview

### Core Tables
```
Users & Auth:
- users (user_id, email, username, password_hash, full_name, timezone, avatar_url)
- user_preferences (notification settings, theme, language, calendar view)

Academic Structure:
- semesters (semester_name, start_date, end_date)
- subjects (subject_code, subject_name, credits, color)
- instructors (instructor_name, email, phone, office_location)
- subject_instructors (many-to-many relationship)

Schedule & Classes:
- schedules (schedule_type, title, location, day_of_week, start_time, end_time, recurrence_rule)
- schedule_exceptions (cancelled/rescheduled classes)

Notifications:
- notifications (notification_type, title, message, trigger_time, is_sent, is_read)

Notes System:
- note_categories (category_name, color, icon)
- notes (title, content, content_html, is_pinned, is_archived, is_public)
- note_tags (tag_name)
- note_tag_relations (many-to-many)
- attachments (file_name, file_type, file_size, file_url, thumbnail_url)

Group Collaboration:
- study_groups (group_name, group_code, max_members)
- group_members (role: admin/moderator/member)
- shared_notes (permission_level: view/comment/edit)
- note_collaborations (action tracking for real-time)

Calendar Integration:
- calendar_integrations (provider, access_token, refresh_token, sync_enabled)
- sync_logs (sync_status, items_synced, error_message)

AI & Analytics:
- ai_suggestions (suggestion_type, content JSONB, priority)
- user_study_patterns (total_study_hours, subjects_studied JSONB, productivity_score)
```

### Key Design Patterns
- UUID primary keys for all tables
- Soft delete pattern (is_active, is_archived flags)
- Timestamp tracking (created_at, updated_at with triggers)
- JSONB for flexible data (AI suggestions, study patterns)
- Full-text search index on notes (to_tsvector)
- Timezone support (default: Asia/Ho_Chi_Minh)

## 🔐 Authentication & Authorization

### JWT Strategy
- Access Token: Short-lived (15-30 minutes)
- Refresh Token: Long-lived (7-30 days)
- Token stored in mobile secure storage
- Endpoints: `/api/auth/login`, `/api/auth/register`, `/api/auth/refresh`, `/api/auth/logout`

### Authorization Levels
- User: Own data only
- Group Admin: Manage group, moderate shared notes
- Group Moderator: Moderate shared notes
- Group Member: View/comment based on permission_level

## 📡 API Design Guidelines

### API Structure
```
/api/auth/*           - Authentication & user management
/api/schedules/*      - CRUD schedules, get by date range
/api/subjects/*       - CRUD subjects, link with instructors
/api/semesters/*      - CRUD semesters, activate/deactivate
/api/notes/*          - CRUD notes, search, pin/archive
/api/categories/*     - CRUD note categories
/api/tags/*           - CRUD tags
/api/attachments/*    - Upload/download files
/api/groups/*         - CRUD groups, invite/join/leave
/api/shared-notes/*   - Share/unshare notes, permissions
/api/notifications/*  - Get notifications, mark as read
/api/calendar/*       - Google Calendar sync, export .ics
/api/ai/*             - Get suggestions, analyze patterns
```

### RESTful Conventions
- GET: Retrieve data (list or single)
- POST: Create new resource
- PUT: Full update
- PATCH: Partial update
- DELETE: Soft delete (set is_active=false)

### Response Format
```json
{
  "success": true,
  "data": {...},
  "message": "Success message",
  "errors": null
}
```

### Pagination
```
GET /api/notes?page=1&pageSize=20&sortBy=created_at&sortOrder=desc
```

## 🔄 SignalR Real-time (Chia sẻ ghi chú nhóm)

### Hubs
- **NotesHub**: Real-time collaboration cho shared notes

### Events
```csharp
// Client → Server
await connection.InvokeAsync("JoinNoteRoom", noteId);
await connection.InvokeAsync("LeaveNoteRoom", noteId);
await connection.InvokeAsync("UpdateNoteContent", noteId, content);
await connection.InvokeAsync("NotifyUserEditing", noteId, userId);

// Server → Client
connection.On<NoteUpdate>("ReceiveNoteUpdate", (update) => {...});
connection.On<UserInfo>("UserStartedEditing", (user) => {...});
connection.On<UserInfo>("UserStoppedEditing", (user) => {...});
```

### Room Strategy
- Mỗi shared note có 1 room: `note-{noteId}`
- Chỉ group members có quyền join
- Track active editors trong room
- Throttle updates (tối đa 1 update/second)
- Send incremental changes (Operational Transformation hoặc CRDT nếu cần)

## 🤖 AI Features (Google Gemini)

### Use Cases
1. **Schedule Optimization**: Gợi ý thời gian học tối ưu dựa trên patterns
2. **Study Time Analysis**: Phân tích giờ học hiệu quả nhất
3. **Break Recommendations**: Gợi ý thời gian nghỉ dựa trên lịch
4. **Conflict Detection**: Phát hiện lịch trùng hoặc quá tải
5. **Note Summarization**: Tóm tắt ghi chú dài
6. **Smart Tagging**: Tự động gợi ý tags cho notes

### Implementation
- Call Gemini API qua service layer
- Cache suggestions trong `ai_suggestions` table
- Priority scoring để hiển thị suggestions quan trọng nhất
- User có thể apply/dismiss suggestions

## 📅 Google Calendar Integration

### Sync Strategy (One-way: App → Google Calendar)
1. User connect Google account (OAuth2)
2. Store access_token và refresh_token
3. Scheduled job: Sync schedules mỗi X phút
4. Map schedules → Google Calendar events
5. Handle conflicts (Google event wins)
6. Log sync status trong `sync_logs`

### Export .ics
- Generate iCalendar format file
- Include all schedules for selected semester
- Support RRULE for recurring events
- Handle exceptions (cancelled/rescheduled)
- Download via `/api/calendar/export?semesterId=xxx`

## 📱 Notification Strategy

### Trigger Types
1. **Schedule Reminder**: X phút trước lịch học (từ user_preferences)
2. **Deadline Alert**: Deadline của assignments/exams
3. **Group Activity**: Khi có người share/comment note trong group
4. **Custom Reminder**: User tự tạo

### Implementation
- Background job check `notifications` table every minute
- Filter: `trigger_time <= NOW() AND is_sent = false`
- Send via Android Native Notification API
- Update `is_sent = true`, `sent_at = NOW()`
- Mobile app handle notification click → navigate to relevant screen

## ⚠️ Critical Rules

### 1. Time & Timezone
- **ALWAYS** store timestamps in UTC
- Convert to user timezone khi display (từ `users.timezone`)
- Schedule queries: always filter by date range
```csharp
// ✅ GOOD
var schedules = await _context.Schedules
    .Where(s => s.UserId == userId && s.StartDate >= startDate && s.EndDate <= endDate)
    .ToListAsync();

// ❌ BAD
var schedules = await _context.Schedules
    .Where(s => s.UserId == userId)
    .ToListAsync(); // Lấy tất cả lịch = chậm!
```

### 2. File Upload
- Validate file type (whitelist: jpg, png, pdf, docx, xlsx)
- Max file size: 10MB per file
- Scan for malware (nếu production)
- Generate thumbnail cho images
- Store path in `attachments` table

### 3. Real-time Collaboration
- Throttle SignalR updates: Max 1 update/second
- Send only delta (changed content), not full document
- Handle concurrent edits (last-write-wins hoặc OT)
- Auto-save every 5 seconds
- Show "User X is editing..." indicator

### 4. Search & Performance
- Use full-text search index cho notes
```csharp
// ✅ GOOD: Use FTS index
var notes = await _context.Notes
    .FromSqlRaw("SELECT * FROM notes WHERE to_tsvector('english', title || ' ' || content) @@ plainto_tsquery('english', {0})", keyword)
    .ToListAsync();

// ❌ BAD: LIKE query
var notes = await _context.Notes
    .Where(n => n.Title.Contains(keyword) || n.Content.Contains(keyword))
    .ToListAsync();
```

### 5. N+1 Query Prevention
- Always use `.Include()` or `.ThenInclude()` for related data
```csharp
// ✅ GOOD
var schedules = await _context.Schedules
    .Include(s => s.Subject)
        .ThenInclude(sub => sub.SubjectInstructors)
            .ThenInclude(si => si.Instructor)
    .Where(s => s.UserId == userId)
    .ToListAsync();

// ❌ BAD: N+1 queries
var schedules = await _context.Schedules.Where(s => s.UserId == userId).ToListAsync();
foreach (var schedule in schedules) {
    var subject = await _context.Subjects.FindAsync(schedule.SubjectId); // N queries!
}
```

### 6. Security
- Validate user ownership: `WHERE user_id = @currentUserId`
- Validate group membership before accessing shared notes
- Sanitize HTML content (XSS prevention)
- Rate limiting on AI endpoints (expensive!)
- Expire old refresh tokens

### 7. Testing Requirements
- Unit tests: Services, Validators
- Integration tests: API endpoints với in-memory DB
- E2E tests: Critical flows (auth, create schedule, share note)
- Load test: SignalR với 100+ concurrent users
- Test timezone conversions thoroughly

## 📁 Code Structure

```
Backend/
├── Program.cs
├── appsettings.json
├── Controllers/
│   ├── AuthController.cs
│   ├── SchedulesController.cs
│   ├── NotesController.cs
│   ├── GroupsController.cs
│   └── ...
├── Services/
│   ├── IAuthService.cs / AuthService.cs
│   ├── IScheduleService.cs / ScheduleService.cs
│   ├── INoteService.cs / NoteService.cs
│   ├── IGoogleCalendarService.cs / GoogleCalendarService.cs
│   ├── IGeminiService.cs / GeminiService.cs
│   └── ...
├── Data/
│   ├── ApplicationDbContext.cs
│   ├── Entities/
│   │   ├── User.cs
│   │   ├── Schedule.cs
│   │   ├── Note.cs
│   │   └── ...
│   └── Configurations/
│       ├── UserConfiguration.cs
│       └── ...
├── DTOs/
│   ├── Auth/
│   ├── Schedule/
│   ├── Note/
│   └── ...
├── Hubs/
│   └── NotesHub.cs
├── Middleware/
│   ├── JwtMiddleware.cs
│   └── ExceptionHandlingMiddleware.cs
├── Validators/
│   ├── ScheduleValidator.cs
│   └── ...
├── Helpers/
│   ├── JwtHelper.cs
│   ├── FileHelper.cs
│   └── ...
└── BackgroundJobs/
    ├── NotificationJob.cs
    └── GoogleCalendarSyncJob.cs

Mobile/
├── lib/
│   ├── main.dart
│   ├── models/
│   ├── services/
│   ├── providers/
│   ├── screens/
│   ├── widgets/
│   └── utils/
```

## 🔧 Development Workflow

### Before Starting ANY Task
1. Read this project-context.md
2. Check if feature-specific skill exists
3. Search existing code: `grep -r "keyword" .`
4. Check tests: `dotnet test --filter "TestName"`

### TDD Approach (RED-GREEN-REFACTOR)
1. **RED**: Write failing test first
2. **GREEN**: Implement minimum code to pass
3. **REFACTOR**: Clean up code
4. **COMMIT**: Commit with clear message

### Git Commit Message Style
```
feat(schedules): add recurring schedule support
fix(notes): resolve concurrent edit conflict
test(auth): add JWT refresh token tests
docs(api): update schedules endpoint documentation
```

## 📖 Reference Documentation
- [EF Core Docs](https://learn.microsoft.com/en-us/ef/core/)
- [SignalR Docs](https://learn.microsoft.com/en-us/aspnet/core/signalr/)
- [Google Calendar API](https://developers.google.com/calendar/api/guides/overview)
- [Google Gemini API](https://ai.google.dev/docs)
- [iCalendar RFC](https://datatracker.ietf.org/doc/html/rfc5545)

## ❓ Common Questions

**Q: Làm sao để query schedules cho 1 tuần?**
A: Filter by date range + day_of_week, include exceptions

**Q: Real-time sync notes hoạt động như thế nào?**
A: SignalR NotesHub, join room theo noteId, broadcast changes

**Q: AI suggestions được generate khi nào?**
A: Background job chạy daily, analyze user_study_patterns → insert vào ai_suggestions

**Q: Google Calendar sync có xóa lịch không?**
A: Không, chỉ sync một chiều (app → Google), không xóa

**Q: File attachments lưu ở đâu?**
A: [TBD] Local storage hoặc cloud (Azure/AWS), path trong DB

---

**Last Updated**: 2025-10-13
**Version**: 1.0
