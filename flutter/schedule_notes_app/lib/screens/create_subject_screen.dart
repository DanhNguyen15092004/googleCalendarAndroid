import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:intl/intl.dart';
import '../models/schedule_models.dart';
import '../providers/auth_provider.dart';
import '../providers/subject_provider.dart';
import '../services/api_service.dart';

class CreateSubjectScreen extends StatefulWidget {
  @override
  _CreateSubjectScreenState createState() => _CreateSubjectScreenState();
}

class _CreateSubjectScreenState extends State<CreateSubjectScreen> {
  final _formKey = GlobalKey<FormState>();
  final _subjectNameController = TextEditingController();
  final _subjectCodeController = TextEditingController();
  final _roomNumberController = TextEditingController();

  // Schedule fields
  DateTime? _startDate;
  DateTime? _endDate;
  TimeOfDay? _startTime;
  TimeOfDay? _endTime;

  // Recurrence settings
  String _recurrenceType = 'none'; // none, weekly, monthly
  Set<int> _selectedWeekdays = {}; // 1=Monday, 2=Tuesday, ..., 7=Sunday

  // Color selection
  Color _selectedColor = Colors.blue;
  bool _isLoading = false;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Tạo môn học mới'),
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
                // Subject Info Section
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
                SizedBox(height: 16),

                TextFormField(
                  controller: _roomNumberController,
                  decoration: InputDecoration(
                    labelText: 'Phòng học *',
                    hintText: 'VD: A101',
                    border: OutlineInputBorder(),
                    prefixIcon: Icon(Icons.room),
                  ),
                  validator: (value) {
                    if (value == null || value.isEmpty) {
                      return 'Vui lòng nhập phòng học';
                    }
                    return null;
                  },
                ),
                SizedBox(height: 24),

                // Color Selection
                _buildSectionTitle('Màu sắc'),
                SizedBox(height: 12),
                _buildColorPicker(),
                SizedBox(height: 24),

                // Time Section
                _buildSectionTitle('Thời gian học'),
                SizedBox(height: 12),

                Row(
                  children: [
                    Expanded(
                      child: _buildDateField(
                        label: 'Ngày bắt đầu *',
                        date: _startDate,
                        onTap: () => _selectDate(context, true),
                      ),
                    ),
                    SizedBox(width: 12),
                    Expanded(
                      child: _buildDateField(
                        label: 'Ngày kết thúc *',
                        date: _endDate,
                        onTap: () => _selectDate(context, false),
                      ),
                    ),
                  ],
                ),
                SizedBox(height: 16),

                Row(
                  children: [
                    Expanded(
                      child: _buildTimeField(
                        label: 'Giờ bắt đầu *',
                        time: _startTime,
                        onTap: () => _selectTime(context, true),
                      ),
                    ),
                    SizedBox(width: 12),
                    Expanded(
                      child: _buildTimeField(
                        label: 'Giờ kết thúc *',
                        time: _endTime,
                        onTap: () => _selectTime(context, false),
                      ),
                    ),
                  ],
                ),
                SizedBox(height: 24),

                // Recurrence Section
                _buildSectionTitle('Lặp lại'),
                SizedBox(height: 12),
                _buildRecurrenceSelector(),

                if (_recurrenceType == 'weekly') ...[
                  SizedBox(height: 16),
                  _buildWeekdaySelector(),
                ],

                SizedBox(height: 32),

