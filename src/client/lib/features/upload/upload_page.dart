import 'dart:async';

import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:media_storage/api/models/upload_state.dart';
import 'package:media_storage/features/upload/upload_repository.dart';

import '../../core/services/logger.dart';

class UploadPage extends StatelessWidget {
  const UploadPage({super.key});

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(24.0),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.center,
        children: [
          const SizedBox(height: 40),
          Icon(Icons.upload_file, size: 100, color: Colors.indigo.shade300),
          const SizedBox(height: 24),
          const Text(
            'Start a New Upload',
            style: TextStyle(
              fontSize: 24,
              fontWeight: FontWeight.bold,
              color: Color(0xFF374151),
            ),
          ),
          const SizedBox(height: 16),
          const Text(
            'Select images or videos from your device to upload to the cloud. You can upload multiple files at once.',
            textAlign: TextAlign.center,
            style: TextStyle(fontSize: 16, color: Color(0xFF4B5563)),
          ),
          const SizedBox(height: 40),
          ElevatedButton.icon(
            onPressed: () async {
              final files = await ImagePicker().pickMultipleMedia();

              for (var file in files) {
                try {
                  final upload = await UploadRepository.initialize(file);

                  if (upload.state == UploadState.duplication) {
                    logger.i('Upload ${upload.id} is marked as duplication');
                    continue;
                  }

                  await UploadRepository.setContent(upload.id, file);
                  await UploadRepository.complete(upload.id);

                  logger.i('Upload ${upload.id} is uploaded successfully');
                } on TimeoutException {
                  logger.e('Timeout on processing file ${file.name}');
                } catch (exception) {
                  logger.e(
                    'Error occurred on processing file ${file.name}',
                    error: exception,
                  );
                }
              }
            },
            icon: const Icon(
              Icons.add_a_photo_outlined,
              size: 28,
              color: Colors.white,
            ),
            label: const Padding(
              padding: EdgeInsets.symmetric(vertical: 12.0),
              child: Text(
                'Select Photos or Videos',
                style: TextStyle(fontSize: 18, fontWeight: FontWeight.w600),
              ),
            ),
            style: ElevatedButton.styleFrom(
              backgroundColor: Colors.indigo,
              foregroundColor: Colors.white,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(12.0),
              ),
              minimumSize: const Size(double.infinity, 50), // Full width button
              elevation: 5,
            ),
          ),
          const SizedBox(height: 20),
          OutlinedButton.icon(
            onPressed: () {
              // TODO: Implement camera access logic here
              ScaffoldMessenger.of(context).showSnackBar(
                const SnackBar(
                  content: Text('Camera access not implemented yet!'),
                ),
              );
            },
            icon: const Icon(
              Icons.camera_alt_outlined,
              size: 28,
              color: Colors.indigo,
            ),
            label: const Padding(
              padding: EdgeInsets.symmetric(vertical: 12.0),
              child: Text(
                'Take a New Photo/Video',
                style: TextStyle(
                  fontSize: 18,
                  fontWeight: FontWeight.w600,
                  color: Colors.indigo,
                ),
              ),
            ),
            style: OutlinedButton.styleFrom(
              side: const BorderSide(color: Colors.indigo, width: 2),
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(12.0),
              ),
              minimumSize: const Size(double.infinity, 50),
              elevation: 0,
            ),
          ),
          const SizedBox(height: 40),
          const Text(
            'Uploaded files will appear in "My Files" tab.',
            style: TextStyle(fontSize: 14, color: Colors.grey),
          ),
        ],
      ),
    );
  }
}
