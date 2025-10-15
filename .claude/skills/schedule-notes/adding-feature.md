# SKILL: Adding Feature

## ⚠️ CRITICAL: MUST NOT code until completing Phase 1 & 2

This skill ensures we build features correctly with proper understanding and planning.

---

## 📋 PHASE 1: Understand (10-15 minutes)

### Step 1.1: Read Project Context
```
✅ Read: .claude/skills/schedule-notes/project-context.md
✅ Announce: "Reading project-context skill..."
```

### Step 1.2: Search Existing Code
Search for related functionality:
```bash
# Backend
grep -r "keyword" Controllers/
grep -r "keyword" Services/
grep -r "keyword" Data/Entities/

# Check existing tests
dotnet test --filter "keyword"
```

### Step 1.3: Check Database Schema
- Does this feature need new tables?
- Can we reuse existing tables?
- Do we need migrations?

### Step 1.4: Announce Findings
Tell user:
- "Found X related files..."
- "Database already has Y table..."
- "Similar feature Z exists in..."

---

## 🤔 PHASE 2: Brainstorm (ASK ONE QUESTION AT A TIME)

### Question 1: Purpose
"What problem does this feature solve?"
- Wait for answer
- Understand the "why" before the "how"

### Question 2: Users
"Who will use this feature? (Student/Admin/Both)"
- Understand target users
- Determine authorization requirements

### Question 3: Data Flow
"What data needs to be stored/retrieved/updated?"
- Understand entities involved
- Plan database changes

### Question 4: Real-time?
"Does this need real-time updates (SignalR)?"
- Only for shared notes collaboration
- Or is REST API sufficient?

### Question 5: External Services?
"Does this need external API? (Google Calendar/Gemini AI/File Storage)"
- Plan integration complexity
- Consider rate limits, costs

### Question 6: Notifications?
"Does this trigger notifications?"
- Plan notification creation
- Android native notification

### Question 7: Mobile Impact
"What screens/flows in Flutter app need changes?"
- Understand mobile side complexity
- Plan API contract

---

## 📐 PHASE 3: Design (200-300 words per section)

### Create Design Document
File: `docs/plans/YYYY-MM-DD-feature-name.md`

### Section 1: Overview
```markdown
## 1. Overview

**Feature Name**: [Name]

**Problem Statement**: [What problem this solves]

**User Story**:
As a [user type], I want to [action], so that [benefit].

**Success Criteria**:
- [ ] Criterion 1
- [ ] Criterion 2
- [ ] Criterion 3

**Out of Scope** (what we're NOT doing):
- Item 1
- Item 2
```

**👉 STOP: Ask user "Correct? Continue?"**

---

### Section 2: API Design
```markdown
## 2. API Design

### Endpoints

#### POST /api/[resource]
**Request**:
```json
{
  "field1": "value",
  "field2": 123
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "id": "uuid",
    "field1": "value"
  }
}
```

**Response** (400 Bad Request):
```json
{
  "success": false,
  "errors": ["Error message"]
}
```

#### GET /api/[resource]/{id}
[Similar structure...]

#### PUT /api/[resource]/{id}
[Similar structure...]

#### DELETE /api/[resource]/{id}
[Similar structure...]

### DTOs
```csharp
public class CreateXxxDto
{
    [Required]
    public string Field1 { get; set; }

    [Range(1, 100)]
    public int Field2 { get; set; }
}

public class XxxResponseDto
{
    public Guid Id { get; set; }
    public string Field1 { get; set; }
    public DateTime CreatedAt { get; set; }
}
```
```

**👉 STOP: Ask user "Acceptable? Continue?"**

---

