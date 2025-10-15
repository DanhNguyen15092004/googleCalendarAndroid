import 'dart:convert';
import 'package:http/http.dart' as http;
import '../models/auth_models.dart';
import '../models/schedule_models.dart';

class ApiService {
  static const String baseUrl = 'http://10.0.2.2:5000/api'; // For Android emulator

  final http.Client _client;

  ApiService({http.Client? client}) : _client = client ?? http.Client();

  Map<String, String> _getAuthHeaders(String? token) {
    return {
      'Content-Type': 'application/json',
      if (token != null) 'Authorization': 'Bearer $token',
    };
  }

  // Auth endpoints
  Future<AuthResponse> register(RegisterRequest request) async {
    final response = await _client.post(
      Uri.parse('$baseUrl/auth/register'),
      headers: {'Content-Type': 'application/json'},
      body: jsonEncode(request.toJson()),
    );

    if (response.statusCode == 200) {
      return AuthResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Failed to register: ${response.body}');
    }
  }

  Future<AuthResponse> login(LoginRequest request) async {
    final response = await _client.post(
      Uri.parse('$baseUrl/auth/login'),
      headers: {'Content-Type': 'application/json'},
      body: jsonEncode(request.toJson()),
    );

    if (response.statusCode == 200) {
      return AuthResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Failed to login: ${response.body}');
    }
  }

  // Get current user profile
  Future<UserProfile> getCurrentUserProfile(String token) async {
    final response = await _client.get(
      Uri.parse('$baseUrl/users/me'),
      headers: _getAuthHeaders(token),
    );

    if (response.statusCode == 200) {
      return UserProfile.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Failed to get user profile: ${response.body}');
    }
  }

  // Schedule endpoints
  Future<List<ScheduleResponse>> getSchedules(String token, {
    DateTime? startDate,
    DateTime? endDate,
    String? subjectId,
  }) async {
    final queryParams = <String, String>{};
    if (startDate != null) queryParams['startDate'] = startDate.toIso8601String();
    if (endDate != null) queryParams['endDate'] = endDate.toIso8601String();
    if (subjectId != null) queryParams['subjectId'] = subjectId;

    final uri = Uri.parse('$baseUrl/schedules').replace(queryParameters: queryParams);

    final response = await _client.get(
      uri,
      headers: _getAuthHeaders(token),
    );

    if (response.statusCode == 200) {
      final List<dynamic> data = jsonDecode(response.body);
      return data.map((json) => ScheduleResponse.fromJson(json)).toList();
    } else {
      throw Exception('Failed to get schedules: ${response.body}');
    }
  }

  // Subject endpoints
  Future<List<SubjectResponse>> getSubjects(String token) async {
    final response = await _client.get(
      Uri.parse('$baseUrl/subjects'),
      headers: _getAuthHeaders(token),
    );

    if (response.statusCode == 200) {
      final List<dynamic> data = jsonDecode(response.body);
      return data.map((json) => SubjectResponse.fromJson(json)).toList();
    } else {
      throw Exception('Failed to get subjects: ${response.body}');
    }
  }

  Future<SubjectResponse> createSubject(String token, CreateSubjectRequest request) async {
    final response = await _client.post(
      Uri.parse('$baseUrl/subjects'),
      headers: _getAuthHeaders(token),
      body: jsonEncode(request.toJson()),
    );

    if (response.statusCode == 201) {
      return SubjectResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Failed to create subject: ${response.body}');
    }
  }

  Future<SubjectResponse> updateSubject(String token, String subjectId, CreateSubjectRequest request) async {
    final response = await _client.put(
      Uri.parse('$baseUrl/subjects/$subjectId'),
      headers: _getAuthHeaders(token),
      body: jsonEncode(request.toJson()),
    );

    if (response.statusCode == 200) {
      return SubjectResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Failed to update subject: ${response.body}');
    }
  }

  Future<void> deleteSubject(String token, String subjectId) async {
    final response = await _client.delete(
      Uri.parse('$baseUrl/subjects/$subjectId'),
      headers: _getAuthHeaders(token),
    );

    if (response.statusCode != 204 && response.statusCode != 200) {
      throw Exception('Failed to delete subject: ${response.body}');
    }
  }

  // Schedule creation
  Future<ScheduleResponse> createSchedule(String token, CreateScheduleRequest request) async {
    final response = await _client.post(
      Uri.parse('$baseUrl/schedules'),
      headers: _getAuthHeaders(token),
      body: jsonEncode(request.toJson()),
    );

    if (response.statusCode == 201) {
      return ScheduleResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Failed to create schedule: ${response.body}');
    }
  }

  Future<ScheduleResponse> updateSchedule(String token, String scheduleId, CreateScheduleRequest request) async {
    final response = await _client.put(
      Uri.parse('$baseUrl/schedules/$scheduleId'),
      headers: _getAuthHeaders(token),
      body: jsonEncode(request.toJson()),
    );

    if (response.statusCode == 200) {
      return ScheduleResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Failed to update schedule: ${response.body}');
    }
  }

