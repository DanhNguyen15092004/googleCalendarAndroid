class SubjectResponse {
  final String subjectId;
  final String userId;
  final String? semesterId;
  final String? subjectCode;
  final String subjectName;
  final int? credits;
  final String? color;
  final String? description;
  final DateTime createdAt;
  final DateTime updatedAt;

  SubjectResponse({
    required this.subjectId,
    required this.userId,
    required this.semesterId,
    required this.subjectCode,
    required this.subjectName,
    required this.credits,
    required this.color,
    required this.description,
    required this.createdAt,
    required this.updatedAt,
  });

  factory SubjectResponse.fromJson(Map<String, dynamic> json) => SubjectResponse(
        subjectId: json['subjectId'],
        userId: json['userId'],
        semesterId: json['semesterId'],
        subjectCode: json['subjectCode'],
        subjectName: json['subjectName'],
        credits: json['credits'],
        color: json['color'],
        description: json['description'],
        createdAt: DateTime.parse(json['createdAt']),
        updatedAt: DateTime.parse(json['updatedAt']),
      );
}

class CreateSubjectRequest {
  final String subjectName;
  final String? subjectCode;
  final int? credits;
  final String? color;
  final String? description;

  CreateSubjectRequest({
    required this.subjectName,
    this.subjectCode,
    this.credits,
    this.color,
    this.description,
  });

  Map<String, dynamic> toJson() => {
        'subjectName': subjectName,
        'subjectCode': subjectCode,
        'credits': credits,
        'color': color,
        'description': description,
      };
}

class CreateScheduleRequest {
  final String subjectId;
  final String scheduleType;
  final String title;
  final String? location;
  final String? roomNumber;
  final int? dayOfWeek;
  final DateTime startTime;
  final DateTime endTime;
  final DateTime startDate;
  final DateTime endDate;
  final bool isRecurring;
  final String? recurrenceRule;

  CreateScheduleRequest({
    required this.subjectId,
    required this.scheduleType,
    required this.title,
    this.location,
    this.roomNumber,
    this.dayOfWeek,
    required this.startTime,
    required this.endTime,
    required this.startDate,
    required this.endDate,
    this.isRecurring = false,
    this.recurrenceRule,
  });

  Map<String, dynamic> toJson() => {
        'subjectId': subjectId,
        'scheduleType': scheduleType,
        'title': title,
        'location': location,
        'roomNumber': roomNumber,
        'dayOfWeek': dayOfWeek,
        'startTime': startTime.toIso8601String(),
        'endTime': endTime.toIso8601String(),
        'startDate': startDate.toIso8601String(),
        'endDate': endDate.toIso8601String(),
        'isRecurring': isRecurring,
        'recurrenceRule': recurrenceRule,
      };
}

class CreateNoteRequest {
  final String scheduleId;
  final String content;

  CreateNoteRequest({
    required this.scheduleId,
    required this.content,
  });

  Map<String, dynamic> toJson() => {
        'scheduleId': scheduleId,
        'content': content,
      };
}

class ScheduleResponse {
  final String scheduleId;
  final String userId;
  final String subjectId;
  final String scheduleType;
  final String title;
  final String? location;
  final String? roomNumber;
  final int? dayOfWeek;
  final DateTime startTime;
  final DateTime endTime;
  final DateTime startDate;
  final DateTime endDate;
  final bool isRecurring;
  final String? recurrenceRule;
  final DateTime createdAt;
  final DateTime updatedAt;
  final SubjectResponse? subject;

  ScheduleResponse({
    required this.scheduleId,
    required this.userId,
    required this.subjectId,
    required this.scheduleType,
    required this.title,
    required this.location,
    required this.roomNumber,
    required this.dayOfWeek,
    required this.startTime,
    required this.endTime,
    required this.startDate,
    required this.endDate,
    required this.isRecurring,
    required this.recurrenceRule,
    required this.createdAt,
    required this.updatedAt,
    required this.subject,
  });

  factory ScheduleResponse.fromJson(Map<String, dynamic> json) => ScheduleResponse(
        scheduleId: json['scheduleId'],
        userId: json['userId'],
        subjectId: json['subjectId'],
        scheduleType: json['scheduleType'],
        title: json['title'],
        location: json['location'],
        roomNumber: json['roomNumber'],
        dayOfWeek: json['dayOfWeek'],
        startTime: DateTime.parse(json['startTime']),
        endTime: DateTime.parse(json['endTime']),
        startDate: DateTime.parse(json['startDate']),
        endDate: DateTime.parse(json['endDate']),
        isRecurring: json['isRecurring'],
        recurrenceRule: json['recurrenceRule'],
        createdAt: DateTime.parse(json['createdAt']),
        updatedAt: DateTime.parse(json['updatedAt']),
        subject: json['subject'] != null ? SubjectResponse.fromJson(json['subject']) : null,
      );
}

class NoteResponse {
  final String noteId;
  final String scheduleId;
  final String content;
  final DateTime createdAt;
  final DateTime updatedAt;
  final bool isShared;
  final String? shareLink;
  final List<String>? collaborators;
  final List<AttachmentDto>? attachments;

  NoteResponse({
    required this.noteId,
    required this.scheduleId,
    required this.content,
    required this.createdAt,
    required this.updatedAt,
    required this.isShared,
    required this.shareLink,
    required this.collaborators,
    required this.attachments,
  });

  factory NoteResponse.fromJson(Map<String, dynamic> json) => NoteResponse(
        noteId: json['noteId'],
        scheduleId: json['scheduleId'],
        content: json['content'],
        createdAt: DateTime.parse(json['createdAt']),
        updatedAt: DateTime.parse(json['updatedAt']),
        isShared: json['isShared'],
        shareLink: json['shareLink'],
        collaborators: json['collaborators'] != null ? List<String>.from(json['collaborators']) : null,
        attachments: json['attachments'] != null
            ? (json['attachments'] as List).map((item) => AttachmentDto.fromJson(item)).toList()
            : null,
      );
}

class ShareNoteRequest {
  final bool isShared;

  ShareNoteRequest({
    required this.isShared,
  });

  Map<String, dynamic> toJson() => {
        'isShared': isShared,
      };
}

class AddCollaboratorRequest {
  final String userId;

  AddCollaboratorRequest({
    required this.userId,
  });

  Map<String, dynamic> toJson() => {
        'userId': userId,
      };
}

class AttachmentDto {
  final String attachmentId;
  final String fileName;
  final String filePath;
  final String contentType;
  final int fileSize;
  final DateTime uploadedAt;

  AttachmentDto({
    required this.attachmentId,
    required this.fileName,
    required this.filePath,
    required this.contentType,
    required this.fileSize,
    required this.uploadedAt,
  });

  factory AttachmentDto.fromJson(Map<String, dynamic> json) => AttachmentDto(
        attachmentId: json['attachmentId'],
        fileName: json['fileName'],
        filePath: json['filePath'],
        contentType: json['contentType'],
        fileSize: json['fileSize'],
        uploadedAt: DateTime.parse(json['uploadedAt']),
      );
}