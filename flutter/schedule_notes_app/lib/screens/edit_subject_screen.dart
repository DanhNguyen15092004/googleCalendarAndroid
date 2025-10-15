import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/schedule_models.dart';
import '../providers/auth_provider.dart';
import '../providers/subject_provider.dart';
import '../services/api_service.dart';

class EditSubjectScreen extends StatefulWidget {
  final SubjectResponse subject;

  const EditSubjectScreen({required this.subject});

  @override
  _EditSubjectScreenState createState() => _EditSubjectScreenState();
}

class _EditSubjectScreenState extends State<EditSubjectScreen> {
  final _formKey = GlobalKey<FormState>();
  late TextEditingController _subjectNameController;
  late TextEditingController _subjectCodeController;

  late Color _selectedColor;
  bool _isLoading = false;

  @override
  void initState() {
    super.initState();
    _subjectNameController = TextEditingController(text: widget.subject.subjectName);
    _subjectCodeController = TextEditingController(text: widget.subject.subjectCode ?? '');

    // Parse existing color
    _selectedColor = Colors.blue;
    if (widget.subject.color != null && widget.subject.color!.isNotEmpty) {
      try {
        final hexColor = widget.subject.color!.replaceAll('#', '');
        _selectedColor = Color(int.parse('FF$hexColor', radix: 16));
      } catch (e) {
        _selectedColor = Colors.blue;
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Chỉnh sửa môn học'),
        backgroundColor: Colors.blue,
      ),
      body: Padding(
        padding: EdgeInsets.all(16.0),
        child: Form(
          key: _formKey,
          child: SingleChildScrollView(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                _buildSectionTitle('Thông tin môn học'),
                SizedBox(height: 12),

                TextFormField(
                  controller: _subjectNameController,
                  decoration: InputDecoration(
                    labelText: 'Tên môn học *',
                    hintText: 'VD: Lập trình Web',
                    border: OutlineInputBorder(),
                    prefixIcon: Icon(Icons.book),
                  ),
                  validator: (value) {
                    if (value == null || value.isEmpty) {
                      return 'Vui lòng nhập tên môn học';
                    }
                    return null;
                  },
                ),
                SizedBox(height: 16),

                TextFormField(
                  controller: _subjectCodeController,
                  decoration: InputDecoration(
                    labelText: 'Mã môn học',
                    hintText: 'VD: IT101',
                    border: OutlineInputBorder(),
                    prefixIcon: Icon(Icons.tag),
                  ),
                ),
                SizedBox(height: 24),

                _buildSectionTitle('Màu sắc'),
                SizedBox(height: 12),
                _buildColorPicker(),
                SizedBox(height: 32),

                SizedBox(
                  width: double.infinity,
                  height: 50,
                  child: ElevatedButton(
                    onPressed: _isLoading ? null : _updateSubject,
                    style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.blue,
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(8),
                      ),
                    ),
                    child: _isLoading
                        ? CircularProgressIndicator(color: Colors.white)
                        : Text(
                            'Lưu thay đổi',
                            style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                          ),
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  Widget _buildSectionTitle(String title) {
    return Text(
      title,
      style: TextStyle(
        fontSize: 18,
        fontWeight: FontWeight.bold,
        color: Colors.black87,
      ),
    );
  }

  Widget _buildColorPicker() {
    final colors = [
      Colors.blue,
      Colors.red,
      Colors.green,
      Colors.orange,
      Colors.purple,
      Colors.pink,
      Colors.teal,
      Colors.indigo,
    ];

    return Wrap(
      spacing: 12,
      children: colors.map((color) {
        final isSelected = _selectedColor == color;
        return GestureDetector(
          onTap: () {
            setState(() {
              _selectedColor = color;
            });
          },
          child: Container(
            width: 50,
            height: 50,
            decoration: BoxDecoration(
              color: color,
              shape: BoxShape.circle,
              border: Border.all(
                color: isSelected ? Colors.black : Colors.transparent,
                width: 3,
              ),
            ),
            child: isSelected
                ? Icon(Icons.check, color: Colors.white)
                : null,
          ),
        );
      }).toList(),
    );
  }

  void _updateSubject() async {
    if (_formKey.currentState!.validate()) {
      setState(() {
        _isLoading = true;
      });

      final authProvider = Provider.of<AuthProvider>(context, listen: false);
      final subjectProvider = Provider.of<SubjectProvider>(context, listen: false);
      final apiService = ApiService();

      if (authProvider.token != null) {
        try {
          final subjectRequest = CreateSubjectRequest(
            subjectName: _subjectNameController.text,
            subjectCode: _subjectCodeController.text.isEmpty ? null : _subjectCodeController.text,
            color: '#${_selectedColor.value.toRadixString(16).substring(2)}',
          );

          await apiService.updateSubject(
            authProvider.token!,
            widget.subject.subjectId,
            subjectRequest,
          );

          await subjectProvider.loadSubjects(authProvider.token!);

          if (mounted) {
            ScaffoldMessenger.of(context).showSnackBar(
              SnackBar(content: Text('Cập nhật môn học thành công!')),
            );
            Navigator.pop(context);
          }
        } catch (e) {
          if (mounted) {
            ScaffoldMessenger.of(context).showSnackBar(
              SnackBar(content: Text('Lỗi: $e')),
            );
          }
        } finally {
          if (mounted) {
            setState(() {
              _isLoading = false;
            });
          }
        }
      }
    }
  }

  @override
  void dispose() {
    _subjectNameController.dispose();
    _subjectCodeController.dispose();
    super.dispose();
  }
}
