import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/models/upload_state.dart';
import 'package:media_storage/pages/shared/services/mapping.dart';

class InitializeUploadResponse {
  final int id;
  final String guid;
  final String name;
  final double size;
  final UploadState state;
  final InitializeUploadResponseCategory category;

  InitializeUploadResponse({
    required this.id,
    required this.guid,
    required this.name,
    required this.size,
    required this.state,
    required this.category,
  });

  static fromMap(Map<String, dynamic> map) {
    return InitializeUploadResponse(
      id: map['id'].toInt(),
      guid: map['guid'],
      name: map['name'],
      size: map['size'].toDouble(),
      state: Mapping.toUploadState(map['state']),
      category: InitializeUploadResponseCategory(
        id: map['category']['id'].toInt(),
        type: Mapping.toCategoryType(map['category']['type']),
      ),
    );
  }
}

class InitializeUploadResponseCategory {
  final int id;
  final CategoryType type;

  InitializeUploadResponseCategory({required this.id, required this.type});
}
