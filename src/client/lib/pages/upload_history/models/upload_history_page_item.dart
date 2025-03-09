import 'package:flutter/material.dart';

class UploadHistoryPageItem {
  final int id;
  final String name;
  final double size;
  final UploadHistoryPageItemCategory category;

  UploadHistoryPageItem({
    required this.id,
    required this.name,
    required this.size,
    required this.category,
  });
}

class UploadHistoryPageItemCategory {
  final String name;
  final IconData icon;

  UploadHistoryPageItemCategory({required this.name, required this.icon});
}