### Section 3: Database Changes
```markdown
## 3. Database Changes

### Option A: Add New Table
```sql
CREATE TABLE table_name (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
    field1 VARCHAR(255) NOT NULL,
    field2 INTEGER,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_table_user ON table_name(user_id);
```

**Reasoning**: [Why we need this new table]

### Option B: Extend Existing Table
```sql
ALTER TABLE existing_table
ADD COLUMN new_field VARCHAR(255);

CREATE INDEX idx_existing_new_field ON existing_table(new_field);
```

**Reasoning**: [Why extending is better than new table]

### Migration Plan
1. Create migration: `dotnet ef migrations add AddXxxTable`
2. Review generated migration
3. Test on local DB
4. Apply to dev/staging/prod

### Rollback Plan
[How to rollback if migration fails]
```

**👉 STOP: Ask user "Correct? Continue?"**

---

### Section 4: Real-time Strategy (if applicable)
```markdown
## 4. Real-time Strategy

### SignalR Hub
```csharp
public class XxxHub : Hub
{
    public async Task JoinRoom(string roomId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"room-{roomId}");
    }

    public async Task BroadcastUpdate(string roomId, XxxUpdate update)
    {
        await Clients.Group($"room-{roomId}").SendAsync("ReceiveUpdate", update);
    }
}
```

### Events
- Client → Server: JoinRoom, LeaveRoom, SendUpdate
- Server → Client: ReceiveUpdate, UserJoined, UserLeft

### Room Strategy
- Room naming: `xxx-{resourceId}`
- Authorization: Check user membership before join
- Throttling: Max 1 update/second

### Handling Conflicts
[How to handle concurrent updates]
```

**👉 STOP: Ask user "Good? Continue?"**

---

### Section 5: External Integration (if applicable)
```markdown
## 5. External Integration

### Service: [Google Calendar / Gemini AI / File Storage]

### API Calls
```csharp
public async Task<XxxResult> CallExternalApiAsync(XxxRequest request)
{
    // Implementation details
}
```

### Error Handling
- Rate limit exceeded → Retry with exponential backoff
- Auth expired → Refresh token and retry
- Service down → Return cached data or friendly error

### Testing Strategy
- Mock external API in tests
- Use test credentials for integration tests
- Monitor API quota usage
```

**👉 STOP: Ask user "Looks good? Continue?"**

---

## 🛠️ PHASE 4: Implementation Plan

Break feature into small tasks (15-30 min each) following TDD:

```markdown
## Implementation Tasks

### Task 1: Database Migration - RED (15min)
**Files**:
- Migrations/YYYYMMDDHHMMSS_AddXxxTable.cs
- Tests/Integration/MigrationTests.cs

**Test**:
```csharp
[Fact]
public async Task XxxTable_ShouldExist()
{
    // Arrange & Act
    var tableExists = await _context.Database.ExecuteSqlRawAsync(
        "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'xxx'"
    );

    // Assert
    Assert.True(tableExists); // FAILS - table doesn't exist yet
}
```

**Commit**: `test(db): add xxx table existence test (RED)`

---

### Task 2: Database Migration - GREEN (10min)
**Files**:
- Migrations/YYYYMMDDHHMMSS_AddXxxTable.cs

**Implementation**:
```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.CreateTable(
        name: "xxx",
        columns: table => new
        {
            Id = table.Column<Guid>(nullable: false),
            // ...
        }
    );
}
```

**Test**: Run test from Task 1 → PASSES

**Commit**: `feat(db): create xxx table (GREEN)`

---

### Task 3: Entity Model - RED (20min)
**Files**:
- Data/Entities/Xxx.cs
- Tests/Unit/Entities/XxxTests.cs

**Test**:
```csharp
[Fact]
public void Xxx_ShouldValidate_RequiredFields()
{
    // Arrange
    var xxx = new Xxx { /* missing required fields */ };

    // Act
    var validationResults = ValidateModel(xxx);

    // Assert
    Assert.NotEmpty(validationResults); // FAILS - no validation yet
}
```

**Commit**: `test(xxx): add entity validation tests (RED)`

---

### Task 4: Entity Model - GREEN (15min)
**Files**:
- Data/Entities/Xxx.cs
- Data/Configurations/XxxConfiguration.cs

**Implementation**:
```csharp
public class Xxx
{
    public Guid Id { get; set; }

