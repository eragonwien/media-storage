class Upload {
  final int id;
  final String name;
  final String path;
  final String extension;

  Upload({
    required this.id,
    required this.name,
    required this.path,
    required this.extension,
  });

  Map<String, Object?> toMap() {
    return {'id': id, 'name': name, 'path': path, 'extension': extension};
  }

  static Upload? fromMap(Map<String, Object?>? map) {
    return map != null
        ? Upload(
          id: map['id'] as int,
          name: map['name'] as String,
          path: map['path'] as String,
          extension: map['extension'] as String,
        )
        : null;
  }
}
