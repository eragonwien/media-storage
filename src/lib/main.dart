import 'package:flutter/material.dart';
import 'package:media_storage/pages/dashboard/dashboard_page.dart';
import 'package:media_storage/services/isolate_service.dart';
import 'package:media_storage/states/app_state.dart';
import 'package:provider/provider.dart';

void main() {
  IsolateService.initialize();
  runApp(const MediaStorageApp());
}

class MediaStorageApp extends StatelessWidget {
  const MediaStorageApp({super.key});

  // This widget is the root of your application.
  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [ChangeNotifierProvider(create: (context) => AppState())],
      child: MaterialApp(
        title: 'Media Store App',
        theme: ThemeData(
          useMaterial3: true,
          colorScheme: ColorScheme.fromSeed(
            seedColor: Colors.deepPurple,
            brightness: Brightness.light,
          ),
          brightness: Brightness.light,
        ),
        home: DashboardPage(),
      ),
    );
  }
}
