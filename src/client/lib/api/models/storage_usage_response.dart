import 'package:intl/intl.dart';

class GetStorageUsageResponse {
  final double totalSize;
  final double availableFreeSpace;

  final NumberFormat formatter = NumberFormat('0', 'en_US');

  GetStorageUsageResponse({
    required this.totalSize,
    required this.availableFreeSpace,
  });

  static GetStorageUsageResponse fromMap(Map<String, dynamic> map) {
    return GetStorageUsageResponse(
      totalSize: map['totalSize'].toDouble(),
      availableFreeSpace: map['availableFreeSpace'].toDouble(),
    );
  }

  String totalSizeGb() => formatter.format(totalSize / 1000000000);

  String occupiedSpaceGb() =>
      formatter.format((totalSize - availableFreeSpace) / 1000000000);

  double occupiedPercentage() =>
      ((totalSize - availableFreeSpace) / totalSize * 100).round() / 100;

  String occupiedPercentageText() =>
      formatter.format(occupiedPercentage() * 100);
}
