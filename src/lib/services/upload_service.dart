import 'package:http/http.dart';
import 'package:image_picker/image_picker.dart';
import 'package:logger/logger.dart';
import 'package:media_storage/data/backend/authentication.dart';

class UploadService {
  final logger = Logger(printer: PrettyPrinter());

  process(XFile file) async {
    final request = MultipartRequest('POST', Uri.parse('https://test.com'));
    final headers = {'content-type': 'application/json', 'X-API-Key': apiKey};

    request.headers.addAll(headers);
    request.files.add(await MultipartFile.fromPath('file', file.path));

    await Future.delayed(Duration(seconds: 1));
  }
}
