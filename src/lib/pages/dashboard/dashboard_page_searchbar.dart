import 'package:flutter/material.dart';

class DashboardBodySearchBar extends StatelessWidget {
  final List<String> suggestions = ['Item 1', 'Item 2', 'Item 3', 'Item 4'];

  DashboardBodySearchBar({super.key});

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: SearchAnchor(
        builder:
            (context, controller) => SearchBar(
              controller: controller,
              leading: Icon(Icons.search),
              onTap: () => controller.openView(),
              onChanged: (value) => controller.openView(),
            ),
        suggestionsBuilder:
            (context, controller) => suggestions.map(
              (e) => ListTile(
                title: Text(e),
                onTap: () => controller.closeView(e),
              ),
            ),
      ),
    );
  }
}
