import 'package:flutter/material.dart';
import '../models/auth_models.dart';
import '../services/api_service.dart';

class AuthProvider with ChangeNotifier {
  final ApiService _apiService = ApiService();

  bool _isLoading = false;
  String? _token;
  String? _userId;
  String? _email;

  bool get isLoading => _isLoading;
  String? get token => _token;
  String? get userId => _userId;
  String? get email => _email;
  bool get isAuthenticated => _token != null;

  Future<void> register({
    required String email,
    required String username,
    required String password,
    required String fullName,
    required String timezone,
  }) async {
    _isLoading = true;
    notifyListeners();

    try {
      final request = RegisterRequest(
        email: email,
        username: username,
        password: password,
        fullName: fullName,
        timezone: timezone,
      );

      final response = await _apiService.register(request);

      if (response.success && response.data != null) {
        _token = response.data!.token;
        _userId = response.data!.userId;
        _email = response.data!.email;
      } else {
        throw Exception(response.errors?.join(', ') ?? 'Registration failed');
      }
    } finally {
      _isLoading = false;
      notifyListeners();
    }
  }

  Future<void> login({
    required String email,
    required String password,
  }) async {
    _isLoading = true;
    notifyListeners();

    try {
      final request = LoginRequest(email: email, password: password);
      final response = await _apiService.login(request);

      if (response.success && response.data != null) {
        _token = response.data!.token;
        _userId = response.data!.userId;
        _email = response.data!.email;
      } else {
        throw Exception(response.errors?.join(', ') ?? 'Login failed');
      }
    } finally {
      _isLoading = false;
      notifyListeners();
    }
  }

  void logout() {
    _token = null;
    _userId = null;
    _email = null;
    notifyListeners();
  }
}