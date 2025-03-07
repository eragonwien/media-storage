import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/models/upload_state.dart';
import 'package:media_storage/pages/shared/services/mapping.dart';

class GetUploadsResponseItem {
  final int id;
  final String guid;
  final String name;
  final double size;
  final UploadState state;
  final GetUploadsResponseItemCategory category;

  GetUploadsResponseItem({
    required this.id,
    required this.guid,
    required this.name,
    required this.size,
    required this.state,
    required this.category,
  });

  static GetUploadsResponseItem fromMap(Map<String, dynamic> map) {
    return GetUploadsResponseItem(
      id: map['id'].toInt(),
      guid: map['guid'].toString(),
      name: map['name'].toString(),
      size: map['size'].toDouble(),
      state: Mapping.toUploadState(map['state']),
      category: GetUploadsResponseItemCategory(
        id: map['category']['id'].toInt(),
        type: Mapping.toCategoryType(map['category']['type']),
      ),
    );
  }
}

class GetUploadsResponseItemCategory {
  final int id;
  final CategoryType type;

  GetUploadsResponseItemCategory({required this.id, required this.type});
}
