import 'dart:io';

import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:keep_screen_on/keep_screen_on.dart';
import 'package:media_storage/pages/dashboard/dashboard_page.dart';
import 'package:media_storage/pages/settings/settings_page.dart';
import 'package:media_storage/pages/shared/http_overrides.dart';
import 'package:media_storage/pages/shared/logger.dart';
import 'package:media_storage/pages/shared/routing.dart';
import 'package:media_storage/pages/shared/services/upload_service.dart';
import 'package:provider/provider.dart';

import 'states/bottom_bar_state.dart';

void main() {
  // Avoid errors caused by flutter upgrade.
  WidgetsFlutterBinding.ensureInitialized();

  HttpOverrides.global = AppHttpOverrides();

  runApp(const MediaStorageApp());
}

class MediaStorageApp extends StatefulWidget {
  const MediaStorageApp({super.key});

  @override
  State<MediaStorageApp> createState() => _MediaStorageAppState();
}

class _MediaStorageAppState extends State<MediaStorageApp> {
  // This widget is the root of your application.
  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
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
    return Scaffold(
      appBar: AppBar(actions: [MediaStoreAppBarSettingsButton()]),
      floatingActionButton: MediaStoreAppFloatingActionButton(),
      body: DashboardPage(),
    );
  }
}

class MediaStoreAppBarSettingsButton extends StatelessWidget {
  const MediaStoreAppBarSettingsButton({super.key});

  @override
  Widget build(BuildContext context) {
    return IconButton(
      onPressed: () => Routing.push(context, (context) => SettingsPage()),
      icon: Icon(Icons.settings),
    );
  }
}

class MediaStoreAppFloatingActionButton extends StatelessWidget {
  MediaStoreAppFloatingActionButton({super.key});

  final ImagePicker imagePicker = ImagePicker();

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

              try {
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
                  final success = await UploadService.process(file);
                  state.increment(success: success);
                }

                state.done();

                messenger.showSnackBar(
                  SnackBar(
                    content: Text(
                      '${state.successCount} uploaded, ${state.failCount} error(s)',
                    ),
                  ),
                );
              } catch (e) {
                logger.e('Error occurred on processing upload files', error: e);
                state.fail(e);
                messenger.showSnackBar(
                  SnackBar(content: Text('Error during upload')),
                );
              } finally {
                // Wait a second to display the status.
                await Future.delayed(Duration(seconds: 1));

                state.stop();
                KeepScreenOn.turnOff(withAllowLockWhileScreenOn: true);
              }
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

                if (value.state == UploadProgressState.error) {
                  return Icon(Icons.error);
                }

                return Icon(Icons.add);
              },
            ),
          ),
    );
  }
}
