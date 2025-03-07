import 'package:flutter/material.dart';
import 'package:media_storage/data/ui/categories.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/models/ui/category.dart';

class CategoryService {
  static Category get(CategoryType categoryType) {
    return switch (categoryType) {
      CategoryType.document => documentsCategory,
      CategoryType.image => imagesCategory,
      CategoryType.audio => musicsCategory,
      CategoryType.video => videosCategory,
      CategoryType.unoccupied => unoccupiedCategory,
      CategoryType.other => throw UnimplementedError(),
      CategoryType.none => throw UnimplementedError(),
    };
  }

  static String getName(CategoryType categoryType) {
    return switch (categoryType) {
      CategoryType.document => 'Documents',
      CategoryType.image => 'Images',
      CategoryType.audio => 'Audio',
      CategoryType.video => 'Videos',
      CategoryType.other => 'Misc',
      CategoryType.unoccupied => 'Unoccupied',
      CategoryType.none => throw UnimplementedError(),
    };
  }

  static IconData getIcon(CategoryType categoryType) {
    return switch (categoryType) {
      CategoryType.document => Icons.description,
      CategoryType.image => Icons.image,
      CategoryType.audio => Icons.music_note,
      CategoryType.video => Icons.movie,
      CategoryType.other => Icons.album,
      CategoryType.unoccupied => Icons.outbond,
      CategoryType.none => throw UnimplementedError(),
    };
  }
}
