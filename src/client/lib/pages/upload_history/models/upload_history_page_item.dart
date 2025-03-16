import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';

class UploadHistoryPageItem {
  final int id;
  final String name;
  final double size;
  final UploadHistoryPageItemCategory category;
  final UploadHistoryPageItemMediaFile? mediaFile;

  UploadHistoryPageItem({
    required this.id,
    required this.name,
    required this.size,
    required this.category,
    required this.mediaFile,
  });
}

class UploadHistoryPageItemCategory {
  final String name;
  final CategoryType type;
  final IconData icon;

  UploadHistoryPageItemCategory({
    required this.name,
    required this.type,
    required this.icon,
  });
}

class UploadHistoryPageItemMediaFile {
  final int id;
  final String filename;
  final String contentType;
  final CategoryType categoryType;

  UploadHistoryPageItemMediaFile({
    required this.id,
    required this.filename,
    required this.contentType,
    required this.categoryType,
  });
}
