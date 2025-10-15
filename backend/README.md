# Schedule Notes API

A RESTful API for managing academic schedules with recurring functionality using iCalendar RRULE format.

## Features

- **Subject Management**: Create and manage academic subjects
- **Schedule Management**: Create schedules with recurring patterns
- **User Authentication**: JWT-based authentication with user-specific data isolation
- **Recurring Schedules**: Support for daily, weekly, and monthly recurring schedules using iCalendar RRULE format
- **Push Notifications**: Firebase Cloud Messaging integration for schedule reminders

## API Endpoints

### Subjects

#### GET /api/subjects
Get all subjects for the authenticated user.

**Response:**
```json
[
  {
    "subjectId": "uuid",
    "userId": "uuid",
    "subjectName": "Mathematics",
    "subjectCode": "MATH101",
    "credits": 3,
    "color": "#FF5733",
    "description": "Introduction to Calculus",
    "createdAt": "2025-01-01T00:00:00Z",
    "updatedAt": "2025-01-01T00:00:00Z"
  }
]
```

#### POST /api/subjects
Create a new subject.

**Request:**
```json
{
  "subjectName": "Computer Science",
  "subjectCode": "CS101",
  "credits": 4,
  "color": "#3366FF",
  "description": "Introduction to Programming"
}
```

#### GET /api/subjects/{id}
Get a specific subject by ID.

#### PUT /api/subjects/{id}
Update a subject.

#### DELETE /api/subjects/{id}
Delete a subject.

### Schedules

#### GET /api/schedules
Get all schedules for the authenticated user with optional filtering.

**Query Parameters:**
- `startDate`: Filter schedules starting from this date
- `endDate`: Filter schedules ending before this date
- `subjectId`: Filter schedules for a specific subject

**Response:**
```json
[
  {
    "scheduleId": "uuid",
    "userId": "uuid",
    "subjectId": "uuid",
    "scheduleType": "Lecture",
    "title": "Calculus Lecture",
    "location": "Room 101",
    "roomNumber": "101",
    "dayOfWeek": 1,
    "startTime": "09:00:00",
    "endTime": "10:30:00",
    "startDate": "2025-01-01",
    "endDate": "2025-05-01",
    "isRecurring": true,
    "recurrenceRule": "FREQ=WEEKLY;BYDAY=MO,WE,FR",
    "notes": "Bring calculator",
    "createdAt": "2025-01-01T00:00:00Z",
    "updatedAt": "2025-01-01T00:00:00Z",
    "subject": {
      "subjectId": "uuid",
      "userId": "uuid",
      "subjectName": "Mathematics",
      "subjectCode": "MATH101",
      "credits": 3,
      "color": "#FF5733",
      "description": "Introduction to Calculus",
      "createdAt": "2025-01-01T00:00:00Z",
      "updatedAt": "2025-01-01T00:00:00Z"
    }
  }
]
```

#### POST /api/schedules
Create a new schedule.

**Request:**
```json
{
  "subjectId": "uuid",
  "scheduleType": "Lecture",
  "title": "Calculus Lecture",
  "location": "Main Building",
  "roomNumber": "101",
  "startTime": "09:00:00",
  "endTime": "10:30:00",
  "startDate": "2025-01-01",
  "endDate": "2025-05-01",
  "isRecurring": true,
  "recurrenceRule": "FREQ=WEEKLY;BYDAY=MO,WE,FR",
  "notes": "Bring calculator"
}
```

#### GET /api/schedules/{id}
Get a specific schedule by ID.

#### PUT /api/schedules/{id}
Update a schedule.

#### DELETE /api/schedules/{id}
Delete a schedule.

## RRULE Format

The API uses iCalendar RRULE format for recurring schedules. Here are some examples:

### Weekly Recurring
- **Every Monday, Wednesday, Friday**: `FREQ=WEEKLY;BYDAY=MO,WE,FR`
- **Every Tuesday and Thursday**: `FREQ=WEEKLY;BYDAY=TU,TH`
- **Every Monday**: `FREQ=WEEKLY;BYDAY=MO`

### Daily Recurring
- **Every day**: `FREQ=DAILY`
- **Every weekday**: `FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR`

### Monthly Recurring
- **First day of every month**: `FREQ=MONTHLY;BYMONTHDAY=1`
- **Last day of every month**: `FREQ=MONTHLY;BYMONTHDAY=-1`

### With End Date
You can add UNTIL parameter to specify when the recurrence ends:
- **Weekly until December 31, 2025**: `FREQ=WEEKLY;BYDAY=MO,WE,FR;UNTIL=20251231`

## Authentication

All endpoints require JWT authentication. Include the JWT token in the Authorization header:

```
Authorization: Bearer <your-jwt-token>
```

## Error Handling

The API returns standard HTTP status codes:

- `200 OK`: Successful request
- `201 Created`: Resource created successfully
- `204 No Content`: Resource updated/deleted successfully
- `400 Bad Request`: Invalid request data (e.g., invalid RRULE format)
- `401 Unauthorized`: Missing or invalid authentication
- `404 Not Found`: Resource not found
- `500 Internal Server Error`: Server error

## Testing

The project includes comprehensive test coverage:

- **Unit Tests**: Test individual components and services
- **Integration Tests**: Test API endpoints with database operations
- **TDD Approach**: All features developed using Test-Driven Development

Run tests with:
```bash
dotnet test
```

## Architecture

- **Framework**: ASP.NET Core 8.0
- **Database**: SQL Server with Entity Framework Core 9.0
- **Authentication**: JWT Bearer tokens
- **Testing**: xUnit with Testcontainers for isolated database testing
- **Notifications**: Firebase Cloud Messaging
- **Background Jobs**: Hangfire for scheduled notifications