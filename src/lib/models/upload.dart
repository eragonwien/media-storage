import 'package:flutter/material.dart';
import 'package:media_storage/models/category.dart';

class Upload {
  final int id;
  final String name;
  final double size;
  final UploadCategory category;

  Upload(this.id, this.name, this.size, this.category);
}

class UploadCategory {
  final int id;
  final String name;
  final CategoryType type;
  final IconData icon;

  UploadCategory(this.id, this.name, this.type, this.icon);
}
