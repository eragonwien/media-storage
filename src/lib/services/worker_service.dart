import 'dart:isolate';

import 'package:logger/logger.dart';
import 'package:media_storage/services/backend_service.dart';
import 'package:media_storage/services/upload_service.dart';

class WorkerService {
  final logger = Logger(printer: PrettyPrinter());
  var cancelled = false;

  void start() async {
    cancelled = false;
    await setupUploadWork();
  }

  Future<void> setupUploadWork() async {
    final uploadPort = ReceivePort();
    await Isolate.spawn(doUploadWork, uploadPort.sendPort);

    uploadPort.listen((message) async {
      if (!cancelled) {
        uploadPort.close();
        logger.i('Upload worker is stopped.');
      }

      await Isolate.spawn(doUploadWork, uploadPort.sendPort);
    });
  }

  void stop() {
    cancelled = true;
  }
}

Future<void> doUploadWork(SendPort port) async {
  final logger = Logger(printer: PrettyPrinter());

  logger.i('Upload worker is started.');

  final uploadService = UploadService();
  final backendService = BackendService();

  final upload = await uploadService.getPending();

  if (upload == null) {
    logger.i('No pending upload found. Pause 10s before looking for new task.');
    await Future.delayed(Duration(seconds: 10));
  } else {
    logger.i('One pending upload found.');

    logger.i('Upload ${upload.path} is being processed...');
    await backendService.upload(upload);
    await uploadService.remove(upload);
    logger.i('Upload ${upload.path} is processed successfully.');
  }

  port.send('DONE');
}
