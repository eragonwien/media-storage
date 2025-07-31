import 'package:flutter/material.dart';

class EditServerPage extends StatefulWidget {
  final String url;

  const EditServerPage({super.key, required this.url});

  @override
  State<EditServerPage> createState() => _EditServerPageState();
}

class _EditServerPageState extends State<EditServerPage> {
  final TextEditingController _baseUrlController = TextEditingController();

  @override
  void initState() {
    super.initState();
    // Set the initial text field value to the URL passed from the previous page
    _baseUrlController.text = widget.url;
  }

  @override
  void dispose() {
    _baseUrlController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, result) {
        if (didPop) {
          return;
        }

        Navigator.pop(context, _baseUrlController.text);
      },
      child: Scaffold(
        appBar: AppBar(
          title: const Text('Edit server'),
          backgroundColor: Colors.white,
          foregroundColor: const Color(0xFF374151),
          elevation: 0,
        ),
        body: Padding(
          padding: const EdgeInsets.all(16.0),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const SizedBox(height: 10.0),
              TextField(
                controller: _baseUrlController,
                decoration: InputDecoration(
                  labelText: 'API URL',
                  hintText: 'e.g., https://api.yourdomain.com',
                  suffixIcon: IconButton(
                    icon: const Icon(Icons.clear),
                    onPressed: () {
                      _baseUrlController.clear();
                    },
                  ),
                ),
                keyboardType: TextInputType.url,
                textInputAction: TextInputAction.done,
              ),
            ],
          ),
        ),
      ),
    );
  }
}
