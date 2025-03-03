import 'package:media_storage/models/backend/upload_response.dart';
import 'package:media_storage/models/category_type.dart';
import 'package:media_storage/models/upload_state.dart';

final uploads = <UploadBackendResponse>[
  UploadBackendResponse(
    id: 1,
    name: 'document_1.xls',
    size: 123,
    categoryType: CategoryType.document,
    state: UploadState.completed,
  ),
  UploadBackendResponse(
    id: 2,
    name: 'document_2.xls',
    size: 123,
    categoryType: CategoryType.document,
    state: UploadState.completed,
  ),
  UploadBackendResponse(
    id: 3,
    name: 'document_3.xls',
    size: 123,
    categoryType: CategoryType.document,
    state: UploadState.completed,
  ),
  UploadBackendResponse(
    id: 4,
    name: 'image_4.jpg',
    size: 123,
    categoryType: CategoryType.image,
    state: UploadState.completed,
  ),
  UploadBackendResponse(
    id: 5,
    name: 'video_5.mp4',
    size: 123,
    categoryType: CategoryType.video,
    state: UploadState.completed,
  ),
];
