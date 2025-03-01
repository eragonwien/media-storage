import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';

class DashboardPageData {
  final List<DashboardPageCategory> categories;
  final Map<String, double> storageChartMap;

  DashboardPageData({required this.categories, required this.storageChartMap});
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
