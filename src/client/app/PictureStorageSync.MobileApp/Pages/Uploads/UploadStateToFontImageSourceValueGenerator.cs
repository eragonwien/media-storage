namespace PictureStorageSync.MobileApp.Pages.Uploads;

using System;
using System.Globalization;
using PictureStorageSync.MobileApp.Data.Enums;

internal sealed class UploadStateToFontImageSourceValueGenerator : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is UploadState state)
        {
            if (!Application.Current!.Resources.TryGetValue(Const.StaticResourceKey.MaterialIconFontFamily, out var fontFamilySource))
            {
                throw new InvalidOperationException($"Font family '{Const.StaticResourceKey.MaterialIconFontFamily}' not defined.");
            }

            var source = new FontImageSource
            {
                FontFamily = fontFamilySource.ToString(),
            };

            switch (state)
            {
                case UploadState.New:
                case UploadState.InProgress:
                    source.Glyph = Application.Current.Resources[Const.StaticResourceKey.ScheduleIconGlyph].ToString();
                    source.Color = Colors.Yellow;
                    break;
                case UploadState.Completed:
                    source.Glyph = Application.Current.Resources[Const.StaticResourceKey.CheckCircleIconGlyph].ToString();
                    source.Color = Colors.LightGreen;
                    break;
                case UploadState.Failed:
                case UploadState.Retry:
                    source.Glyph = Application.Current.Resources[Const.StaticResourceKey.ErrorIconGlyph].ToString();
                    source.Color = Colors.Red;
                    break;
                case UploadState.None:
                default:
                    throw new NotSupportedException($"State '{state}' is not supported.");
            }

            return source;
        }

        return null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
}