    [Required]
    public string Field1 { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; }
}
```

**Test**: Run test from Task 3 → PASSES

**Commit**: `feat(xxx): implement entity model with validation (GREEN)`

---

### Task 5: Repository/DbContext - RED (15min)
**Files**:
- Data/ApplicationDbContext.cs
- Tests/Unit/Data/XxxRepositoryTests.cs

**Test**:
```csharp
[Fact]
public async Task GetByUserIdAsync_ShouldReturnXxxList()
{
    // Arrange
    var userId = Guid.NewGuid();

    // Act
    var results = await _context.Xxxs
        .Where(x => x.UserId == userId)
        .ToListAsync();

    // Assert
    Assert.NotNull(results); // FAILS - DbSet not added
}
```

**Commit**: `test(data): add xxx dbset test (RED)`

---

### Task 6: Repository/DbContext - GREEN (10min)
**Files**:
- Data/ApplicationDbContext.cs

**Implementation**:
```csharp
public DbSet<Xxx> Xxxs { get; set; }

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.ApplyConfiguration(new XxxConfiguration());
}
```

**Test**: Run test from Task 5 → PASSES

**Commit**: `feat(data): add xxx dbset to context (GREEN)`

---

### Task 7: Service Interface & DTOs - RED (20min)
**Files**:
- Services/IXxxService.cs
- DTOs/Xxx/CreateXxxDto.cs, XxxResponseDto.cs
- Tests/Unit/Services/XxxServiceTests.cs

**Test**:
```csharp
[Fact]
public async Task CreateAsync_WithValidData_ShouldReturnXxx()
{
    // Arrange
    var dto = new CreateXxxDto { Field1 = "test" };

    // Act
    var result = await _service.CreateAsync(dto, userId);

    // Assert
    Assert.NotNull(result); // FAILS - service not implemented
}
```

**Commit**: `test(xxx): add service creation test (RED)`

---

### Task 8: Service Implementation - GREEN (30min)
**Files**:
- Services/XxxService.cs

**Implementation**:
```csharp
public class XxxService : IXxxService
{
    private readonly ApplicationDbContext _context;

    public async Task<XxxResponseDto> CreateAsync(CreateXxxDto dto, Guid userId)
    {
        var xxx = new Xxx
        {
            Field1 = dto.Field1,
            UserId = userId
        };

        _context.Xxxs.Add(xxx);
        await _context.SaveChangesAsync();

        return MapToDto(xxx);
    }
}
```

**Test**: Run test from Task 7 → PASSES

**Commit**: `feat(xxx): implement service create method (GREEN)`

---

### Task 9: Controller - RED (25min)
**Files**:
- Controllers/XxxController.cs
- Tests/Integration/XxxControllerTests.cs

**Test**:
```csharp
[Fact]
public async Task Post_WithValidData_ShouldReturn201()
{
    // Arrange
    var dto = new CreateXxxDto { Field1 = "test" };

    // Act
    var response = await _client.PostAsJsonAsync("/api/xxx", dto);

    // Assert
    Assert.Equal(HttpStatusCode.Created, response.StatusCode); // FAILS
}
```

**Commit**: `test(xxx): add controller post test (RED)`

---

### Task 10: Controller - GREEN (20min)
**Files**:
- Controllers/XxxController.cs

**Implementation**:
```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class XxxController : ControllerBase
{
    private readonly IXxxService _service;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateXxxDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _service.CreateAsync(dto, userId);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }
}
```

**Test**: Run test from Task 9 → PASSES

**Commit**: `feat(xxx): implement controller post endpoint (GREEN)`

---

### Task 11: SignalR Hub - RED (if needed) (25min)
**Files**:
- Hubs/XxxHub.cs
- Tests/Integration/XxxHubTests.cs

**Test**:
```csharp
[Fact]
public async Task JoinRoom_ShouldAddUserToGroup()
{
    // Arrange & Act
    await _hub.JoinRoom("room-123");

    // Assert
    // Verify user in group - FAILS
}
```

**Commit**: `test(xxx): add hub join room test (RED)`

---

### Task 12: SignalR Hub - GREEN (20min)
**Files**:
- Hubs/XxxHub.cs
- Program.cs (register hub)

**Implementation**:
```csharp
public class XxxHub : Hub
{
    [Authorize]
    public async Task JoinRoom(string roomId)
    {
        var userId = Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        await Groups.AddToGroupAsync(Context.ConnectionId, $"room-{roomId}");
        await Clients.Group($"room-{roomId}").SendAsync("UserJoined", userId);
    }
}
```

**Test**: Run test from Task 11 → PASSES

**Commit**: `feat(xxx): implement signalr hub (GREEN)`

---

### Task 13: Integration Test - End-to-End (30min)
**Files**:
- Tests/Integration/XxxE2ETests.cs

**Test**:
```csharp
[Fact]
public async Task FullFlow_CreateUpdateDelete_ShouldWork()
{
    // Arrange
    var createDto = new CreateXxxDto { Field1 = "test" };

    // Act 1: Create
    var createResponse = await _client.PostAsJsonAsync("/api/xxx", createDto);
    var created = await createResponse.Content.ReadFromJsonAsync<XxxResponseDto>();

    // Act 2: Update
    var updateDto = new UpdateXxxDto { Field1 = "updated" };
    var updateResponse = await _client.PutAsJsonAsync($"/api/xxx/{created.Id}", updateDto);

    // Act 3: Get
    var getResponse = await _client.GetAsync($"/api/xxx/{created.Id}");
    var retrieved = await getResponse.Content.ReadFromJsonAsync<XxxResponseDto>();

    // Act 4: Delete
    var deleteResponse = await _client.DeleteAsync($"/api/xxx/{created.Id}");

    // Assert
    Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
    Assert.Equal("updated", retrieved.Field1);
    Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
}
```

**Commit**: `test(xxx): add e2e integration test (GREEN)`

---

### Task 14: Documentation (15min)
**Files**:
- docs/api/xxx-endpoints.md
- README.md (update if needed)

**Content**:
```markdown
# Xxx API Endpoints

