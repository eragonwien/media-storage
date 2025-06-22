import 'dart:convert';

import 'package:http/http.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/api/models/initialize_upload_request.dart';
import 'package:media_storage/api/models/initialize_upload_response.dart';
import 'package:media_storage/core/services/crypto_service.dart';
import 'package:media_storage/core/services/logger.dart';

import '../../core/constants.dart';

class UploadRepository {
  static final client = Client();
  static final timeoutDuration = Duration(
    seconds: backendRequestTimeoutSeconds,
  );

  static Future<InitializeUploadResponse> initialize(XFile file) async {
    final request = Request(
      'POST',
      Uri.parse('$server/api/uploads/initialize'),
    );

    request.headers['content-type'] = 'application/json';
    request.headers['X-API-KEY'] = apiKey;

    request.body = jsonEncode(
      InitializeUploadRequest(
        path: file.path,
        hash: await CryptoService.hashFileContent(file),
      ).toMap(),
    );

    logger.i(file.name);
    logger.i(file.path);
    logger.i(file.mimeType);
    logger.i(await CryptoService.hashFileContent(file));

    final response = await client.send(request).timeout(timeoutDuration);
    final content = await response.stream.bytesToString();

    return InitializeUploadResponse.fromMap(
      jsonDecode(content) as Map<String, dynamic>,
    );
  }

  static Future<void> setContent(int uploadId, XFile file) async {
    final request = MultipartRequest(
      'POST',
      Uri.parse('$server/api/uploads/$uploadId/content'),
    );

    request.headers['X-API-KEY'] = apiKey;

    request.files.add(await MultipartFile.fromPath('file', file.path));

    await client.send(request).timeout(timeoutDuration);
  }

  static Future<void> complete(int uploadId) async {
    final request = Request(
      'POST',
      Uri.parse('$server/api/uploads/$uploadId/complete'),
    );

    request.headers['content-type'] = 'application/json';
    request.headers['X-API-KEY'] = apiKey;

    await client.send(request).timeout(timeoutDuration);
  }
}
