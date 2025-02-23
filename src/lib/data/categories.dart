import 'package:flutter/material.dart';
import 'package:media_storage/models/category.dart';

final documentsCategory = Category(1, 'Documents', Icons.description, 156, 1.6);
final musicsCategory = Category(2, 'Musics', Icons.music_note, 156, 4.6);
final videosCategory = Category(3, 'Videos', Icons.movie, 156, 15.9);
final imagesCategory = Category(4, 'Images', Icons.image, 156, 3.2);
final othersCategory = Category(5, 'Others', Icons.folder, 156, 1.2);

final categories = <Category>[
  documentsCategory,
  musicsCategory,
  videosCategory,
  imagesCategory,
  othersCategory,
];
