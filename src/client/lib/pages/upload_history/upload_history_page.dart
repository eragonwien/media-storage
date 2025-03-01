import 'package:flutter/material.dart';

class UploadHistoryPage extends StatelessWidget {
  const UploadHistoryPage({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Upload history'),
        automaticallyImplyLeading: Navigator.canPop(context),
      ),
    );
  }
}
