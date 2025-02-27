import 'dart:isolate';

import 'package:logger/logger.dart';
import 'package:media_storage/services/backend_service.dart';
import 'package:media_storage/services/upload_service.dart';

class WorkerService {
  final logger = Logger(printer: PrettyPrinter());
  var cancelled = false;

  void startAsync() async {
    cancelled = false;
    await setupUploadWork();
  }

  Future<void> setupUploadWork() async {
    final uploadPort = ReceivePort();
    await Isolate.spawn(doUploadProcessingWork, uploadPort.sendPort);

    uploadPort.listen((message) async {
      if (!cancelled) {
        uploadPort.close();
        logger.i('Upload worker is stopped.');
      }

      await Isolate.spawn(doUploadProcessingWork, uploadPort.sendPort);
    });
  }

  void stop() {
    cancelled = true;
  }
}

Future<void> doUploadProcessingWork(SendPort port) async {
  final logger = Logger(printer: PrettyPrinter());

  logger.i('Upload worker is started.');

  final uploadService = UploadService();
  final backendService = BackendService();

  final upload = await uploadService.getPendingUploadAsync();

  if (upload == null) {
    logger.i('No pending upload found. Pause 10s before looking for new task.');
    await Future.delayed(Duration(seconds: 10));
  } else {
    logger.i('One pending upload found.');

    logger.i('Upload ${upload.name} is being processed...');
    await backendService.uploadAsync(upload);
    await uploadService.setCompletedAsync(upload);
    logger.i('Upload ${upload.name} is processed successfully.');
  }

  port.send('DONE');
}
