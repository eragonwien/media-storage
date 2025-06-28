import 'package:flutter/material.dart';
import 'package:media_storage/core/services/logger.dart';
import 'package:media_storage/features/settings/server/edit_server_page.dart';
import 'package:shared_preferences/shared_preferences.dart';

class ServerPage extends StatefulWidget {
  const ServerPage({super.key});

  @override
  State<ServerPage> createState() => _ServerPageState(); // Renamed state class
}

class _ServerPageState extends State<ServerPage> {
  String _currentBaseUrl = 'https://api.example.com';

  @override
  void initState() {
    super.initState();
    logger.i('LOAD');
    _loadBaseUrl(); // Load the base URL when the page initializes
  }

  Future<void> _loadBaseUrl() async {
    final prefs = await SharedPreferences.getInstance();
    final savedUrl = prefs.getString('baseUrl');

    setState(() => _currentBaseUrl = savedUrl ?? _currentBaseUrl);
  }

  // A method to save the new base URL to persistence
  Future<void> _saveBaseUrl(String newUrl) async {
    if (newUrl.trim().isNotEmpty) {
      setState(() {
        _currentBaseUrl = newUrl.trim();
      });

      final prefs = await SharedPreferences.getInstance();
      await prefs.setString('baseUrl', newUrl.trim());
    }
  }

  // Navigate to the edit page and wait for a result
  void _navigateToEditPage() async {
    final String? result = await Navigator.push(
      context,
      MaterialPageRoute(
        builder: (context) => EditServerPage(url: _currentBaseUrl),
      ),
    ).then((value) {
      setState(() {});
      return value;
    });

    // If a non-null result (the new URL) is returned, save it
    if (result != null) {
      await _saveBaseUrl(result);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Server'),
        backgroundColor: Colors.white,
        foregroundColor: const Color(0xFF374151),
        elevation: 0,
      ),
      body: ListView(
        padding: const EdgeInsets.all(16.0),
        children: [
          // Base URL Setting
          ListTile(
            title: const Text('API URL'),
            subtitle: Text(
              _currentBaseUrl,
              style: const TextStyle(color: Colors.grey),
            ),
            onTap: _navigateToEditPage, // Navigate on tap
          ),
          const Divider(), // Separator
          ListTile(
            title: const Text('App Version'),
            subtitle: const Text('1.0.0'),
            onTap: () {
              // Handle tap, maybe show app info
            },
          ),
          const Divider(),
        ],
      ),
    );
  }
}
