import 'package:flutter/material.dart';

class BottomBarState extends ChangeNotifier {
  var total = 0;
  var progressed = 0;
  var percentage = 0.0;
  var state = UploadProgressState.stopped;

  double getPercentage() => total > 0 ? progressed.toDouble() / total : 0;

  start() {
    total = 0;
    progressed = 0;
    percentage = 0.0;
    state = UploadProgressState.started;
    notifyListeners();
  }

  uploading(int total) {
    this.total = total;
    percentage = getPercentage();
    state = UploadProgressState.uploading;
    notifyListeners();
  }

  increment() {
    progressed += 1;
    percentage = getPercentage();
    state = UploadProgressState.uploading;
    notifyListeners();
  }

  done() {
    state = UploadProgressState.done;
    notifyListeners();
  }

  stop() {
    state = UploadProgressState.stopped;
    notifyListeners();
  }

  bool running() => state != UploadProgressState.stopped;
}

enum UploadProgressState { started, uploading, done, stopped }
