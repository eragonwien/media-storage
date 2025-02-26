import 'package:image_picker/image_picker.dart';
import 'package:logger/logger.dart';

class DataRepository {
  final logger = Logger();

  addAsync(XFile file) {
    logger.i('Upload of file ${file.name} is stored in the database.');
  }

  setCompletedAsync(XFile file) {
    logger.i('Upload of file ${file.name} is set to completed.');
  }
}
