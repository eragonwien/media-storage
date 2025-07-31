import 'package:media_storage/api/models/category_type.dart';
import 'package:media_storage/api/models/upload_state.dart';
import 'package:media_storage/core/mapping.dart';

class GetUploadsResponseItem {
  final int id;
  final String guid;
  final String name;
  final double size;
  final UploadState state;
  final GetUploadsResponseItemCategory category;
  final GetUploadsResponseItemMediaFile? mediaFile;
  String? image;

  GetUploadsResponseItem({
    required this.id,
    required this.guid,
    required this.name,
    required this.size,
    required this.state,
    required this.category,
    required this.mediaFile,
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
      mediaFile:
          map['mediaFile'] != null
              ? GetUploadsResponseItemMediaFile(
                id: map['mediaFile']['id'].toInt(),
                filename: map['mediaFile']['fileName'].toString(),
                contentType: map['mediaFile']['contentType'].toString(),
              )
              : null,
    );
  }
}

class GetUploadsResponseItemCategory {
  final int id;
  final CategoryType type;

  GetUploadsResponseItemCategory({required this.id, required this.type});
}

class GetUploadsResponseItemMediaFile {
  final int id;
  final String filename;
  final String contentType;

  GetUploadsResponseItemMediaFile({
    required this.id,
    required this.filename,
    required this.contentType,
  });
}
