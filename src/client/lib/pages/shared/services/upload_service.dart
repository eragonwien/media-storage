import 'dart:async';

import 'package:http/http.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/models/upload_state.dart';
import 'package:media_storage/pages/shared/logger.dart';
import 'package:media_storage/pages/shared/services/backend_service.dart';

class UploadService {
  static final timeoutDuration = Duration(seconds: 2);
  static Future<bool> process(XFile file) async {
    final client = Client();

    try {
      // Initializes a new upload.
      final upload = await BackendService.initializeUpload(file, client);

      // Upload not required due to duplication.
      if (upload.state == UploadState.duplication) {
        logger.i('Upload ${upload.id} is marked as duplication');
        return true;
      }

      await BackendService.setUploadContent(upload.id, file, client);
      await BackendService.completeUpload(upload.id, client);

      return true;
    } on TimeoutException {
      logger.e('Timeout on processing file ${file.name}');
    } catch (exception) {
      logger.e(
        'Error occurred on processing file ${file.name}',
        error: exception,
      );
    } finally {
      client.close();
    }
    return false;
  }
}
