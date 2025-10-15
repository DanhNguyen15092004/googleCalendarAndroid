import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:provider/provider.dart';
import '../models/auth_models.dart';
import '../providers/auth_provider.dart';
import '../services/api_service.dart';

class ProfileScreen extends StatefulWidget {
  @override
  _ProfileScreenState createState() => _ProfileScreenState();
}

class _ProfileScreenState extends State<ProfileScreen> {
  final ApiService _apiService = ApiService();
  UserProfile? _userProfile;
  bool _isLoading = true;

  @override
  void initState() {
    super.initState();
    _loadUserProfile();
  }

  Future<void> _loadUserProfile() async {
    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    if (authProvider.token != null) {
      try {
        _userProfile = await _apiService.getCurrentUserProfile(authProvider.token!);
      } catch (e) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to load profile: $e')),
        );
      }
    }
    setState(() {
      _isLoading = false;
    });
  }

  void _copyUserId() {
    if (_userProfile != null) {
      Clipboard.setData(ClipboardData(text: _userProfile!.userId));
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('User ID copied to clipboard')),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Profile'),
      ),
      body: _isLoading
          ? Center(child: CircularProgressIndicator())
          : _userProfile == null
              ? Center(child: Text('Failed to load profile'))
              : Padding(
                  padding: EdgeInsets.all(16.0),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      CircleAvatar(
                        radius: 50,
                        backgroundColor: Colors.blue,
                        child: Text(
                          _userProfile!.username.isNotEmpty
                              ? _userProfile!.username[0].toUpperCase()
                              : _userProfile!.email[0].toUpperCase(),
                          style: TextStyle(fontSize: 30, color: Colors.white),
                        ),
                      ),
                      SizedBox(height: 20),
                      _buildInfoCard('User ID', _userProfile!.userId, showCopy: true),
                      _buildInfoCard('Email', _userProfile!.email),
                      _buildInfoCard('Username', _userProfile!.username),
                      if (_userProfile!.fullName != null)
                        _buildInfoCard('Full Name', _userProfile!.fullName!),
                      _buildInfoCard('Timezone', _userProfile!.timezone),
                      _buildInfoCard('Created At', _userProfile!.createdAt.toLocal().toString()),
                      if (_userProfile!.lastLoginAt != null)
                        _buildInfoCard('Last Login', _userProfile!.lastLoginAt!.toLocal().toString()),
                      _buildInfoCard('Active', _userProfile!.isActive ? 'Yes' : 'No'),
                      _buildInfoCard('Verified', _userProfile!.isVerified ? 'Yes' : 'No'),
                    ],
                  ),
                ),
    );
  }

  Widget _buildInfoCard(String label, String value, {bool showCopy = false}) {
    return Card(
      margin: EdgeInsets.symmetric(vertical: 4),
      child: Padding(
        padding: EdgeInsets.all(12),
        child: Row(
          children: [
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    label,
                    style: TextStyle(
                      fontSize: 12,
                      color: Colors.grey[600],
                    ),
                  ),
                  SizedBox(height: 4),
                  Text(
                    value,
                    style: TextStyle(fontSize: 16),
                  ),
                ],
              ),
            ),
            if (showCopy)
              IconButton(
                icon: Icon(Icons.copy),
                onPressed: _copyUserId,
                tooltip: 'Copy User ID',
              ),
          ],
        ),
      ),
    );
  }
}