import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/main.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_categories.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_recent_uploads.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_searchbar.dart';
import 'package:media_storage/pages/dashboard/dashboard_page_storage_status.dart';
import 'package:media_storage/pages/settings_page.dart';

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
    var navigator = Navigator.of(context);

    showDialog(
      context: context,
      builder:
          (context) => AlertDialog(
            title: Text('Your media are being processed'),
            content: LinearProgressIndicator(),
            actions: <Widget>[
              TextButton(
                child: const Text('Cancel'),
                onPressed: () => navigator.pop(),
              ),
            ],
          ),
    );

    final files = await imagePicker.pickMultipleMedia();

    for (var element in files) {
      logger.i(
        'Found ${files.indexOf(element)} - ${element.name} - ${element.path} - ${element.hashCode}',
      );
    }

    navigator.pop();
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
