# Mobile Integration Guide: SignalR Real-Time Collaboration

This guide explains how to integrate the notes sharing and real-time collaborative editing features with your Flutter mobile app for Android.

## Overview

The backend now supports:
- Notes sharing with individual share links
- Collaborator management (up to 5 collaborators per note)
- Real-time collaborative editing via SignalR
- Secure authentication for all operations

## Prerequisites

### Flutter Dependencies

Add these packages to your `pubspec.yaml`:

```yaml
dependencies:
  signalr_netcore: ^1.3.7  # SignalR client for Flutter
  http: ^1.2.1            # HTTP client for API calls
  shared_preferences: ^2.2.3  # Local storage for tokens
  provider: ^6.1.2        # State management
```

### Android Configuration

Add internet permission to `android/app/src/main/AndroidManifest.xml`:

```xml
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
    <uses-permission android:name="android.permission.INTERNET" />
    <uses-permission android:name="android.permission.ACCESS_NETWORK_STATE" />
    <!-- ... other permissions ... -->
</manifest>
```

## Authentication Setup

### JWT Token Management

Create a service to manage JWT tokens:

```dart
class AuthService {
  static const String _tokenKey = 'jwt_token';
  final SharedPreferences _prefs;

  AuthService(this._prefs);

  Future<String?> getToken() async {
    return _prefs.getString(_tokenKey);
  }

  Future<void> setToken(String token) async {
    await _prefs.setString(_tokenKey, token);
  }

  Future<void> clearToken() async {
    await _prefs.remove(_tokenKey);
  }

  Future<Map<String, String>> getAuthHeaders() async {
    final token = await getToken();
    return {
      'Content-Type': 'application/json',
      'Authorization': 'Bearer $token',
    };
  }
}
```

## API Integration

### Notes Sharing API

Create a service for notes sharing operations:

```dart
class NotesApiService {
  final String baseUrl;
  final AuthService _authService;
  final http.Client _client;

  NotesApiService(this.baseUrl, this._authService, this._client);

  // Share a note
  Future<String> shareNote(int noteId) async {
    final headers = await _authService.getAuthHeaders();
    final response = await _client.post(
      Uri.parse('$baseUrl/api/notes/$noteId/share'),
      headers: headers,
    );

    if (response.statusCode == 200) {
      final data = json.decode(response.body);
      return data['shareLink'];
    } else {
      throw Exception('Failed to share note');
    }
  }

  // Add collaborator
  Future<void> addCollaborator(int noteId, String userId) async {
    final headers = await _authService.getAuthHeaders();
    final response = await _client.post(
      Uri.parse('$baseUrl/api/notes/$noteId/collaborators'),
      headers: headers,
      body: json.encode({'userId': userId}),
    );

    if (response.statusCode != 200) {
      throw Exception('Failed to add collaborator');
    }
  }

  // Remove collaborator
  Future<void> removeCollaborator(int noteId, String userId) async {
    final headers = await _authService.getAuthHeaders();
    final response = await _client.delete(
      Uri.parse('$baseUrl/api/notes/$noteId/collaborators/$userId'),
      headers: headers,
    );

    if (response.statusCode != 204) {
      throw Exception('Failed to remove collaborator');
    }
  }

  // Access shared note
  Future<Note> getSharedNote(String shareLink) async {
    final response = await _client.get(
      Uri.parse('$baseUrl/api/notes/shared/$shareLink'),
    );

    if (response.statusCode == 200) {
      return Note.fromJson(json.decode(response.body));
    } else {
      throw Exception('Failed to access shared note');
    }
  }
}
```

## SignalR Real-Time Collaboration

### SignalR Service Setup

Create a SignalR service for real-time communication:

