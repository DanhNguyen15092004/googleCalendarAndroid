import 'package:flutter/material.dart';
import '../models/schedule_models.dart';
import '../services/api_service.dart';

class ScheduleProvider with ChangeNotifier {
  final ApiService _apiService = ApiService();

  bool _isLoading = false;
  List<ScheduleResponse> _schedules = [];

  bool get isLoading => _isLoading;
  List<ScheduleResponse> get schedules => _schedules;

  Future<void> loadSchedules(String token, {
    DateTime? startDate,
    DateTime? endDate,
    String? subjectId,
  }) async {
    _isLoading = true;
    notifyListeners();

    try {
      _schedules = await _apiService.getSchedules(
        token,
        startDate: startDate,
        endDate: endDate,
        subjectId: subjectId,
      );
    } finally {
      _isLoading = false;
      notifyListeners();
    }
  }

  Future<void> createSchedule(String token, CreateScheduleRequest request) async {
    try {
      final newSchedule = await _apiService.createSchedule(token, request);
      _schedules.add(newSchedule);
      notifyListeners();
    } catch (e) {
      rethrow;
    }
  }
}