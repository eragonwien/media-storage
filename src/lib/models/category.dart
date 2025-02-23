import 'package:flutter/material.dart';

class Category {
  final int id;
  final String name;
  final IconData icon;
  final int itemCount;
  final double size;

  Category(this.id, this.name, this.icon, this.itemCount, this.size);
}
