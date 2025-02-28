import 'package:flutter/material.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_settings_button.dart';

class DashboardPageAppBar extends StatelessWidget {
  const DashboardPageAppBar({super.key});

  @override
  Widget build(BuildContext context) {
    return AppBar(
      title: Text('My Files'),
      automaticallyImplyLeading: false,
      actions: [DashboardPageSettingsButton()],
    );
  }
}
