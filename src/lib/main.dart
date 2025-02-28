import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:keep_screen_on/keep_screen_on.dart';
import 'package:logger/logger.dart';
import 'package:media_storage/pages/dashboard/dashboard_page.dart';
import 'package:media_storage/pages/history/history_page.dart';
import 'package:media_storage/services/upload_service.dart';
import 'package:media_storage/states/app_state.dart';
import 'package:provider/provider.dart';

import 'states/bottom_bar_state.dart';

void main() {
  // Avoid errors caused by flutter upgrade.
  WidgetsFlutterBinding.ensureInitialized();

  runApp(const MediaStorageApp());
}

class MediaStorageApp extends StatefulWidget {
  const MediaStorageApp({super.key});

  @override
  State<MediaStorageApp> createState() => _MediaStorageAppState();
}

class _MediaStorageAppState extends State<MediaStorageApp>
    with WidgetsBindingObserver {
  final logger = Logger(printer: PrettyPrinter());

  // This widget is the root of your application.
  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        ChangeNotifierProvider(create: (context) => AppState()),
        ChangeNotifierProvider(create: (context) => BottomBarState()),
      ],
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
        home: MediaStoreAppHome(),
      ),
    );
  }

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.paused) {
      logger.i('App is in background.');
    } else if (state == AppLifecycleState.resumed) {
      logger.i('App is in foreground.');
    }
  }
}

class MediaStoreAppHome extends StatefulWidget {
  const MediaStoreAppHome({super.key});

  @override
  State<MediaStoreAppHome> createState() => _MediaStoreAppHomeState();
}

class _MediaStoreAppHomeState extends State<MediaStoreAppHome> {
  int pageIndex = 0;

  @override
  Widget build(BuildContext context) {
    var body = switch (pageIndex) {
      0 => DashboardPage(),
      1 => HistoryPage(),
      _ => Container(),
    };

    return Scaffold(
      floatingActionButton: MediaStoreAppFloatingActionButton(),
      floatingActionButtonLocation: FloatingActionButtonLocation.centerDocked,
      bottomNavigationBar: NavigationBar(
        onDestinationSelected: (value) {
          setState(() => pageIndex = value);
        },
        selectedIndex: pageIndex,
        destinations: [
          NavigationDestination(
            icon: Icon(Icons.dashboard_outlined),
            selectedIcon: Icon(Icons.dashboard),
            label: 'Dashboard',
          ),
          NavigationDestination(
            icon: Icon(Icons.history_outlined),
            selectedIcon: Icon(Icons.history),
            label: 'History',
          ),
        ],
      ),
      body: body,
    );
  }
}

class MediaStoreAppFloatingActionButton extends StatelessWidget {
  MediaStoreAppFloatingActionButton({super.key});

  final logger = Logger(printer: PrettyPrinter());
  final ImagePicker imagePicker = ImagePicker();
  final UploadService uploadService = UploadService();

  @override
  Widget build(BuildContext context) {
    return Consumer<BottomBarState>(
      builder:
          (context, value, child) => FloatingActionButton(
            onPressed: () async {
              final state = context.read<BottomBarState>();
              final messenger = ScaffoldMessenger.of(context);

              // Do nothing when there is already a process running.
              if (state.running()) {
                return;
              }

              state.start();
              KeepScreenOn.turnOn(withAllowLockWhileScreenOn: true);

              final files = await imagePicker.pickMultipleMedia();
              state.uploading(files.length);

              if (files.isEmpty) {
                messenger.showSnackBar(
                  SnackBar(content: Text('no media selected')),
                );
                state.stop();
                return;
              }

              // Uploads media to backend.
              for (var file in files) {
                await uploadService.process(file);
                state.increment();
              }

              state.done();

              // Wait a second to display the 100%.
              await Future.delayed(Duration(seconds: 1));

              state.stop();
              KeepScreenOn.turnOff(withAllowLockWhileScreenOn: true);
              messenger.showSnackBar(
                SnackBar(content: Text('${files.length} file(s) uploaded')),
              );
            },
            shape: CircleBorder(),
            child: Consumer<BottomBarState>(
              builder: (context, value, child) {
                if (value.state == UploadProgressState.started) {
                  return CircularProgressIndicator();
                }

                if (value.state == UploadProgressState.uploading) {
                  return Center(
                    child: Text(
                      '${(value.percentage * 100).toStringAsFixed(0)} %',
                    ),
                  );
                }

                if (value.state == UploadProgressState.done) {
                  return Icon(Icons.check);
                }

                return Icon(Icons.add);
              },
            ),
          ),
    );
  }
}
