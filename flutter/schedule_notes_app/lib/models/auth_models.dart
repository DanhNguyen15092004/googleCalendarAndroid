class RegisterRequest {
  final String email;
  final String username;
  final String password;
  final String fullName;
  final String timezone;

  RegisterRequest({
    required this.email,
    required this.username,
    required this.password,
    required this.fullName,
    required this.timezone,
  });

  Map<String, dynamic> toJson() => {
        'email': email,
        'username': username,
        'password': password,
        'fullName': fullName,
        'timezone': timezone,
      };
}

class LoginRequest {
  final String email;
  final String password;

  LoginRequest({
    required this.email,
    required this.password,
  });

  Map<String, dynamic> toJson() => {
        'email': email,
        'password': password,
      };
}

class AuthResponse {
  final bool success;
  final AuthData? data;
  final List<String>? errors;

  AuthResponse({
    required this.success,
    this.data,
    this.errors,
  });

  factory AuthResponse.fromJson(Map<String, dynamic> json) => AuthResponse(
        success: json['success'],
        data: json['data'] != null ? AuthData.fromJson(json['data']) : null,
        errors: json['errors'] != null ? List<String>.from(json['errors']) : null,
      );
}

class AuthData {
  final String userId;
  final String email;
  final String token;

  AuthData({
    required this.userId,
    required this.email,
    required this.token,
  });

  factory AuthData.fromJson(Map<String, dynamic> json) => AuthData(
        userId: json['userId'],
        email: json['email'],
        token: json['token'],
      );
}

class UserProfile {
  final String userId;
  final String email;
  final String username;
  final String? fullName;
  final String? avatarUrl;
  final String timezone;
  final DateTime createdAt;
  final DateTime? lastLoginAt;
  final bool isActive;
  final bool isVerified;

  UserProfile({
    required this.userId,
    required this.email,
    required this.username,
    this.fullName,
    this.avatarUrl,
    required this.timezone,
    required this.createdAt,
    this.lastLoginAt,
    required this.isActive,
    required this.isVerified,
  });

  factory UserProfile.fromJson(Map<String, dynamic> json) => UserProfile(
        userId: json['userId'],
        email: json['email'],
        username: json['username'],
        fullName: json['fullName'],
        avatarUrl: json['avatarUrl'],
        timezone: json['timezone'],
        createdAt: DateTime.parse(json['createdAt']),
        lastLoginAt: json['lastLoginAt'] != null ? DateTime.parse(json['lastLoginAt']) : null,
        isActive: json['isActive'],
        isVerified: json['isVerified'],
      );
}