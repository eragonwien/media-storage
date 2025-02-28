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
          (context, value, child) => Visibility(
            visible: value.state == UploadProgressState.stopped,
            child: FloatingActionButton(
              onPressed: () async {
                final state = context.read<BottomBarState>();

                state.start();
                KeepScreenOn.turnOn(withAllowLockWhileScreenOn: true);

                final files = await imagePicker.pickMultipleMedia();
                state.uploading(files.length);

                if (files.isEmpty) {
                  logger.i('No media picked');
                  state.stop();
                  return;
                }

                // Uploads media to backend.
                for (var file in files) {
                  await uploadService.process(file);
                  state.increment();
                }

                // Waits 1 second so that the 100% can be seen.
                await Future.delayed(Duration(seconds: 1));

                state.stop();
                KeepScreenOn.turnOff(withAllowLockWhileScreenOn: true);
              },
              shape: CircleBorder(),
              child: Icon(Icons.add),
            ),
          ),
    );
  }
}
