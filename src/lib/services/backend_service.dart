import 'package:image_picker/image_picker.dart';
import 'package:logger/logger.dart';

class BackendService {
  final logger = Logger();

  uploadAsync(XFile file) async {
    logger.i('Uploading file ${file.name} to server...');

    await Future.delayed(Duration(seconds: 3));

    logger.i('File ${file.name} is uploaded to server successfully.');
  }
}
