import 'dart:math';

import 'package:image_picker/image_picker.dart';
import 'package:logger/logger.dart';
import 'package:path/path.dart';

import '../models/entities/upload.dart';
import 'backend_service.dart';
import 'upload_repository.dart';

class UploadService {
  final logger = Logger();
  final repository = UploadRepository();
  final backendService = BackendService();

  static final random = Random();

  addRange(List<XFile> files) async {
    for (var file in files) {
      final upload = Upload(
        id: 0,
        name: file.name,
        path: file.path,
        extension: extension(file.name),
      );

      await repository.add(upload);
    }
  }

  Future<Upload?> getPending() => repository.getPending();

  remove(Upload upload) => repository.remove(upload);
}
