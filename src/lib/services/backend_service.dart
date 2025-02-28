import 'package:logger/logger.dart';
import 'package:media_storage/data/backend/storage_status.dart';
import 'package:media_storage/data/backend/uploads.dart';
import 'package:media_storage/models/backend/storage_status.dart';
import 'package:media_storage/models/backend/upload_response.dart';
import 'package:media_storage/models/category_type.dart';

import '../models/entities/upload.dart';

class BackendService {
  final logger = Logger();

  Future<UploadBackendResponse> upload(Upload upload) async {
    logger.i('Uploading file ${upload.name} to server...');

    await Future.delayed(Duration(seconds: 3));

    logger.i('File ${upload.name} is uploaded to server successfully.');

    return UploadBackendResponse(
      id: 0,
      name: 'dummy',
      size: 0,
      categoryType: CategoryType.document,
    );
  }

  Future<List<UploadBackendResponse>> list(int limit) async {
    return uploads.take(limit).toList();
  }

  Future<List<StorageStatus>> getStorageStatuses() async {
    return storageStatuses.toList();
  }
}
