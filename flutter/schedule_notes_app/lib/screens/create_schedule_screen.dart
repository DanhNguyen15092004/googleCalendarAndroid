import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/schedule_models.dart';
import '../providers/auth_provider.dart';
import '../providers/schedule_provider.dart';
import '../providers/subject_provider.dart';

class CreateScheduleScreen extends StatefulWidget {
  final SubjectResponse? preSelectedSubject;

  const CreateScheduleScreen({this.preSelectedSubject});

  @override
  _CreateScheduleScreenState createState() => _CreateScheduleScreenState();
}

class _CreateScheduleScreenState extends State<CreateScheduleScreen> {
  final _formKey = GlobalKey<FormState>();
  final _titleController = TextEditingController();
  final _locationController = TextEditingController();
  final _roomNumberController = TextEditingController();
  final _recurrenceRuleController = TextEditingController();

  String? _selectedSubjectId;
  String _scheduleType = 'regular';
  DateTime _startDate = DateTime.now();
  DateTime _endDate = DateTime.now().add(Duration(days: 30));
  TimeOfDay _startTime = TimeOfDay.now();
  TimeOfDay _endTime = TimeOfDay(hour: (TimeOfDay.now().hour + 1) % 24, minute: TimeOfDay.now().minute);
  bool _isRecurring = false;

  @override
  void initState() {
    super.initState();

    // If subject is pre-selected, set it
    if (widget.preSelectedSubject != null) {
      _selectedSubjectId = widget.preSelectedSubject!.subjectId;
    }

    final subjectProvider = Provider.of<SubjectProvider>(context, listen: false);
    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    if (authProvider.token != null && subjectProvider.subjects.isEmpty) {
      subjectProvider.loadSubjects(authProvider.token!);
    }
  }

