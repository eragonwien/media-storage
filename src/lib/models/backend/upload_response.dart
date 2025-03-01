import 'package:media_storage/models/category_type.dart';

class UploadBackendResponse {
  final int id;
  final String name;
  final double size;
  final CategoryType categoryType;
  UploadState state;

  UploadBackendResponse({
    required this.id,
    required this.name,
    required this.size,
    required this.categoryType,
    required this.state,
  });

  Map<String, String> toMap() => {
    'id': '$id',
    'name': name,
    'size': '$size',
    'categoryType': '$categoryType',
    'state': '$state',
  };

  static UploadBackendResponse fromMap(Map<String, String> value) =>
      UploadBackendResponse(
        id: value['id'] as int,
        name: value['name'] as String,
        size: value['size'] as double,
        categoryType: value['categoryType'] as CategoryType,
        state: value['state'] as UploadState,
      );
}

enum UploadState { initialized, pending, completed, duplication }
