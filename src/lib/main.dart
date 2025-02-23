import 'package:flutter/material.dart';
import 'package:media_storage/pages/dashboard_page.dart';
import 'package:media_storage/states/app_state.dart';
import 'package:provider/provider.dart';

void main() {
  runApp(const MediaStorageApp());
}

class MediaStorageApp extends StatelessWidget {
  const MediaStorageApp({super.key});

  // This widget is the root of your application.
  @override
  Widget build(BuildContext context) {
    return ChangeNotifierProvider(
      create: (context) => AppState(),
      child: MaterialApp(
        title: 'Media Store App',
        theme: ThemeData(
          useMaterial3: true,
          colorScheme: ColorScheme.fromSeed(seedColor: Colors.deepOrange),
        ),
        home: DashboardPage(),
      ),
    );
  }
}
