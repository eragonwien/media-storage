import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:keep_screen_on/keep_screen_on.dart';
import 'package:logger/logger.dart';
import 'package:media_storage/services/upload_service.dart';
import 'package:media_storage/states/bottom_bar_state.dart';
import 'package:provider/provider.dart';

class DashboardPageFloatingActionButton extends StatelessWidget {
  DashboardPageFloatingActionButton({super.key});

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
