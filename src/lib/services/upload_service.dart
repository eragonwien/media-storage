import 'dart:math';

import 'package:image_picker/image_picker.dart';
import 'package:logger/logger.dart';

import 'backend_service.dart';
import 'data_repository.dart';

class UploadService {
  final logger = Logger();
  final repository = DataRepository();
  final backendService = BackendService();

  static final random = Random();

  addRangeAsync(List<XFile> files) async {
    for (var file in files) {
      await repository.addAsync(file);
    }
  }

  Future<XFile?> getPendingUploadAsync() async {
    return random.nextBool() ? XFile('PATH', name: 'NAME') : null;
  }

  setCompletedAsync(XFile upload) async {
    await repository.setCompletedAsync(upload);
  }
}
