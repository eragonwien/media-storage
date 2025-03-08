import 'package:flutter/material.dart';

class LoadingButton extends StatefulWidget {
  const LoadingButton({
    super.key,
    this.onPressed,
    required this.icon,
    required this.label,
  });
  final Function()? onPressed;
  final Icon icon;
  final Widget label;

  @override
  State<LoadingButton> createState() => _LoadingButtonState();
}

class _LoadingButtonState extends State<LoadingButton> {
  var loading = false;

  @override
  Widget build(BuildContext context) {
    return ElevatedButton.icon(
      onPressed: () async {
        if (widget.onPressed == null) {
          return;
        }

        if (loading) {
          return;
        }

        Future<void> onPressed = widget.onPressed!();

        setState(() {
          loading = true;
        });

        // Wait at least 2 seconds.
        await Future.wait([Future.delayed(Duration(seconds: 2)), onPressed]);

        setState(() {
          loading = false;
        });
      },
      label: widget.label,
      icon:
          loading
              ? SizedBox(
                width: 24,
                height: 24,
                child: CircularProgressIndicator(),
              )
              : widget.icon,
      iconAlignment: IconAlignment.start,
    );
  }
}