```dart
class SignalRService {
  late HubConnection _hubConnection;
  final String baseUrl;
  final AuthService _authService;

  // Stream controllers for real-time events
  final StreamController<NoteUpdate> _noteUpdatesController = StreamController.broadcast();
  final StreamController<CursorPosition> _cursorUpdatesController = StreamController.broadcast();

  Stream<NoteUpdate> get noteUpdates => _noteUpdatesController.stream;
  Stream<CursorPosition> get cursorUpdates => _cursorUpdatesController.stream;

  SignalRService(this.baseUrl, this._authService);

  Future<void> connect() async {
    final token = await _authService.getToken();
    if (token == null) throw Exception('No authentication token');

    _hubConnection = HubConnectionBuilder()
        .withUrl('$baseUrl/notesHub', options: HttpConnectionOptions(
          accessTokenFactory: () => Future.value(token),
        ))
        .withAutomaticReconnect()
        .build();

    // Register event handlers
    _hubConnection.on('NoteContentUpdated', (arguments) {
      final noteId = arguments![0] as int;
      final content = arguments[1] as String;
      final userId = arguments[2] as String;

      _noteUpdatesController.add(NoteUpdate(
        noteId: noteId,
        content: content,
        userId: userId,
      ));
    });

    _hubConnection.on('CursorPositionUpdated', (arguments) {
      final noteId = arguments![0] as int;
      final userId = arguments[1] as String;
      final position = arguments[2] as int;

      _cursorUpdatesController.add(CursorPosition(
        noteId: noteId,
        userId: userId,
        position: position,
      ));
    });

    await _hubConnection.start();
  }

  Future<void> disconnect() async {
    await _hubConnection.stop();
  }

  // Join a note's collaboration session
  Future<void> joinNoteGroup(int noteId) async {
    await _hubConnection.invoke('JoinNoteGroup', args: [noteId]);
  }

  // Leave a note's collaboration session
  Future<void> leaveNoteGroup(int noteId) async {
    await _hubConnection.invoke('LeaveNoteGroup', args: [noteId]);
  }

  // Send note content update
  Future<void> updateNoteContent(int noteId, String content) async {
    await _hubConnection.invoke('UpdateNoteContent', args: [noteId, content]);
  }

  // Send cursor position update
  Future<void> sendCursorPosition(int noteId, int position) async {
    await _hubConnection.invoke('SendCursorPosition', args: [noteId, position]);
  }

  void dispose() {
    _noteUpdatesController.close();
    _cursorUpdatesController.close();
  }
}

// Data models
class NoteUpdate {
  final int noteId;
  final String content;
  final String userId;

  NoteUpdate({required this.noteId, required this.content, required this.userId});
}

class CursorPosition {
  final int noteId;
  final String userId;
  final int position;

  CursorPosition({required this.noteId, required this.userId, required this.position});
}
```

### Note Editor with Real-Time Collaboration

Create a collaborative note editor widget:

```dart
class CollaborativeNoteEditor extends StatefulWidget {
  final Note note;
  final SignalRService signalRService;
  final NotesApiService apiService;

  const CollaborativeNoteEditor({
    Key? key,
    required this.note,
    required this.signalRService,
    required this.apiService,
  }) : super(key: key);

  @override
  _CollaborativeNoteEditorState createState() => _CollaborativeNoteEditorState();
}

class _CollaborativeNoteEditorState extends State<CollaborativeNoteEditor> {
  late TextEditingController _controller;
  late StreamSubscription<NoteUpdate> _noteUpdatesSubscription;
  late StreamSubscription<CursorPosition> _cursorUpdatesSubscription;

  // Track collaborator cursors
  final Map<String, int> _collaboratorCursors = {};

  @override
  void initState() {
    super.initState();
    _controller = TextEditingController(text: widget.note.content);

    // Join the note's collaboration group
    widget.signalRService.joinNoteGroup(widget.note.id);

    // Listen for real-time updates
    _noteUpdatesSubscription = widget.signalRService.noteUpdates
        .where((update) => update.noteId == widget.note.id)
        .listen(_handleNoteUpdate);

    _cursorUpdatesSubscription = widget.signalRService.cursorUpdates
        .where((cursor) => cursor.noteId == widget.note.id)
        .listen(_handleCursorUpdate);
  }

  void _handleNoteUpdate(NoteUpdate update) {
    if (update.userId != widget.apiService.currentUserId) {
      setState(() {
        _controller.text = update.content;
      });
    }
  }

  void _handleCursorUpdate(CursorPosition cursor) {
    setState(() {
      _collaboratorCursors[cursor.userId] = cursor.position;
    });
  }

  void _onTextChanged(String value) {
    // Send real-time update
    widget.signalRService.updateNoteContent(widget.note.id, value);

    // Update local note
    widget.note.content = value;
  }

  void _onCursorChanged(int position) {
    // Send cursor position update
    widget.signalRService.sendCursorPosition(widget.note.id, position);
  }

  @override
  Widget build(BuildContext context) {
    return Stack(
      children: [
        TextField(
          controller: _controller,
          onChanged: _onTextChanged,
          onSelectionChanged: (selection) {
            _onCursorChanged(selection.baseOffset);
          },
          maxLines: null,
          decoration: InputDecoration(
            hintText: 'Start writing your note...',
            border: OutlineInputBorder(),
          ),
        ),
        // Render collaborator cursors
        ..._collaboratorCursors.entries.map((entry) {
          return Positioned(
            top: _calculateCursorY(entry.value),
            left: _calculateCursorX(entry.value),
            child: Container(
              width: 2,
              height: 20,
              color: Colors.blue,
            ),
          );
        }),
      ],
    );
  }

  double _calculateCursorY(int position) {
    // Calculate Y position based on text position
    // This is a simplified calculation - you'll need to implement
    // proper text position calculation based on your text rendering
    return (position / 50) * 20; // Rough estimate
  }

  double _calculateCursorX(int position) {
    // Calculate X position based on text position
    return (position % 50) * 10; // Rough estimate
  }

  @override
  void dispose() {
    _noteUpdatesSubscription.cancel();
    _cursorUpdatesSubscription.cancel();
    widget.signalRService.leaveNoteGroup(widget.note.id);
    _controller.dispose();
    super.dispose();
  }
}
```

## Sharing UI Components

### Share Note Dialog

