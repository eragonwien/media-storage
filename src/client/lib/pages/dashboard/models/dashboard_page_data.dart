import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';

class DashboardPageData {
  final List<DashboardPageCategory> categories;
  final Map<String, double> storageChartMap;
  final List<DashboardPageUpload> recentUploads;

  DashboardPageData({
    required this.categories,
    required this.storageChartMap,
    required this.recentUploads,
  });
}

class DashboardPageCategory {
  final String name;
  final CategoryType type;
  final IconData icon;
  final Color color;
  final int fileCount;
  final double size;

  DashboardPageCategory({
    required this.name,
    required this.type,
    required this.icon,
    required this.color,
    required this.fileCount,
    required this.size,
  });
}

class DashboardPageUpload {
  final int id;
  final String name;
  final double size;
  final DashboardPageUploadCategory category;

  DashboardPageUpload({
    required this.id,
    required this.name,
    required this.size,
    required this.category,
  });
}

class DashboardPageUploadCategory {
  final String name;
  final IconData icon;

  DashboardPageUploadCategory({required this.name, required this.icon});
}
