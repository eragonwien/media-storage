import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/pages/shared/services/category_service.dart';

class CategoryPage extends StatelessWidget {
  const CategoryPage({super.key, required this.categoryType});

  final CategoryType categoryType;

  @override
  Widget build(BuildContext context) {
    final category = CategoryService.get(categoryType);

    return Scaffold(
      appBar: AppBar(
        title: Text(category.name),
        automaticallyImplyLeading: Navigator.canPop(context),
      ),
    );
  }
}
