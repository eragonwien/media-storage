import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';

class DashboardPageData {
  final List<DashboardPageCategory> categories;
  final List<DashboardPageUpload> recentUploads;

  DashboardPageData({required this.categories, required this.recentUploads});
}

class DashboardPageCategory {
  final String name;
  final CategoryType type;
  final IconData icon;
  final int fileCount;
  final double size;

  DashboardPageCategory({
    required this.name,
    required this.type,
    required this.icon,
    required this.fileCount,
    required this.size,
  });
}

class DashboardPageUpload {
  final int id;
  final String name;
  final double size;
  final DashboardPageUploadCategory category;
  final DashboardPageUploadMediaFile mediaFile;

  DashboardPageUpload({
    required this.id,
    required this.name,
    required this.size,
    required this.category,
    required this.mediaFile,
  });
}

class DashboardPageUploadCategory {
  final String name;
  final IconData icon;
  final CategoryType type;

  DashboardPageUploadCategory({
    required this.name,
    required this.icon,
    required this.type,
  });
}

class DashboardPageUploadMediaFile {
  final int id;
  final String fileName;
  final String contentType;

  DashboardPageUploadMediaFile({
    required this.id,
    required this.fileName,
    required this.contentType,
  });
}
