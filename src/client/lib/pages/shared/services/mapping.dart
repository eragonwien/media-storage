import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/models/upload_state.dart';

class Mapping {
  static CategoryType toCategoryType(dynamic value) =>
      CategoryType.values.byName(value.toString().toLowerCase());

  static UploadState toUploadState(dynamic value) =>
      UploadState.values.byName(value.toString().toLowerCase());
}
