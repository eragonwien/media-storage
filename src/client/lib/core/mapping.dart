import 'dart:convert';

import 'package:media_storage/api/models/category_type.dart';
import 'package:media_storage/api/models/get_uploads_response.dart';
import 'package:media_storage/api/models/storage_usage_response.dart';
import 'package:media_storage/api/models/upload_state.dart';

class Mapping {
  static CategoryType toCategoryType(dynamic value) =>
      CategoryType.values.byName(value.toString().toLowerCase());

  static UploadState toUploadState(dynamic value) =>
      UploadState.values.byName(value.toString().toLowerCase());

  // static List<GetCategoriesResponseItem> toGetCategoriesResponseItems(
  //   String content,
  // ) {
  //   return (jsonDecode(content) as List<dynamic>)
  //       .cast<Map<String, dynamic>>()
  //       .map((e) => GetCategoriesResponseItem.fromMap(e))
  //       .toList();
  // }

  static List<GetUploadsResponseItem> toGetUploadResponseItem(String content) {
    return (jsonDecode(content) as List<dynamic>)
        .cast<Map<String, dynamic>>()
        .map((e) => GetUploadsResponseItem.fromMap(e))
        .toList();
  }

  static GetStorageUsageResponse toGetStorageUsageResponse(String content) =>
      GetStorageUsageResponse.fromMap(
        jsonDecode(content) as Map<String, dynamic>,
      );
}
