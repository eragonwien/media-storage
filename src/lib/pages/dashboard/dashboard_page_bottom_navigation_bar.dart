import 'package:flutter/material.dart';
import 'package:media_storage/states/bottom_bar_state.dart';
import 'package:provider/provider.dart';

class DashboardPageBottomNavigationBar extends StatelessWidget {
  const DashboardPageBottomNavigationBar({super.key});

  @override
  Widget build(BuildContext context) {
    return Consumer<BottomBarState>(
      builder: (context, value, child) {
        // Show an indeterminate progress bar during the images picking.
        if (value.state == UploadProgressState.started) {
          return BottomAppBar(
            shape: const CircularNotchedRectangle(),
            child: SizedBox(
              height: 120.0,
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                spacing: 5.0,
                children: [Text('Loading media...'), LinearProgressIndicator()],
              ),
            ),
          );
        }

        // Show the progress of the upload.
        return Visibility(
          visible: value.state == UploadProgressState.uploading,
          child: BottomAppBar(
            shape: const CircularNotchedRectangle(),
            child: SizedBox(
              height: 120.0,
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                spacing: 5.0,
                children: [
                  Text(
                    '${value.progressed}/${value.total} (${(value.percentage * 100).toStringAsFixed(2)}%)',
                  ),
                  LinearProgressIndicator(value: value.percentage),
                ],
              ),
            ),
          ),
        );
      },
    );
  }
}
