import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'providers/auth_provider.dart';
import 'providers/schedule_provider.dart';
import 'providers/subject_provider.dart';
import 'screens/login_screen.dart';
import 'screens/register_screen.dart';
import 'screens/home_screen.dart';
import 'screens/create_subject_screen.dart';
import 'screens/create_schedule_screen.dart';
import 'screens/schedule_list_screen.dart';
import 'screens/edit_subject_screen.dart';
import 'models/schedule_models.dart';

void main() {
  runApp(const MyApp());
}

class MyApp extends StatelessWidget {
  const MyApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        ChangeNotifierProvider(create: (_) => AuthProvider()),
        ChangeNotifierProvider(create: (_) => SubjectProvider()),
        ChangeNotifierProvider(create: (_) => ScheduleProvider()),
      ],
      child: MaterialApp(
        title: 'Schedule Notes App',
        theme: ThemeData(
          primarySwatch: Colors.blue,
        ),
        initialRoute: '/login',
        routes: {
          '/login': (context) => LoginScreen(),
          '/register': (context) => RegisterScreen(),
          '/home': (context) => HomeScreen(),
          '/create-subject': (context) => CreateSubjectScreen(),
        },
        onGenerateRoute: (settings) {
          if (settings.name == '/schedule-list') {
            final subject = settings.arguments as SubjectResponse;
            return MaterialPageRoute(
              builder: (context) => ScheduleListScreen(subject: subject),
            );
          } else if (settings.name == '/edit-subject') {
            final subject = settings.arguments as SubjectResponse;
            return MaterialPageRoute(
              builder: (context) => EditSubjectScreen(subject: subject),
            );
          } else if (settings.name == '/create-schedule') {
            // Can receive subject as optional argument
            final subject = settings.arguments as SubjectResponse?;
            return MaterialPageRoute(
              builder: (context) => CreateScheduleScreen(preSelectedSubject: subject),
            );
          }
          return null;
        },
      ),
    );
  }
}
