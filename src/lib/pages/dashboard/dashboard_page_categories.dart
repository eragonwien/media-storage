import 'package:flutter/material.dart';
import 'package:media_storage/models/ui/dashboard_page_data.dart';

class DashboardPageCategories extends StatelessWidget {
  const DashboardPageCategories({super.key, required this.categories});

  final List<DashboardPageDataCategory> categories;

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
