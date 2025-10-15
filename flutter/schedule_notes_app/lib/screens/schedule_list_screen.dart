import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:intl/intl.dart';
import '../models/schedule_models.dart';
import '../providers/auth_provider.dart';
import '../services/api_service.dart';
import 'notes_screen.dart';

class ScheduleListScreen extends StatefulWidget {
  final SubjectResponse subject;

  const ScheduleListScreen({required this.subject});

  @override
  _ScheduleListScreenState createState() => _ScheduleListScreenState();
}

class _ScheduleListScreenState extends State<ScheduleListScreen> {
  final ApiService _apiService = ApiService();
  List<ScheduleResponse> _schedules = [];
  bool _isLoading = true;

  @override
  void initState() {
    super.initState();
    _loadSchedules();
  }

  Future<void> _loadSchedules() async {
    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    if (authProvider.token != null) {
      try {
        final schedules = await _apiService.getSchedules(
          authProvider.token!,
          subjectId: widget.subject.subjectId,
        );
        setState(() {
          _schedules = schedules;
          _isLoading = false;
        });
      } catch (e) {
        setState(() {
          _isLoading = false;
        });
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Lỗi khi tải lịch học: $e')),
          );
        }
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    Color subjectColor = Colors.blue;

    // Parse color from hex string if available
    if (widget.subject.color != null && widget.subject.color!.isNotEmpty) {
      try {
        final hexColor = widget.subject.color!.replaceAll('#', '');
        subjectColor = Color(int.parse('FF$hexColor', radix: 16));
      } catch (e) {
        subjectColor = Colors.blue;
      }
    }

    return Scaffold(
      appBar: AppBar(
        title: Text(widget.subject.subjectName),
        backgroundColor: subjectColor,
      ),
      body: _isLoading
          ? Center(child: CircularProgressIndicator())
          : _schedules.isEmpty
              ? Center(
                  child: Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      Icon(Icons.schedule_outlined, size: 64, color: Colors.grey),
                      SizedBox(height: 16),
                      Text(
                        'Chưa có lịch học nào',
                        style: TextStyle(fontSize: 18, color: Colors.grey),
                      ),
                      SizedBox(height: 8),
                      Text(
                        'Nhấn nút + để thêm lịch học',
                        style: TextStyle(fontSize: 14, color: Colors.grey),
                      ),
                    ],
                  ),
                )
              : ListView.builder(
                  padding: EdgeInsets.all(16),
                  itemCount: _schedules.length,
                  itemBuilder: (context, index) {
                    final schedule = _schedules[index];
                    return _buildScheduleCard(schedule, subjectColor);
                  },
                ),
      floatingActionButton: FloatingActionButton(
        onPressed: () {
          Navigator.pushNamed(
            context,
            '/create-schedule',
            arguments: widget.subject,
          ).then((_) => _loadSchedules());
        },
        backgroundColor: subjectColor,
        child: Icon(Icons.add),
      ),
    );
  }

  Widget _buildScheduleCard(ScheduleResponse schedule, Color subjectColor) {
    final dateFormat = DateFormat('dd/MM/yyyy');
    final timeFormat = DateFormat('HH:mm');

    // Get weekday name
    String weekdayName = '';
    if (schedule.dayOfWeek != null) {
      const weekdays = ['', 'Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7', 'Chủ nhật'];
      weekdayName = weekdays[schedule.dayOfWeek!];
    }

    return Card(
      margin: EdgeInsets.only(bottom: 12),
      elevation: 2,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
      ),
      child: InkWell(
        onTap: () {
          Navigator.push(
            context,
            MaterialPageRoute(
              builder: (context) => NotesScreen(schedule: schedule),
            ),
          );
        },
        onLongPress: () {
          _showScheduleOptionsDialog(schedule);
        },
        borderRadius: BorderRadius.circular(12),
        child: Container(
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(12),
            border: Border.all(
              color: subjectColor.withAlpha(100),
              width: 2,
            ),
          ),
          child: Stack(
            children: [
              Padding(
                padding: EdgeInsets.all(16),
                child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // Title and weekday
                Row(
                  children: [
                    Expanded(
                      child: Text(
                        schedule.title,
                        style: TextStyle(
                          fontSize: 18,
                          fontWeight: FontWeight.bold,
                          color: Colors.black87,
                        ),
                      ),
                    ),
                    if (schedule.isRecurring)
                      Container(
                        padding: EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                        decoration: BoxDecoration(
                          color: subjectColor.withAlpha(50),
                          borderRadius: BorderRadius.circular(12),
                        ),
                        child: Row(
                          children: [
                            Icon(Icons.repeat, size: 14, color: subjectColor),
                            SizedBox(width: 4),
                            Text(
                              'Lặp lại',
                              style: TextStyle(
                                fontSize: 12,
                                color: subjectColor,
                                fontWeight: FontWeight.w500,
                              ),
                            ),
                          ],
                        ),
                      ),
                  ],
                ),
                SizedBox(height: 12),

                // Weekday
                if (weekdayName.isNotEmpty) ...[
                  Row(
                    children: [
                      Icon(Icons.calendar_today, size: 16, color: Colors.grey[600]),
                      SizedBox(width: 8),
                      Text(
                        weekdayName,
                        style: TextStyle(
                          fontSize: 14,
                          color: Colors.grey[700],
                          fontWeight: FontWeight.w500,
                        ),
                      ),
                    ],
                  ),
                  SizedBox(height: 8),
                ],

                // Time
                Row(
                  children: [
                    Icon(Icons.access_time, size: 16, color: Colors.grey[600]),
                    SizedBox(width: 8),
                    Text(
                      '${timeFormat.format(schedule.startTime)} - ${timeFormat.format(schedule.endTime)}',
                      style: TextStyle(
                        fontSize: 14,
                        color: Colors.grey[700],
                      ),
                    ),
                  ],
                ),
                SizedBox(height: 8),

                // Room
                if (schedule.roomNumber != null && schedule.roomNumber!.isNotEmpty) ...[
                  Row(
                    children: [
                      Icon(Icons.room, size: 16, color: Colors.grey[600]),
                      SizedBox(width: 8),
                      Text(
                        schedule.roomNumber!,
                        style: TextStyle(
                          fontSize: 14,
                          color: Colors.grey[700],
                        ),
                      ),
                    ],
                  ),
                  SizedBox(height: 8),
                ],

                // Date range
                Row(
                  children: [
                    Icon(Icons.date_range, size: 16, color: Colors.grey[600]),
                    SizedBox(width: 8),
                    Text(
                      '${dateFormat.format(schedule.startDate)} - ${dateFormat.format(schedule.endDate)}',
                      style: TextStyle(
                        fontSize: 14,
                        color: Colors.grey[700],
                      ),
                    ),
                  ],
                ),
              ],
                ),
              ),
              // Menu button in top right
              Positioned(
                top: 4,
                right: 4,
                child: PopupMenuButton<String>(
                  icon: Icon(Icons.more_vert, size: 20),
                  onSelected: (value) {
                    if (value == 'edit') {
                      Navigator.pushNamed(
                        context,
                        '/edit-schedule',
                        arguments: schedule,
                      ).then((_) => _loadSchedules());
                    } else if (value == 'delete') {
                      _confirmDeleteSchedule(schedule);
                    }
                  },
                  itemBuilder: (context) => [
                    PopupMenuItem(
                      value: 'edit',
                      child: Row(
                        children: [
                          Icon(Icons.edit, size: 18),
                          SizedBox(width: 8),
                          Text('Chỉnh sửa'),
                        ],
                      ),
                    ),
                    PopupMenuItem(
                      value: 'delete',
                      child: Row(
                        children: [
                          Icon(Icons.delete, size: 18, color: Colors.red),
                          SizedBox(width: 8),
                          Text('Xóa', style: TextStyle(color: Colors.red)),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  void _showScheduleOptionsDialog(ScheduleResponse schedule) {
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(schedule.title),
        content: Text('Chọn hành động:'),
        actions: [
          TextButton(
            onPressed: () {
              Navigator.pop(context);
              Navigator.pushNamed(
                context,
                '/edit-schedule',
                arguments: schedule,
              ).then((_) => _loadSchedules());
            },
            child: Text('Chỉnh sửa'),
          ),
          TextButton(
            onPressed: () {
              Navigator.pop(context);
              _confirmDeleteSchedule(schedule);
            },
            style: TextButton.styleFrom(foregroundColor: Colors.red),
            child: Text('Xóa'),
          ),
          TextButton(
            onPressed: () => Navigator.pop(context),
            child: Text('Hủy'),
          ),
        ],
      ),
    );
  }

  void _confirmDeleteSchedule(ScheduleResponse schedule) {
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: Text('Xác nhận xóa'),
        content: Text(
          'Bạn có chắc muốn xóa lịch học "${schedule.title}"?\n\nTất cả ghi chú liên quan sẽ bị xóa.',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context),
            child: Text('Hủy'),
          ),
          TextButton(
            onPressed: () async {
              Navigator.pop(context);
              await _deleteSchedule(schedule);
            },
            style: TextButton.styleFrom(foregroundColor: Colors.red),
            child: Text('Xóa'),
          ),
        ],
      ),
    );
  }

  Future<void> _deleteSchedule(ScheduleResponse schedule) async {
    final authProvider = Provider.of<AuthProvider>(context, listen: false);

    try {
      await _apiService.deleteSchedule(authProvider.token!, schedule.scheduleId);
      await _loadSchedules();

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Đã xóa lịch học thành công')),
        );
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Lỗi khi xóa: $e')),
        );
      }
    }
  }
}
