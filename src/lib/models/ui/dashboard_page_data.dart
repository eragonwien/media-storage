import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/models/ui/category.dart';

class DashboardPageData {
  final Map<String, double> storagePercentageMap;
  final List<DashboardPageDataCategory> categories;

  DashboardPageData({
    required this.storagePercentageMap,
    required this.categories,
  });
}

class DashboardPageDataCategory {
  final String name;
  final CategoryType type;
  final IconData icon;
  final int itemCount;
  final double size;

  DashboardPageDataCategory({
    required this.name,
    required this.type,
    required this.icon,
    required this.itemCount,
    required this.size,
  });

  static DashboardPageDataCategory from(Category category) {
    return DashboardPageDataCategory(
      name: category.name,
      type: category.type,
      icon: category.icon,
      itemCount: category.itemCount,
      size: category.size,
    );
  }
}