                // Submit Button
                SizedBox(
                  width: double.infinity,
                  height: 50,
                  child: ElevatedButton(
                    onPressed: _isLoading ? null : _createSubject,
                    style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.blue,
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(8),
                      ),
                    ),
                    child: _isLoading
                        ? CircularProgressIndicator(color: Colors.white)
                        : Text(
                            'Tạo môn học',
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

  Widget _buildDateField({
    required String label,
    required DateTime? date,
    required VoidCallback onTap,
  }) {
    return InkWell(
      onTap: onTap,
      child: InputDecorator(
        decoration: InputDecoration(
          labelText: label,
          border: OutlineInputBorder(),
          prefixIcon: Icon(Icons.calendar_today),
        ),
        child: Text(
          date != null ? DateFormat('dd/MM/yyyy').format(date) : 'Chọn ngày',
          style: TextStyle(fontSize: 16),
        ),
      ),
    );
  }

  Widget _buildTimeField({
    required String label,
    required TimeOfDay? time,
    required VoidCallback onTap,
  }) {
    return InkWell(
      onTap: onTap,
      child: InputDecorator(
        decoration: InputDecoration(
          labelText: label,
          border: OutlineInputBorder(),
          prefixIcon: Icon(Icons.access_time),
        ),
        child: Text(
          time != null ? time.format(context) : 'Chọn giờ',
          style: TextStyle(fontSize: 16),
        ),
      ),
    );
  }

  Widget _buildRecurrenceSelector() {
    return Container(
      decoration: BoxDecoration(
        border: Border.all(color: Colors.grey),
        borderRadius: BorderRadius.circular(4),
      ),
      child: Column(
        children: [
          RadioListTile<String>(
            title: Text('Không lặp lại'),
            value: 'none',
            groupValue: _recurrenceType,
            onChanged: (value) {
              setState(() {
                _recurrenceType = value!;
              });
            },
          ),
          RadioListTile<String>(
            title: Text('Hàng tuần'),
            value: 'weekly',
            groupValue: _recurrenceType,
            onChanged: (value) {
              setState(() {
                _recurrenceType = value!;
              });
            },
          ),
          RadioListTile<String>(
            title: Text('Hàng tháng'),
            value: 'monthly',
            groupValue: _recurrenceType,
            onChanged: (value) {
              setState(() {
                _recurrenceType = value!;
              });
            },
          ),
        ],
      ),
    );
  }

  Widget _buildWeekdaySelector() {
    final weekdays = [
      {'value': 1, 'label': 'T2'},
      {'value': 2, 'label': 'T3'},
      {'value': 3, 'label': 'T4'},
      {'value': 4, 'label': 'T5'},
      {'value': 5, 'label': 'T6'},
      {'value': 6, 'label': 'T7'},
      {'value': 7, 'label': 'CN'},
    ];

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          'Chọn các ngày trong tuần:',
          style: TextStyle(fontSize: 14, color: Colors.grey[700]),
        ),
        SizedBox(height: 8),
        Wrap(
          spacing: 8,
          children: weekdays.map((day) {
            final isSelected = _selectedWeekdays.contains(day['value']);
            return FilterChip(
              label: Text(day['label'] as String),
              selected: isSelected,
              onSelected: (selected) {
                setState(() {
                  if (selected) {
                    _selectedWeekdays.add(day['value'] as int);
                  } else {
                    _selectedWeekdays.remove(day['value']);
                  }
                });
              },
              selectedColor: Colors.blue.withOpacity(0.3),
            );
          }).toList(),
        ),
      ],
    );
  }

  Future<void> _selectDate(BuildContext context, bool isStartDate) async {
    final DateTime? picked = await showDatePicker(
      context: context,
      initialDate: DateTime.now(),
      firstDate: DateTime.now(),
      lastDate: DateTime.now().add(Duration(days: 365 * 2)),
    );
    if (picked != null) {
      setState(() {
        if (isStartDate) {
          _startDate = picked;
        } else {
          _endDate = picked;
        }
      });
    }
  }

  Future<void> _selectTime(BuildContext context, bool isStartTime) async {
    final TimeOfDay? picked = await showTimePicker(
      context: context,
      initialTime: TimeOfDay.now(),
    );
    if (picked != null) {
      setState(() {
        if (isStartTime) {
          _startTime = picked;
        } else {
          _endTime = picked;
        }
      });
    }
  }

  void _createSubject() async {
    if (_formKey.currentState!.validate()) {
      // Validate required schedule fields
      if (_startDate == null || _endDate == null || _startTime == null || _endTime == null) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Vui lòng điền đầy đủ thông tin thời gian')),
        );
        return;
      }

      if (_recurrenceType == 'weekly' && _selectedWeekdays.isEmpty) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Vui lòng chọn ít nhất một ngày trong tuần')),
        );
        return;
      }

      setState(() {
        _isLoading = true;
      });

      final authProvider = Provider.of<AuthProvider>(context, listen: false);
      final subjectProvider = Provider.of<SubjectProvider>(context, listen: false);
      final apiService = ApiService();

      if (authProvider.token != null) {
        try {
          // Step 1: Create Subject
          final subjectRequest = CreateSubjectRequest(
            subjectName: _subjectNameController.text,
            subjectCode: _subjectCodeController.text.isEmpty ? null : _subjectCodeController.text,
            color: '#${_selectedColor.value.toRadixString(16).substring(2)}',
          );

          await subjectProvider.createSubject(authProvider.token!, subjectRequest);

          // Get the newly created subject ID
          await subjectProvider.loadSubjects(authProvider.token!);
          final newSubject = subjectProvider.subjects.firstWhere(
            (s) => s.subjectName == _subjectNameController.text,
          );

          // Step 2: Create Schedule(s) based on recurrence type
          if (_recurrenceType == 'weekly' && _selectedWeekdays.isNotEmpty) {
            // Create multiple schedules for each selected weekday
            for (int weekday in _selectedWeekdays) {
              await _createScheduleForWeekday(
                apiService,
                authProvider.token!,
                newSubject.subjectId,
                weekday
              );
            }
          } else {
            // Create single schedule
            await _createSingleSchedule(
              apiService,
              authProvider.token!,
              newSubject.subjectId
            );
          }

          if (mounted) {
            ScaffoldMessenger.of(context).showSnackBar(
              SnackBar(content: Text('Tạo môn học thành công!')),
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

  Future<void> _createSingleSchedule(ApiService apiService, String token, String subjectId) async {
    final startDateTime = DateTime(
      _startDate!.year,
      _startDate!.month,
      _startDate!.day,
      _startTime!.hour,
      _startTime!.minute,
    );

    final endDateTime = DateTime(
      _startDate!.year,
      _startDate!.month,
      _startDate!.day,
      _endTime!.hour,
      _endTime!.minute,
    );

    String? recurrenceRule;
    if (_recurrenceType == 'weekly') {
      recurrenceRule = 'FREQ=WEEKLY';
    } else if (_recurrenceType == 'monthly') {
      recurrenceRule = 'FREQ=MONTHLY';
    }

    final scheduleRequest = CreateScheduleRequest(
      subjectId: subjectId,
      scheduleType: 'regular',
      title: _subjectNameController.text,
      roomNumber: _roomNumberController.text.isEmpty ? null : _roomNumberController.text,
      startTime: startDateTime,
      endTime: endDateTime,
      startDate: _startDate!,
      endDate: _endDate!,
      isRecurring: _recurrenceType != 'none',
      recurrenceRule: recurrenceRule,
    );

    await apiService.createSchedule(token, scheduleRequest);
  }

  Future<void> _createScheduleForWeekday(
    ApiService apiService,
    String token,
    String subjectId,
    int weekday
  ) async {
    // Find the first occurrence of this weekday starting from _startDate
    DateTime firstOccurrence = _startDate!;
    while (firstOccurrence.weekday != weekday) {
      firstOccurrence = firstOccurrence.add(Duration(days: 1));
      if (firstOccurrence.isAfter(_endDate!)) {
        return; // Skip if no occurrence found
      }
    }

    final startDateTime = DateTime(
      firstOccurrence.year,
      firstOccurrence.month,
      firstOccurrence.day,
      _startTime!.hour,
      _startTime!.minute,
    );

    final endDateTime = DateTime(
      firstOccurrence.year,
      firstOccurrence.month,
      firstOccurrence.day,
      _endTime!.hour,
      _endTime!.minute,
    );

    final weekdayNames = ['', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];

    final scheduleRequest = CreateScheduleRequest(
      subjectId: subjectId,
      scheduleType: 'regular',
      title: '${_subjectNameController.text} - ${weekdayNames[weekday]}',
      roomNumber: _roomNumberController.text.isEmpty ? null : _roomNumberController.text,
      dayOfWeek: weekday,
      startTime: startDateTime,
      endTime: endDateTime,
      startDate: firstOccurrence,
      endDate: _endDate!,
      isRecurring: true,
      recurrenceRule: 'FREQ=WEEKLY;BYDAY=${_getWeekdayCode(weekday)}',
    );

    await apiService.createSchedule(token, scheduleRequest);
  }

  String _getWeekdayCode(int weekday) {
    // Convert 1-7 (Monday-Sunday) to RRULE format (MO, TU, WE, TH, FR, SA, SU)
    const codes = ['', 'MO', 'TU', 'WE', 'TH', 'FR', 'SA', 'SU'];
    return codes[weekday];
  }

  @override
  void dispose() {
    _subjectNameController.dispose();
    _subjectCodeController.dispose();
    _roomNumberController.dispose();
    super.dispose();
  }
}