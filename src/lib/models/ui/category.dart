import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';

class Category {
  final int id;
  final String name;
  final CategoryType type;
  final IconData icon;
  final int itemCount;
  final double size;

  Category({
    required this.id,
    required this.name,
    required this.type,
    required this.icon,
    required this.itemCount,
    required this.size,
  });
}
