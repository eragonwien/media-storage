import 'package:flutter/material.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/pages/category/category_page.dart';
import 'package:media_storage/pages/dashboard/models/dashboard_page_data.dart';
import 'package:media_storage/pages/shared/extensions.dart';
import 'package:media_storage/pages/shared/routing.dart';

class DashboardPageCategories extends StatelessWidget {
  const DashboardPageCategories({super.key, required this.categories});

  final List<DashboardPageCategory> categories;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        DashboardPageCategoriesTitle(),
        DashboardPageCategoriesBody(
          categories: categories.where(
            (e) => e.type != CategoryType.unoccupied,
          ),
        ),
      ],
    );
  }
}

class DashboardPageCategoriesTitle extends StatelessWidget {
  const DashboardPageCategoriesTitle({super.key});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final textTheme = theme.textTheme;

    return Row(
      children: [
        Padding(
          padding: const EdgeInsets.all(8.0),
          child: Text('Categories', style: textTheme.headlineMedium),
        ),
      ],
    );
  }
}

class DashboardPageCategoriesBody extends StatelessWidget {
  const DashboardPageCategoriesBody({super.key, required this.categories});

  final Iterable<DashboardPageCategory> categories;

  @override
  Widget build(BuildContext context) {
    return GridView.builder(
      shrinkWrap: true, // Takes only the required space
      physics: NeverScrollableScrollPhysics(), // Disables scrolling
      gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
        crossAxisCount: 2, // Number of columns
        crossAxisSpacing: 8, // Spacing between columns
        mainAxisSpacing: 8, // Spacing between rows
      ),
      itemCount: categories.length, // Number of items
      itemBuilder: (context, index) {
        var category = categories.elementAt(index);

        return GestureDetector(
          onTap:
              () => Routing.push(
                context,
                (context) => CategoryPage(categoryType: category.type),
              ),
          child: Card(
            child: Row(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                Column(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    SizedBox(
                      height: 50,
                      width: 50,
                      child: FittedBox(
                        fit: BoxFit.cover,
                        child: Icon(category.icon),
                      ),
                    ),
                    Text(category.name),
                    Text(category.size.toDisplaySize()),
                  ],
                ),
              ],
            ),
          ),
        );
      },
    );
  }
}