  Future<void> deleteSchedule(String token, String scheduleId) async {
    final response = await _client.delete(
      Uri.parse('$baseUrl/schedules/$scheduleId'),
      headers: _getAuthHeaders(token),
    );

    if (response.statusCode != 204 && response.statusCode != 200) {
      throw Exception('Failed to delete schedule: ${response.body}');
    }
  }

  // Note creation
  Future<NoteResponse> createNote(String token, CreateNoteRequest request) async {
    final response = await _client.post(
      Uri.parse('$baseUrl/notes'),
      headers: _getAuthHeaders(token),
      body: jsonEncode(request.toJson()),
    );

    if (response.statusCode == 201) {
      return NoteResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Failed to create note: ${response.body}');
    }
  }

  Future<List<NoteResponse>> getNotes(String token, String scheduleId) async {
    final response = await _client.get(
      Uri.parse('$baseUrl/notes?scheduleId=$scheduleId'),
      headers: _getAuthHeaders(token),
    );

    if (response.statusCode == 200) {
      final List<dynamic> data = jsonDecode(response.body);
      return data.map((json) => NoteResponse.fromJson(json)).toList();
    } else {
      throw Exception('Failed to get notes: ${response.body}');
    }
  }

  // Update note
  Future<void> updateNote(String token, String noteId, String content) async {
    final response = await _client.put(
      Uri.parse('$baseUrl/notes/$noteId'),
      headers: _getAuthHeaders(token),
      body: jsonEncode({'content': content}),
    );

    if (response.statusCode != 204) {
      throw Exception('Failed to update note: ${response.body}');
    }
  }

  // Sharing endpoints
  Future<void> shareNote(String token, String noteId, ShareNoteRequest request) async {
    final response = await _client.post(
      Uri.parse('$baseUrl/notes/$noteId/share'),
      headers: _getAuthHeaders(token),
      body: jsonEncode(request.toJson()),
    );

    if (response.statusCode != 204) {
      throw Exception('Failed to share note: ${response.body}');
    }
  }

  Future<void> addCollaborator(String token, String noteId, AddCollaboratorRequest request) async {
    final response = await _client.post(
      Uri.parse('$baseUrl/notes/$noteId/collaborators'),
      headers: _getAuthHeaders(token),
      body: jsonEncode(request.toJson()),
    );

    if (response.statusCode != 204) {
      throw Exception('Failed to add collaborator: ${response.body}');
    }
  }

  Future<void> removeCollaborator(String token, String noteId, String collaboratorId) async {
    final response = await _client.delete(
      Uri.parse('$baseUrl/notes/$noteId/collaborators/$collaboratorId'),
      headers: _getAuthHeaders(token),
    );

    if (response.statusCode != 204) {
      throw Exception('Failed to remove collaborator: ${response.body}');
    }
  }

  Future<NoteResponse> getSharedNote(String shareLink) async {
    final response = await _client.get(
      Uri.parse('$baseUrl/notes/shared/$shareLink'),
      headers: {'Content-Type': 'application/json'},
    );

    if (response.statusCode == 200) {
      return NoteResponse.fromJson(jsonDecode(response.body));
    } else {
      throw Exception('Failed to get shared note: ${response.body}');
    }
  }

  Future<List<NoteResponse>> getSharedNotes(String token) async {
    final response = await _client.get(
      Uri.parse('$baseUrl/notes/shared'),
      headers: _getAuthHeaders(token),
    );

    if (response.statusCode == 200) {
      final List<dynamic> data = jsonDecode(response.body);
      return data.map((json) => NoteResponse.fromJson(json)).toList();
    } else {
      throw Exception('Failed to get shared notes: ${response.body}');
    }
  }

  // Upload attachment
  Future<AttachmentDto> uploadAttachment(String token, String noteId, String filePath) async {
    final uri = Uri.parse('$baseUrl/notes/$noteId/upload');
    
    final request = http.MultipartRequest('POST', uri);
    request.headers['Authorization'] = 'Bearer $token';
    
    // Add file to request
    final file = await http.MultipartFile.fromPath('file', filePath);
    request.files.add(file);
    
    final streamedResponse = await request.send();
    final response = await http.Response.fromStream(streamedResponse);
    
    if (response.statusCode == 200) {
      final jsonData = jsonDecode(response.body);
      return AttachmentDto.fromJson(jsonData);
    } else {
      throw Exception('Failed to upload attachment: ${response.body}');
    }
  }

  // Delete attachment
  Future<void> deleteAttachment(String token, String noteId, String attachmentId) async {
    final response = await _client.delete(
      Uri.parse('$baseUrl/notes/$noteId/attachments/$attachmentId'),
      headers: _getAuthHeaders(token),
    );

    if (response.statusCode != 204) {
      throw Exception('Failed to delete attachment: ${response.body}');
    }
  }
}