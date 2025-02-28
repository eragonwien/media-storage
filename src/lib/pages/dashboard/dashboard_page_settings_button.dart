import 'package:flutter/material.dart';
import 'package:media_storage/pages/settings_page.dart';

class DashboardPageSettingsButton extends StatelessWidget {
  const DashboardPageSettingsButton({super.key});

  @override
  Widget build(BuildContext context) {
    return IconButton(
      onPressed: () {
        Navigator.push(
          context,
          MaterialPageRoute(builder: (context) => SettingsPage()),
        );
      },
      icon: Icon(Icons.settings),
    );
  }
}
