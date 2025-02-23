import 'package:flutter/material.dart';
import 'package:media_storage/data/categories.dart';

class DashboardPageCategories extends StatelessWidget {
  const DashboardPageCategories({super.key});

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [DashboardPageCategoriesTitle(), DashboardPageCategoriesBody()],
    );
  }
}

class DashboardPageCategoriesTitle extends StatelessWidget {
  const DashboardPageCategoriesTitle({super.key});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final textTheme = theme.textTheme;

    return Padding(
      padding: const EdgeInsets.all(8.0),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [Text('Categories', style: textTheme.headlineMedium)],
      ),
    );
  }
}

class DashboardPageCategoriesBody extends StatelessWidget {
  const DashboardPageCategoriesBody({super.key});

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
      itemCount: Categories.length, // Number of items
      itemBuilder: (context, index) {
        var category = Categories.elementAt(index);
        var theme = Theme.of(context);

        return Card(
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
                  Text('${category.itemCount} items - ${category.size} MB'),
                ],
              ),
            ],
          ),
        );
      },
    );
  }
}
