import 'dart:async';
import 'dart:io';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/schedule_models.dart';
import '../providers/auth_provider.dart';
import '../services/api_service.dart';
import 'package:file_picker/file_picker.dart';
import 'package:permission_handler/permission_handler.dart';
import 'package:http/http.dart' as http;
import 'package:path_provider/path_provider.dart';
import 'package:open_file/open_file.dart';
import 'image_viewer_screen.dart';

class EditNoteScreen extends StatefulWidget {
  final NoteResponse note;

  EditNoteScreen({required this.note});

  @override
  _EditNoteScreenState createState() => _EditNoteScreenState();
}

class _EditNoteScreenState extends State<EditNoteScreen> {
  final _formKey = GlobalKey<FormState>();
  late TextEditingController _contentController;
  final ApiService _apiService = ApiService();
  Timer? _debounceTimer;
  bool _isSaving = false;
  String _saveStatus = 'All changes saved';
  List<AttachmentDto> _attachments = [];

  @override
  void initState() {
    super.initState();
    _contentController = TextEditingController(text: widget.note.content);
    _contentController.addListener(_onContentChanged);
    _attachments = widget.note.attachments ?? [];
  }

  @override
  void dispose() {
    _contentController.removeListener(_onContentChanged);
    _debounceTimer?.cancel();
    _contentController.dispose();
    super.dispose();
  }

  void _onContentChanged() {
    if (_contentController.text != widget.note.content) {
      setState(() {
        _saveStatus = 'Saving...';
      });
      _debounceTimer?.cancel();
      _debounceTimer = Timer(Duration(seconds: 1), _autoSave);
    }
  }

  Future<void> _autoSave() async {
    if (_isSaving) return;

    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    if (authProvider.token == null) return;

    setState(() {
      _isSaving = true;
    });

    try {
      await _apiService.updateNote(
        authProvider.token!,
        widget.note.noteId,
        _contentController.text,
      );
      setState(() {
        _saveStatus = 'All changes saved';
      });
    } catch (e) {
      setState(() {
        _saveStatus = 'Failed to save';
      });
    } finally {
      setState(() {
        _isSaving = false;
      });
    }
  }

