import 'package:media_storage/models/category_type.dart';

class UploadBackendResponse {
  final int id;
  final String name;
  final double size;
  final CategoryType categoryType;

  UploadBackendResponse({
    required this.id,
    required this.name,
    required this.size,
    required this.categoryType,
  });
}
