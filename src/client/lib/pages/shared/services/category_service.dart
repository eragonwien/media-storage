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
      CategoryType.none => throw UnimplementedError(),
      CategoryType.other => throw UnimplementedError(),
    };
  }
}