  Future<void> _pickAndUploadFile() async {
    // Kiểm tra và yêu cầu quyền truy cập file
    bool hasPermission = await _requestStoragePermission();
    if (!hasPermission) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Cần quyền truy cập để chọn file'),
          action: SnackBarAction(
            label: 'Cài đặt',
            onPressed: () => openAppSettings(),
          ),
        ),
      );
      return;
    }

    final result = await FilePicker.platform.pickFiles(
      type: FileType.custom,
      allowedExtensions: ['jpg', 'jpeg', 'png', 'gif', 'pdf', 'doc', 'docx', 'txt'],
    );

    if (result != null && result.files.single.path != null) {
      final authProvider = Provider.of<AuthProvider>(context, listen: false);
      if (authProvider.token == null) return;

      try {
        final attachment = await _apiService.uploadAttachment(
          authProvider.token!,
          widget.note.noteId,
          result.files.single.path!,
        );
        setState(() {
          _attachments.add(attachment);
        });
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('File uploaded successfully')),
        );
      } catch (e) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to upload file: $e')),
        );
      }
    }
  }

  Future<bool> _requestStoragePermission() async {
    if (Theme.of(context).platform == TargetPlatform.iOS) {
      // iOS tự động xử lý quyền khi mở picker
      return true;
    }

    // Thử yêu cầu quyền photos trước (Android 13+)
    var status = await Permission.photos.status;
    if (status.isDenied) {
      status = await Permission.photos.request();
    }

    // Nếu không có quyền photos, thử storage (Android 12 trở xuống)
    if (status.isDenied || status.isPermanentlyDenied) {
      status = await Permission.storage.status;
      if (status.isDenied) {
        status = await Permission.storage.request();
      }
    }

    return status.isGranted || status.isLimited;
  }


  Future<void> _deleteAttachment(String attachmentId) async {
    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    if (authProvider.token == null) return;

    try {
      await _apiService.deleteAttachment(
        authProvider.token!,
        widget.note.noteId,
        attachmentId,
      );
      setState(() {
        _attachments.removeWhere((a) => a.attachmentId == attachmentId);
      });
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Attachment deleted')),
      );
    } catch (e) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to delete attachment: $e')),
      );
    }
  }

  Future<void> _openAttachment(AttachmentDto attachment) async {
    final url = 'http://10.0.2.2:5000${attachment.filePath}';
    
    // Kiểm tra loại file
    if (attachment.contentType.startsWith('image/')) {
      // Hiển thị ảnh fullscreen trong app
      Navigator.push(
        context,
        MaterialPageRoute(
          builder: (context) => ImageViewerScreen(
            imageUrl: url,
            fileName: attachment.fileName,
          ),
        ),
      );
    } else if (attachment.contentType == 'text/plain') {
      // Hiển thị text trong app
      _showTextFile(url, attachment.fileName);
    } else {
      // PDF, DOC, etc. → Download và mở external app
      _downloadAndOpenFile(url, attachment.fileName);
    }
  }

  Future<void> _showTextFile(String url, String fileName) async {
    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (context) => Center(child: CircularProgressIndicator()),
    );

    try {
      final response = await http.get(Uri.parse(url));
      Navigator.pop(context);
      
      if (response.statusCode == 200) {
        showDialog(
          context: context,
          builder: (context) => AlertDialog(
            title: Text(fileName),
            content: SingleChildScrollView(
              child: Text(response.body),
            ),
            actions: [
              TextButton(
                onPressed: () => Navigator.pop(context),
                child: Text('Đóng'),
              ),
            ],
          ),
        );
      }
    } catch (e) {
      Navigator.pop(context);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Lỗi: $e')),
      );
    }
  }

  Future<void> _downloadAndOpenFile(String url, String fileName) async {
    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (context) => Center(child: CircularProgressIndicator()),
    );

    try {
      // Tải file từ server
      final response = await http.get(Uri.parse(url));

      if (response.statusCode != 200) {
        throw 'Không thể tải file từ server (Status: ${response.statusCode})';
      }

      // Lưu file vào cache directory (không cần quyền storage)
      final directory = await getTemporaryDirectory();
      final localFile = File('${directory.path}/$fileName');
      await localFile.writeAsBytes(response.bodyBytes);

      if (!mounted) return;
      Navigator.pop(context);

      // Mở file bằng open_file package
      final result = await OpenFile.open(localFile.path);

      if (!mounted) return;

      if (result.type != ResultType.done) {
        // Nếu không mở được, hiển thị thông báo
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('Không tìm thấy ứng dụng để mở file này'),
            duration: Duration(seconds: 3),
            action: SnackBarAction(
              label: 'OK',
              onPressed: () {},
            ),
          ),
        );
      } else {
        // Thành công
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('Đã mở file: $fileName'),
            duration: Duration(seconds: 2),
          ),
        );
      }
    } catch (e) {
      if (!mounted) return;
      if (Navigator.canPop(context)) Navigator.pop(context);

      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Lỗi: $e'),
          duration: Duration(seconds: 5),
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Edit Note'),
        bottom: PreferredSize(
          preferredSize: Size.fromHeight(24),
          child: Padding(
            padding: EdgeInsets.symmetric(horizontal: 16, vertical: 4),
            child: Row(
              children: [
                Text(
                  _saveStatus,
                  style: TextStyle(
                    fontSize: 12,
                    color: _saveStatus == 'All changes saved'
                        ? Colors.green
                        : _saveStatus == 'Saving...'
                            ? Colors.orange
                            : Colors.red,
                  ),
                ),
                if (_isSaving)
                  SizedBox(width: 8),
                if (_isSaving)
                  SizedBox(
                    width: 12,
                    height: 12,
                    child: CircularProgressIndicator(strokeWidth: 2),
                  ),
              ],
            ),
          ),
        ),
      ),
      body: Padding(
        padding: EdgeInsets.all(16.0),
        child: Form(
          key: _formKey,
          child: Column(
            children: [
              Expanded(
                child: Column(
                  children: [
                    Expanded(
                      child: TextFormField(
                        controller: _contentController,
                        decoration: InputDecoration(
                          labelText: 'Note Content',
                          border: OutlineInputBorder(),
                        ),
                        maxLines: null,
                        expands: true,
                        textAlignVertical: TextAlignVertical.top,
                        validator: (value) {
                          if (value == null || value.isEmpty) {
                            return 'Please enter note content';
                          }
                          return null;
                        },
                      ),
                    ),
                    // Hiển thị attachments trong note content
                    if (_attachments.isNotEmpty) ...[
                      SizedBox(height: 12),
                      Container(
                        padding: EdgeInsets.all(12),
                        decoration: BoxDecoration(
                          color: Colors.grey.shade50,
                          borderRadius: BorderRadius.circular(8),
                          border: Border.all(color: Colors.grey.shade300),
                        ),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Row(
                              children: [
                                Icon(Icons.attach_file, size: 18, color: Colors.grey.shade700),
                                SizedBox(width: 8),
                                Text(
                                  'Attachments (${_attachments.length})',
                                  style: TextStyle(
                                    fontWeight: FontWeight.bold,
                                    color: Colors.grey.shade700,
                                  ),
                                ),
                              ],
                            ),
                            SizedBox(height: 8),
                            Wrap(
                              spacing: 8,
                              runSpacing: 8,
                              children: _attachments.map((attachment) => _buildAttachmentChip(attachment)).toList(),
                            ),
                          ],
                        ),
                      ),
                    ],
                  ],
                ),
              ),
              if (widget.note.isShared) ...[
                SizedBox(height: 16),
                Container(
                  padding: EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    color: Colors.green.shade50,
                    borderRadius: BorderRadius.circular(8),
                    border: Border.all(color: Colors.green.shade200),
                  ),
                  child: Row(
                    children: [
                      Icon(Icons.share, color: Colors.green),
                      SizedBox(width: 8),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              'This note is shared',
                              style: TextStyle(
                                color: Colors.green.shade800,
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                            if (widget.note.shareLink != null)
                              Text(
                                'Share Link: ${widget.note.shareLink}',
                                style: TextStyle(
                                  color: Colors.green.shade700,
                                  fontSize: 12,
                                ),
                              ),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ],
          ),
        ),
      ),
      bottomNavigationBar: _attachments.isNotEmpty ? Container(
        padding: EdgeInsets.all(16),
        decoration: BoxDecoration(
          color: Colors.grey.shade100,
          border: Border(top: BorderSide(color: Colors.grey.shade300)),
        ),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Text(
                  'Attachments (${_attachments.length})',
                  style: TextStyle(fontWeight: FontWeight.bold),
                ),
                Spacer(),
                IconButton(
                  icon: Icon(Icons.attach_file),
                  onPressed: _pickAndUploadFile,
                  tooltip: 'Add attachment',
                ),
              ],
            ),
            SizedBox(height: 8),
            ..._attachments.map((attachment) => Card(
              margin: EdgeInsets.only(bottom: 8),
              child: ListTile(
                  leading: Icon(_getFileIcon(attachment.contentType)),
                title: Text(
                  attachment.fileName,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                ),
                subtitle: Text('${(attachment.fileSize / 1024).round()} KB'),
                trailing: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    IconButton(
                      icon: Icon(Icons.open_in_new, size: 20),
                      onPressed: () => _openAttachment(attachment),
                      tooltip: 'Open',
                    ),
                    IconButton(
                      icon: Icon(Icons.delete, size: 20, color: Colors.red),
                      onPressed: () => _deleteAttachment(attachment.attachmentId),
                      tooltip: 'Delete',
                    ),
                  ],
                ),
              ),
            )),
          ],
        ),
      ) : null,
      floatingActionButton: _attachments.isEmpty ? FloatingActionButton(
        onPressed: _pickAndUploadFile,
        child: Icon(Icons.attach_file),
        tooltip: 'Add attachment',
      ) : null,
    );
  }

  IconData _getFileIcon(String contentType) {
    if (contentType.startsWith('image/')) {
      return Icons.image;
    } else if (contentType == 'application/pdf') {
      return Icons.picture_as_pdf;
    } else if (contentType.contains('document') || contentType.contains('word')) {
      return Icons.description;
    } else {
      return Icons.insert_drive_file;
    }
  }

  Widget _buildAttachmentChip(AttachmentDto attachment) {
    
    return InkWell(
      onTap: () => _openAttachment(attachment),
      onLongPress: () => _showAttachmentOptions(attachment),
      child: Container(
        padding: EdgeInsets.symmetric(horizontal: 12, vertical: 8),
        decoration: BoxDecoration(
          color: Colors.blue.shade50,
          borderRadius: BorderRadius.circular(20),
          border: Border.all(color: Colors.blue.shade200),
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(
              _getFileIcon(attachment.contentType),
              size: 16,
              color: Colors.blue.shade700,
            ),
            SizedBox(width: 6),
            ConstrainedBox(
              constraints: BoxConstraints(maxWidth: 150),
              child: Text(
                attachment.fileName,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: TextStyle(
                  fontSize: 12,
                  color: Colors.blue.shade900,
                  fontWeight: FontWeight.w500,
                ),
              ),
            ),
            SizedBox(width: 4),
            Text(
              '(${(attachment.fileSize / 1024).round()} KB)',
              style: TextStyle(
                fontSize: 10,
                color: Colors.grey.shade600,
              ),
            ),
          ],
        ),
      ),
    );
  }

  void _showAttachmentOptions(AttachmentDto attachment) {
    showModalBottomSheet(
      context: context,
      builder: (context) => SafeArea(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            ListTile(
              leading: Icon(Icons.open_in_new, color: Colors.blue),
              title: Text('Mở file'),
              onTap: () {
                Navigator.pop(context);
                _openAttachment(attachment);
              },
            ),
            ListTile(
              leading: Icon(Icons.delete, color: Colors.red),
              title: Text('Xóa file'),
              onTap: () {
                Navigator.pop(context);
                _confirmDeleteAttachment(attachment.attachmentId);
              },
            ),
          ],
        ),
      ),
    );
  }

  void _confirmDeleteAttachment(String attachmentId) {
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: Text('Xóa file?'),
        content: Text('Bạn có chắc muốn xóa file này không?'),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context),
            child: Text('Hủy'),
          ),
          TextButton(
            onPressed: () {
              Navigator.pop(context);
              _deleteAttachment(attachmentId);
            },
            child: Text('Xóa', style: TextStyle(color: Colors.red)),
          ),
        ],
      ),
    );
  }
}