```dart
class ShareNoteDialog extends StatefulWidget {
  final Note note;
  final NotesApiService apiService;

  const ShareNoteDialog({
    Key? key,
    required this.note,
    required this.apiService,
  }) : super(key: key);

  @override
  _ShareNoteDialogState createState() => _ShareNoteDialogState();
}

class _ShareNoteDialogState extends State<ShareNoteDialog> {
  String? _shareLink;
  bool _isLoading = false;
  final List<String> _collaborators = [];

  Future<void> _shareNote() async {
    setState(() => _isLoading = true);
    try {
      final link = await widget.apiService.shareNote(widget.note.id);
      setState(() => _shareLink = link);
    } catch (e) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to share note: $e')),
      );
    } finally {
      setState(() => _isLoading = false);
    }
  }

  Future<void> _addCollaborator(String userId) async {
    try {
      await widget.apiService.addCollaborator(widget.note.id, userId);
      setState(() => _collaborators.add(userId));
    } catch (e) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to add collaborator: $e')),
      );
    }
  }

  Future<void> _removeCollaborator(String userId) async {
    try {
      await widget.apiService.removeCollaborator(widget.note.id, userId);
      setState(() => _collaborators.remove(userId));
    } catch (e) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to remove collaborator: $e')),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Text('Share Note'),
      content: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (_shareLink != null) ...[
            Text('Share Link:'),
            SelectableText(_shareLink!),
            SizedBox(height: 16),
          ],
          ElevatedButton(
            onPressed: _isLoading ? null : _shareNote,
            child: _isLoading
                ? CircularProgressIndicator()
                : Text(_shareLink != null ? 'Regenerate Link' : 'Generate Share Link'),
          ),
          SizedBox(height: 16),
          Text('Collaborators:'),
          ..._collaborators.map((userId) => ListTile(
            title: Text(userId),
            trailing: IconButton(
              icon: Icon(Icons.remove),
              onPressed: () => _removeCollaborator(userId),
            ),
          )),
          TextField(
            decoration: InputDecoration(
              hintText: 'Add collaborator (User ID)',
            ),
            onSubmitted: _addCollaborator,
          ),
        ],
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(),
          child: Text('Close'),
        ),
      ],
    );
  }
}
```

## State Management

### Provider Setup

Set up providers for dependency injection:

```dart
void main() async {
  WidgetsFlutterBinding.ensureInitialized();
  final prefs = await SharedPreferences.getInstance();

  runApp(
    MultiProvider(
      providers: [
        Provider<AuthService>(
          create: (_) => AuthService(prefs),
        ),
        Provider<NotesApiService>(
          create: (context) => NotesApiService(
            'https://your-api-url.com',
            context.read<AuthService>(),
            http.Client(),
          ),
        ),
        Provider<SignalRService>(
          create: (context) => SignalRService(
            'https://your-api-url.com',
            context.read<AuthService>(),
          ),
        ),
      ],
      child: MyApp(),
    ),
  );
}
```

## Error Handling and Connection Management

### Connection Recovery

```dart
class ConnectionManager {
  final SignalRService _signalRService;
  Timer? _reconnectTimer;

  ConnectionManager(this._signalRService) {
    _signalRService.hubConnection.onclose((error) {
      _scheduleReconnect();
    });
  }

  void _scheduleReconnect() {
    _reconnectTimer?.cancel();
    _reconnectTimer = Timer(Duration(seconds: 5), () async {
      try {
        await _signalRService.connect();
      } catch (e) {
        _scheduleReconnect(); // Retry again
      }
    });
  }

  void dispose() {
    _reconnectTimer?.cancel();
  }
}
```

## Security Considerations

1. **Token Management**: Always validate JWT tokens before SignalR connections
2. **Access Control**: Backend validates user permissions for each note operation
3. **HTTPS Only**: Ensure all connections use HTTPS in production
4. **Rate Limiting**: Implement rate limiting for real-time updates to prevent abuse

## Testing

### Unit Tests

```dart
void main() {
  test('SignalR service connects successfully', () async {
    final authService = MockAuthService();
    final signalRService = SignalRService('ws://test', authService);

    when(authService.getToken()).thenAnswer((_) async => 'test-token');

    await signalRService.connect();

    expect(signalRService.isConnected, true);
  });
}
```

### Integration Tests

```dart
void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  testWidgets('Collaborative editing works', (tester) async {
    // Test real-time collaboration between multiple users
    // This would require setting up test SignalR servers
  });
}
```

## Performance Optimization

1. **Debouncing**: Debounce text changes to reduce server load
2. **Compression**: Enable SignalR message compression
3. **Connection Pooling**: Reuse SignalR connections when possible
4. **Offline Support**: Implement offline editing with sync on reconnection

## Deployment Checklist

- [ ] Configure production API URLs
- [ ] Set up HTTPS certificates
- [ ] Configure CORS for mobile origins
- [ ] Test on physical Android devices
- [ ] Implement proper error handling and user feedback
- [ ] Add loading states for all async operations
- [ ] Test collaboration with multiple users simultaneously</content>
<parameter name="filePath">d:\GoogleCalendar\docs\mobile-integration-signalr.md