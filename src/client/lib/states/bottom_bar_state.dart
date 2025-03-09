import 'package:flutter/material.dart';

class BottomBarState extends ChangeNotifier {
  var total = 0;
  var progressed = 0;
  var percentage = 0.0;
  var successCount = 0;
  var failCount = 0;
  Object? error;
  var state = UploadProgressState.stopped;

  double getPercentage() => total > 0 ? progressed.toDouble() / total : 0;

  start() {
    total = 0;
    progressed = 0;
    percentage = 0.0;
    successCount = 0;
    failCount = 0;
    error = null;
    state = UploadProgressState.started;
    notifyListeners();
  }

  uploading(int total) {
    this.total = total;
    percentage = getPercentage();
    state = UploadProgressState.uploading;
    notifyListeners();
  }

  increment({required bool success}) {
    progressed += 1;
    successCount = success ? successCount + 1 : successCount;
    failCount = !success ? failCount + 1 : failCount;
    percentage = getPercentage();
    state = UploadProgressState.uploading;
    notifyListeners();
  }

  done() {
    state = UploadProgressState.done;
    notifyListeners();
  }

  fail(Object value) {
    state = UploadProgressState.error;
    error = value;
    notifyListeners();
  }

  stop() {
    state = UploadProgressState.stopped;
    notifyListeners();
  }

  bool running() => state != UploadProgressState.stopped;
}

enum UploadProgressState { started, uploading, done, error, stopped }
