import 'package:flutter/material.dart';

class Category {
  final int id;
  final String name;
  final CategoryType type;
  final IconData icon;
  final int itemCount;
  final double size;

  Category(this.id, this.name, this.type, this.icon, this.itemCount, this.size);
}

enum CategoryType { document, image, music, video, other }
