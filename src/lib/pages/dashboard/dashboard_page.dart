import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_categories.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_recent_uploads.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_searchbar.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_storage_status.dart';
import 'package:media_storage/pages/settings_page.dart';
import 'package:media_storage/states/app_state.dart';
import 'package:provider/provider.dart';

class DashboardPage extends StatefulWidget {
  const DashboardPage({super.key});

  @override
  State<DashboardPage> createState() => _DashboardPageState();
}

class _DashboardPageState extends State<DashboardPage> {
  final ImagePicker imagePicker = ImagePicker();

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('My Files'),
        automaticallyImplyLeading: false,
        actions: [DashboardPageSettingsButton()],
      ),
      body: DashboardPageBody(),
      floatingActionButton: FloatingActionButton(
        onPressed: () async => await pickMediaAsync(),
        shape: CircleBorder(),
        child: Icon(Icons.add),
      ),
    );
  }

  Future pickMediaAsync() async {
    var appState = context.read<AppState>();

    appState.setLoading(true);
    final files = await imagePicker.pickMultipleMedia();
    appState.setLoading(false);

    for (var element in files) {
      print(
        'Found ${files.indexOf(element)} - ${element.name} - ${element.path} - ${element.hashCode}',
      );
    }
  }
}

class DashboardPageBody extends StatelessWidget {
  const DashboardPageBody({super.key});

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      child: Padding(
        padding: const EdgeInsets.all(8.0),
        child: Column(
          spacing: 8.0,
          children: [
            DashboardBodySearchBar(),
            DashboardPageStorageStatus(),
            DashboardPageRecentUploadsTitle(),
            DashboardPageRecentUploadsBody(),
            DashboardPageCategoriesTitle(),
            DashboardPageCategoriesBody(),
          ],
        ),
      ),
    );
  }
}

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
