import 'dart:convert';

import 'package:http/http.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/configuration.dart';
import 'package:media_storage/models/backend/initialize_upload_request.dart';
import 'package:media_storage/models/backend/upload_response.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/pages/shared/logger.dart';
import 'package:media_storage/pages/shared/services/crypto_service.dart';

class UploadService {
  static final headers = {
    'content-type': 'application/json',
    'X-API-Key': apiKey,
  };

  static Future<void> process(XFile file) async {
    final client = Client();

    try {
      // Initializes a new upload.
      final upload = await initialize(file, client);

      // Upload not required due to duplication.
      if (upload.state == UploadState.duplication) {
        logger.i('Upload ${upload.id} is marked as duplication');
        return;
      }

      // Uploads the content to the server.
      await send(upload, file, client);

      // Completes the upload.
      upload.state = UploadState.completed;
      await update(upload, client);
    } finally {
      client.close();
    }
  }

  static Future<UploadBackendResponse> initialize(
    XFile file,
    Client client,
  ) async {
    final request = Request('POST', Uri.parse('/uploads'));

    request.headers.addAll(headers);
    request.body = jsonEncode(
      InitializeUploadRequest(
        path: file.path,
        hash: await CryptoService.hashFileContent(file),
      ).toMap(),
    );

    // final response = await client.send(request);

    await Future.delayed(Duration(milliseconds: 500));

    return UploadBackendResponse(
      id: 0,
      name: 'TEST_UPLOAD',
      size: 0,
      categoryType: CategoryType.document,
      state: UploadState.initialized,
    );
  }

  static send(UploadBackendResponse upload, XFile file, Client client) async {
    final request = MultipartRequest(
      'POST',
      Uri.parse('/uploads/${upload.id}/content'),
    );

    request.headers.addAll(headers);
    request.files.add(await MultipartFile.fromPath('file', file.path));

    // final response = await client.send(request);

    await Future.delayed(Duration(milliseconds: 500));
  }

  static Future<UploadBackendResponse> update(
    UploadBackendResponse upload,
    Client client,
  ) async {
    final request = Request('PUT', Uri.parse('/uploads/${upload.id}'));

    request.headers.addAll(headers);
    request.body = jsonEncode(upload.toMap());

    // final response = await client.send(request);

    await Future.delayed(Duration(milliseconds: 500));

    return upload;
  }
}