## POST /api/xxx
Creates a new xxx resource...

## GET /api/xxx/{id}
Retrieves xxx by ID...
```

**Commit**: `docs(xxx): add api documentation`

---

### Task 15: Refactoring (optional) (20min)
**Review**:
- Code duplication?
- Magic strings/numbers?
- Naming clarity?
- Performance optimizations?

**Commit**: `refactor(xxx): improve code clarity and performance`

```

---

## ✅ Checklist Before Marking Feature "Done"

### Code Quality
- [ ] All tests pass (Unit + Integration + E2E)
- [ ] No compiler warnings
- [ ] Code follows project conventions
- [ ] No hardcoded values (use configuration)
- [ ] Proper error handling with try-catch
- [ ] Input validation with FluentValidation or DataAnnotations

### Performance
- [ ] No N+1 queries (use `.Include()`)
- [ ] Proper indexes on new columns
- [ ] Pagination for list endpoints
- [ ] Async/await used correctly
- [ ] Consider caching for expensive operations

### Security
- [ ] All endpoints have `[Authorize]` attribute
- [ ] User ownership validation (`userId == currentUserId`)
- [ ] SQL injection prevention (parameterized queries via EF)
- [ ] XSS prevention (sanitize HTML content)
- [ ] Rate limiting on expensive endpoints

### Real-time (if applicable)
- [ ] SignalR authorization check
- [ ] Room-based broadcasting (not global)
- [ ] Throttling (max updates per second)
- [ ] Handle disconnections gracefully
- [ ] Test with 50+ concurrent connections

### Database
- [ ] Migration tested locally
- [ ] Rollback plan exists
- [ ] Foreign keys with proper `ON DELETE` behavior
- [ ] Indexes on frequently queried columns
- [ ] `updated_at` trigger applied

### API
- [ ] RESTful conventions followed
- [ ] Proper HTTP status codes (200, 201, 400, 404, 500)
- [ ] Consistent response format
- [ ] API documented in docs/api/

### Mobile Integration
- [ ] DTOs match mobile models
- [ ] Error responses are mobile-friendly
- [ ] Consider offline scenarios
- [ ] Pagination supported

### Documentation
- [ ] API endpoints documented
- [ ] README updated (if major feature)
- [ ] Code comments for complex logic
- [ ] Design doc in docs/plans/

### Testing
- [ ] Unit test coverage > 80%
- [ ] All edge cases covered
- [ ] Error scenarios tested
- [ ] Performance test if applicable

---

## 🎨 Schedule & Notes Specific Patterns

### ✅ GOOD Patterns

#### Time-bounded Queries
```csharp
// ✅ GOOD: Always filter by date range
var schedules = await _context.Schedules
    .Where(s => s.UserId == userId && s.StartDate >= startDate && s.EndDate <= endDate)
    .Include(s => s.Subject)
    .ToListAsync();
```

#### Timezone Handling
```csharp
// ✅ GOOD: Store UTC, convert for display
var utcTime = DateTime.UtcNow;
_context.Schedules.Add(new Schedule { StartTime = utcTime });

// When returning to client
var userTimezone = TimeZoneInfo.FindSystemTimeZoneById(user.Timezone);
var localTime = TimeZoneInfo.ConvertTimeFromUtc(utcTime, userTimezone);
```

