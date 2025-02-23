import 'package:flutter/material.dart';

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
    return SizedBox(height: 500, child: const Placeholder());
  }
}
