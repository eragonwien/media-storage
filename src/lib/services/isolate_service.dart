import 'dart:isolate';

import 'package:flutter/services.dart';
import 'package:logger/logger.dart';
import 'package:media_storage/services/backend_service.dart';
import 'package:media_storage/services/upload_service.dart';

class IsolateService {
  static void initialize() {
    Isolate.spawn(doWork, RootIsolateToken.instance!);
  }
}

Future<void> doWork(RootIsolateToken rootIsolateToken) async {
  // Register the background isolate with the root isolate.
  BackgroundIsolateBinaryMessenger.ensureInitialized(rootIsolateToken);

  final logger = Logger(printer: PrettyPrinter());

  logger.i('Main isolate is started.');

  while (true) {
    final uploadService = UploadService();
    final backendService = BackendService();

    final upload = await uploadService.getPendingUploadAsync();

    if (upload == null) {
      logger.i('No pending upload found.');
      await Future.delayed(Duration(seconds: 10));
      continue;
    }

    logger.i('One pending upload found.');

    logger.i('Upload ${upload.name} is being processed...');
    await backendService.uploadAsync(upload);
    await uploadService.setCompletedAsync(upload);
    logger.i('Upload ${upload.name} is processed successfully.');
  }
}