#### SignalR Room-based Broadcasting
```csharp
// ✅ GOOD: Broadcast to specific room
await Clients.Group($"note-{noteId}").SendAsync("ReceiveUpdate", update);

// ✅ GOOD: Throttle updates
if (DateTime.UtcNow - lastUpdate > TimeSpan.FromSeconds(1))
{
    await BroadcastUpdate();
}
```

#### Efficient Note Search
```csharp
// ✅ GOOD: Use full-text search
var notes = await _context.Notes
    .FromSqlInterpolated($@"
        SELECT * FROM notes
        WHERE user_id = {userId}
        AND to_tsvector('english', title || ' ' || content) @@ plainto_tsquery('english', {keyword})
    ")
    .ToListAsync();
```

#### Pagination
```csharp
// ✅ GOOD: Paginate large lists
var notes = await _context.Notes
    .Where(n => n.UserId == userId)
    .OrderByDescending(n => n.CreatedAt)
    .Skip((page - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync();
```

---

### ❌ BAD Patterns (AVOID)

#### No Time Range Filter
```csharp
// ❌ BAD: Loads ALL schedules
var schedules = await _context.Schedules
    .Where(s => s.UserId == userId)
    .ToListAsync(); // Could be thousands!
```

#### N+1 Queries
```csharp
// ❌ BAD: N+1 queries
var schedules = await _context.Schedules.ToListAsync();
foreach (var schedule in schedules)
{
    var subject = await _context.Subjects.FindAsync(schedule.SubjectId); // N queries!
}
```

#### Global SignalR Broadcast
```csharp
// ❌ BAD: Everyone receives update
await Clients.All.SendAsync("ReceiveUpdate", update); // Don't do this!
```

#### LIKE Search
```csharp
// ❌ BAD: Slow LIKE query
var notes = await _context.Notes
    .Where(n => n.Title.Contains(keyword) || n.Content.Contains(keyword))
    .ToListAsync(); // Slow on large datasets!
```

#### Storing Local Time
```csharp
// ❌ BAD: Storing local time causes timezone bugs
var localTime = DateTime.Now; // Wrong!
_context.Schedules.Add(new Schedule { StartTime = localTime });
```

---

## 🚀 After Implementation

### Manual Testing Checklist
- [ ] Test happy path in Postman/Swagger
- [ ] Test with invalid data (400 errors)
- [ ] Test with unauthorized user (401/403)
- [ ] Test with non-existent resource (404)
- [ ] Test concurrent requests (if real-time)

### Code Review
- [ ] Self-review all changes
- [ ] Run all tests: `dotnet test`
- [ ] Check test coverage: `dotnet test /p:CollectCoverage=true`
- [ ] Run linter/formatter

### Git Workflow
```bash
# Create feature branch
git checkout -b feature/xxx-feature

# Commit regularly (RED-GREEN-REFACTOR)
git add .
git commit -m "test(xxx): add test (RED)"
git commit -m "feat(xxx): implement feature (GREEN)"

# Push and create PR
git push origin feature/xxx-feature
```

---

## 📚 Common Feature Examples

### Example 1: Add "Pin Note" Feature
1. Understand: Notes table already has `is_pinned` column
2. Brainstorm: Simple boolean toggle, no real-time needed
3. Design: `PATCH /api/notes/{id}/pin`, returns updated note
4. Implement: Service method + Controller endpoint + Tests (2 hours)

### Example 2: Add "Export Semester to .ics" Feature
1. Understand: Need iCalendar library (Ical.Net), schedules table has recurrence_rule
2. Brainstorm: Read-only export, no DB changes, handle recurring events
3. Design: `GET /api/calendar/export?semesterId=xxx`, returns .ics file
4. Implement: Service with Ical.Net + Controller + Tests (4 hours)

### Example 3: Add "AI Study Time Suggestion" Feature
1. Understand: Need Gemini API, user_study_patterns table exists
2. Brainstorm: Background job or on-demand?, cache suggestions
3. Design: `POST /api/ai/suggest-study-time`, calls Gemini, stores in ai_suggestions
4. Implement: Gemini service + AI service + Controller + Background job + Tests (6 hours)

---

## 🎯 Remember

- **ASK QUESTIONS** before coding
- **ONE QUESTION AT A TIME**
- **STOP AFTER EACH DESIGN SECTION** for user approval
- **TDD: RED → GREEN → REFACTOR**
- **COMMIT OFTEN** with clear messages
- **TEST EVERYTHING** before marking done

---

**Last Updated**: 2025-10-13
**Version**: 1.0
