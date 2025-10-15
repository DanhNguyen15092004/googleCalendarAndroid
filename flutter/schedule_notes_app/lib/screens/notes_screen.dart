import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:provider/provider.dart';
import '../models/schedule_models.dart';
import '../providers/auth_provider.dart';
import '../services/api_service.dart';
import 'create_note_screen.dart';
import 'edit_note_screen.dart';

class NotesScreen extends StatefulWidget {
  final ScheduleResponse schedule;

  NotesScreen({required this.schedule});

  @override
  _NotesScreenState createState() => _NotesScreenState();
}

class _NotesScreenState extends State<NotesScreen> {
  final ApiService _apiService = ApiService();
  List<NoteResponse> _notes = [];
  bool _isLoading = true;

  @override
  void initState() {
    super.initState();
    _loadNotes();
  }

  Future<void> _loadNotes() async {
    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    if (authProvider.token != null) {
      try {
        _notes = await _apiService.getNotes(authProvider.token!, widget.schedule.scheduleId);
      } catch (e) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to load notes: $e')),
        );
      }
    }
    setState(() {
      _isLoading = false;
    });
  }

  Future<void> _toggleShare(NoteResponse note) async {
    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    if (authProvider.token == null) return;

    try {
      await _apiService.shareNote(
        authProvider.token!,
        note.noteId,
        ShareNoteRequest(isShared: !note.isShared),
      );
      await _loadNotes(); // Reload to get updated share link
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(note.isShared ? 'Note unshared' : 'Note shared')),
      );
    } catch (e) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to toggle share: $e')),
      );
    }
  }

  void _copyShareLink(String shareLink) {
    Clipboard.setData(ClipboardData(text: 'http://10.0.2.2:5000/api/notes/shared/$shareLink'));
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text('Share link copied to clipboard')),
    );
  }

  void _showCollaboratorDialog(NoteResponse note) {
    showDialog(
      context: context,
      builder: (context) => CollaboratorDialog(note: note, onUpdate: _loadNotes),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('${widget.schedule.title} - Notes'),
      ),
      body: _isLoading
          ? Center(child: CircularProgressIndicator())
          : _notes.isEmpty
              ? Center(child: Text('No notes yet'))
              : ListView.builder(
                  itemCount: _notes.length,
                  itemBuilder: (context, index) {
                    final note = _notes[index];
                    return Card(
                      margin: EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                      child: ListTile(
                        title: Text(
                          note.content.length > 50 ? '${note.content.substring(0, 50)}...' : note.content,
                        ),
                        subtitle: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text('Created: ${note.createdAt.toLocal()}'),
                            if (note.attachments != null && note.attachments!.isNotEmpty)
                              Text('${note.attachments!.length} attachment(s)', 
                                   style: TextStyle(color: Colors.blue, fontSize: 12)),
                            if (note.isShared) ...[
                              Text('Shared', style: TextStyle(color: Colors.green)),
                              if (note.shareLink != null)
                                Text('Link: ${note.shareLink}', style: TextStyle(fontSize: 12)),
                            ],
                          ],
                        ),
                        trailing: Row(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            IconButton(
                              icon: Icon(note.isShared ? Icons.stop : Icons.share),
                              onPressed: () => _toggleShare(note),
                              tooltip: note.isShared ? 'Unshare' : 'Share',
                            ),
                            if (note.isShared) ...[
                              IconButton(
                                icon: Icon(Icons.copy),
                                onPressed: note.shareLink != null ? () => _copyShareLink(note.shareLink!) : null,
                                tooltip: 'Copy share link',
                              ),
                              IconButton(
                                icon: Icon(Icons.people),
                                onPressed: () => _showCollaboratorDialog(note),
                                tooltip: 'Manage collaborators',
                              ),
                            ],
                          ],
                        ),
                        onTap: () {
                          Navigator.push(
                            context,
                            MaterialPageRoute(
                              builder: (context) => EditNoteScreen(note: note),
                            ),
                          ).then((result) {
                            if (result == true) {
                              _loadNotes(); // Reload notes after editing
                            }
                          });
                        },
                      ),
                    );
                  },
                ),
      floatingActionButton: FloatingActionButton(
        onPressed: () {
          Navigator.push(
            context,
            MaterialPageRoute(
              builder: (context) => CreateNoteScreen(scheduleId: widget.schedule.scheduleId),
            ),
          ).then((_) => _loadNotes()); // Reload notes after creating
        },
        child: Icon(Icons.add),
      ),
    );
  }
}

class CollaboratorDialog extends StatefulWidget {
  final NoteResponse note;
  final VoidCallback onUpdate;

  CollaboratorDialog({required this.note, required this.onUpdate});

  @override
  _CollaboratorDialogState createState() => _CollaboratorDialogState();
}

class _CollaboratorDialogState extends State<CollaboratorDialog> {
  final TextEditingController _userIdController = TextEditingController();
  final ApiService _apiService = ApiService();

  Future<void> _addCollaborator() async {
    if (_userIdController.text.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Please enter a User ID')),
      );
      return;
    }

    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    if (authProvider.token == null) return;

    try {
      await _apiService.addCollaborator(
        authProvider.token!,
        widget.note.noteId,
        AddCollaboratorRequest(userId: _userIdController.text),
      );
      widget.onUpdate();
      _userIdController.clear();
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Collaborator added')),
      );
    } catch (e) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to add collaborator: $e')),
      );
    }
  }

  Future<void> _removeCollaborator(String collaboratorId) async {
    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    if (authProvider.token == null) return;

    try {
      await _apiService.removeCollaborator(
        authProvider.token!,
        widget.note.noteId,
        collaboratorId,
      );
      widget.onUpdate();
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Collaborator removed')),
      );
    } catch (e) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Failed to remove collaborator: $e')),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Text('Manage Collaborators'),
      content: Container(
        width: double.maxFinite,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(
              controller: _userIdController,
              decoration: InputDecoration(
                labelText: 'User ID',
                hintText: 'Enter User ID to add as collaborator',
                border: OutlineInputBorder(),
              ),
              autofocus: true,
            ),
            SizedBox(height: 8),
            Text(
              'You can find User ID in Profile screen',
              style: TextStyle(fontSize: 12, color: Colors.grey),
            ),
            SizedBox(height: 16),
            ElevatedButton(
              onPressed: _addCollaborator,
              child: Text('Add Collaborator'),
              style: ElevatedButton.styleFrom(
                minimumSize: Size(double.infinity, 40),
              ),
            ),
            SizedBox(height: 16),
            Text('Current Collaborators:'),
            ...?widget.note.collaborators?.map((collaborator) => Card(
                  margin: EdgeInsets.symmetric(vertical: 4),
                  child: ListTile(
                    title: Text(collaborator),
                    trailing: IconButton(
                      icon: Icon(Icons.remove_circle, color: Colors.red),
                      onPressed: () => _removeCollaborator(collaborator),
                    ),
                  ),
                )),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(),
          child: Text('Close'),
        ),
      ],
    );
  }
}