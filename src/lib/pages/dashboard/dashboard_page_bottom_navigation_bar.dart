import 'package:flutter/material.dart';

class DashboardPageBottomNavigationBar extends StatelessWidget {
  const DashboardPageBottomNavigationBar({super.key});

  @override
  Widget build(BuildContext context) {
    return NavigationBar(
      destinations: [
        NavigationDestination(icon: Icon(Icons.dashboard), label: 'Dashboard'),
        NavigationDestination(icon: Icon(Icons.history), label: 'History'),
      ],
    );
  }
}