  @override
  Widget build(BuildContext context) {
    final subjectProvider = Provider.of<SubjectProvider>(context);
    final scheduleProvider = Provider.of<ScheduleProvider>(context);

    return Scaffold(
      appBar: AppBar(title: Text('Create Schedule')),
      body: Padding(
        padding: EdgeInsets.all(16.0),
        child: Form(
          key: _formKey,
          child: SingleChildScrollView(
            child: Column(
              children: [
                DropdownButtonFormField<String>(
                  value: _selectedSubjectId,
                  decoration: InputDecoration(labelText: 'Subject'),
                  items: subjectProvider.subjects.map((subject) {
                    return DropdownMenuItem(
                      value: subject.subjectId,
                      child: Text(subject.subjectName),
                    );
                  }).toList(),
                  onChanged: (value) {
                    setState(() {
                      _selectedSubjectId = value;
                    });
                  },
                  validator: (value) {
                    if (value == null) {
                      return 'Please select a subject';
                    }
                    return null;
                  },
                ),
                DropdownButtonFormField<String>(
                  value: _scheduleType,
                  decoration: InputDecoration(labelText: 'Schedule Type'),
                  items: ['regular', 'exam', 'makeup', 'event'].map((type) {
                    return DropdownMenuItem(
                      value: type,
                      child: Text(type),
                    );
                  }).toList(),
                  onChanged: (value) {
                    setState(() {
                      _scheduleType = value!;
                    });
                  },
                ),
                TextFormField(
                  controller: _titleController,
                  decoration: InputDecoration(labelText: 'Title'),
                  validator: (value) {
                    if (value == null || value.isEmpty) {
                      return 'Please enter title';
                    }
                    return null;
                  },
                ),
                TextFormField(
                  controller: _locationController,
                  decoration: InputDecoration(labelText: 'Location (optional)'),
                ),
                TextFormField(
                  controller: _roomNumberController,
                  decoration: InputDecoration(labelText: 'Room Number (optional)'),
                ),
                Row(
                  children: [
                    Expanded(
                      child: Text('Start Date: ${_startDate.toLocal().toString().split(' ')[0]}'),
                    ),
                    TextButton(
                      onPressed: () => _selectDate(context, true),
                      child: Text('Select'),
                    ),
                  ],
                ),
                Row(
                  children: [
                    Expanded(
                      child: Text('End Date: ${_endDate.toLocal().toString().split(' ')[0]}'),
                    ),
                    TextButton(
                      onPressed: () => _selectDate(context, false),
                      child: Text('Select'),
                    ),
                  ],
                ),
                Row(
                  children: [
                    Expanded(
                      child: Text('Start Time: ${_startTime.format(context)}'),
                    ),
                    TextButton(
                      onPressed: () => _selectTime(context, true),
                      child: Text('Select'),
                    ),
                  ],
                ),
                Row(
                  children: [
                    Expanded(
                      child: Text('End Time: ${_endTime.format(context)}'),
                    ),
                    TextButton(
                      onPressed: () => _selectTime(context, false),
                      child: Text('Select'),
                    ),
                  ],
                ),
                CheckboxListTile(
                  title: Text('Is Recurring'),
                  value: _isRecurring,
                  onChanged: (value) {
                    setState(() {
                      _isRecurring = value!;
                    });
                  },
                ),
                if (_isRecurring)
                  TextFormField(
                    controller: _recurrenceRuleController,
                    decoration: InputDecoration(labelText: 'Recurrence Rule (RRULE)'),
                    validator: (value) {
                      if (_isRecurring && (value == null || value.isEmpty)) {
                        return 'Please enter recurrence rule';
                      }
                      return null;
                    },
                  ),
                SizedBox(height: 20),
                if (scheduleProvider.isLoading)
                  CircularProgressIndicator()
                else
                  ElevatedButton(
                    onPressed: _createSchedule,
                    child: Text('Create Schedule'),
                  ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  Future<void> _selectDate(BuildContext context, bool isStart) async {
    final DateTime? picked = await showDatePicker(
      context: context,
      initialDate: isStart ? _startDate : _endDate,
      firstDate: DateTime.now(),
      lastDate: DateTime(2101),
    );
    if (picked != null) {
      setState(() {
        if (isStart) {
          _startDate = picked;
        } else {
          _endDate = picked;
        }
      });
    }
  }

  Future<void> _selectTime(BuildContext context, bool isStart) async {
    final TimeOfDay? picked = await showTimePicker(
      context: context,
      initialTime: isStart ? _startTime : _endTime,
    );
    if (picked != null) {
      setState(() {
        if (isStart) {
          _startTime = picked;
        } else {
          _endTime = picked;
        }
      });
    }
  }

  void _createSchedule() async {
    if (_formKey.currentState!.validate()) {
      final authProvider = Provider.of<AuthProvider>(context, listen: false);
      final scheduleProvider = Provider.of<ScheduleProvider>(context, listen: false);

      if (authProvider.token != null && _selectedSubjectId != null) {
        try {
          final startDateTime = DateTime(
            _startDate.year,
            _startDate.month,
            _startDate.day,
            _startTime.hour,
            _startTime.minute,
          );
          final endDateTime = DateTime(
            _endDate.year,
            _endDate.month,
            _endDate.day,
            _endTime.hour,
            _endTime.minute,
          );

          final request = CreateScheduleRequest(
            subjectId: _selectedSubjectId!,
            scheduleType: _scheduleType,
            title: _titleController.text,
            location: _locationController.text.isEmpty ? null : _locationController.text,
            roomNumber: _roomNumberController.text.isEmpty ? null : _roomNumberController.text,
            startTime: startDateTime,
            endTime: endDateTime,
            startDate: _startDate,
            endDate: _endDate,
            isRecurring: _isRecurring,
            recurrenceRule: _isRecurring ? _recurrenceRuleController.text : null,
          );

          await scheduleProvider.createSchedule(authProvider.token!, request);
          Navigator.pop(context);
        } catch (e) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Failed to create schedule: $e')),
          );
        }
      }
    }
  }

  @override
  void dispose() {
    _titleController.dispose();
    _locationController.dispose();
    _roomNumberController.dispose();
    _recurrenceRuleController.dispose();
    super.dispose();
  }
}