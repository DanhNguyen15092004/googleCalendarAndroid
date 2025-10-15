import 'package:flutter/material.dart';
import '../models/schedule_models.dart';
import '../services/api_service.dart';

class SubjectProvider with ChangeNotifier {
  final ApiService _apiService = ApiService();

  List<SubjectResponse> _subjects = [];
  bool _isLoading = false;

  List<SubjectResponse> get subjects => _subjects;
  bool get isLoading => _isLoading;

  Future<void> loadSubjects(String token) async {
    _isLoading = true;
    notifyListeners();

    try {
      _subjects = await _apiService.getSubjects(token);
    } catch (e) {
      // Handle error
      _subjects = [];
    } finally {
      _isLoading = false;
      notifyListeners();
    }
  }

  Future<void> createSubject(String token, CreateSubjectRequest request) async {
    try {
      final newSubject = await _apiService.createSubject(token, request);
      _subjects.add(newSubject);
      notifyListeners();
    } catch (e) {
      rethrow;
    }
  }
}