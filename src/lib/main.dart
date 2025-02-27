import 'package:flutter/material.dart';
import 'package:logger/logger.dart';
import 'package:media_storage/pages/dashboard/dashboard_page.dart';
import 'package:media_storage/services/database.dart';
import 'package:media_storage/services/worker_service.dart';
import 'package:media_storage/states/app_state.dart';
import 'package:provider/provider.dart';

void main() {
  // Avoid errors caused by flutter upgrade.
  WidgetsFlutterBinding.ensureInitialized();

  // Connect to database
  DatabaseConnector.connect();

  runApp(const MediaStorageApp());
}

class MediaStorageApp extends StatefulWidget {
  const MediaStorageApp({super.key});

  @override
  State<MediaStorageApp> createState() => _MediaStorageAppState();
}

class _MediaStorageAppState extends State<MediaStorageApp>
    with WidgetsBindingObserver {
  final workerService = WorkerService();
  final logger = Logger(printer: PrettyPrinter());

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

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    workerService.start();
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    workerService.stop();
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.paused) {
      logger.i('App is in background.');
      workerService.stop();
    } else if (state == AppLifecycleState.resumed) {
      logger.i('App is in foreground.');
      workerService.start();
    }
  }
}
