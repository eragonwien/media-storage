import 'package:flutter/material.dart';

class UploadPage extends StatelessWidget {
  const UploadPage({super.key, required this.id});

  final int id;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Upload $id'),
        automaticallyImplyLeading: Navigator.canPop(context),
      ),
    );
  }
}
