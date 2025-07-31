class InitializeUploadRequest {
  final String path;
  final String hash;

  InitializeUploadRequest({required this.path, required this.hash});

  Map<String, String> toMap() => {'path': path, 'hash': hash};
}
