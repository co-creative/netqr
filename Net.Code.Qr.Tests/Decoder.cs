using StbImageSharp;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace Net.Code.Qr.Tests;

/// <summary>Reads codes with code that isn't ours: ZXing.Net for the QR code, StbImageSharp for the PNG image.</summary>
internal static class Decoder
{
    public static Result Read(QrCode code)
    {
        const int Border = 4;
        var size = code.Size + 2 * Border;
        var matrix = new BitMatrix(size);
        for (var row = 0; row < code.Size; row++)
        {
            for (var column = 0; column < code.Size; column++)
            {
                matrix[column + Border, row + Border] = code[row, column];
            }
        }

        // Each module is one pixel, so there is nothing to find in the image: only the decoding is tested.
        return Read(new BinaryBitmap(new Matrix(matrix)));
    }

    public static Result ReadPng(byte[] png)
    {
        var image = ImageResult.FromMemory(png, ColorComponents.RedGreenBlue);
        var source = new RGBLuminanceSource(image.Data, image.Width, image.Height, RGBLuminanceSource.BitmapFormat.RGB24);
        return Read(new BinaryBitmap(new HybridBinarizer(source)));
    }

    private static Result Read(BinaryBitmap bitmap)
    {
        var hints = new Dictionary<DecodeHintType, object> { [DecodeHintType.PURE_BARCODE] = true };
        return new QRCodeReader().decode(bitmap, hints) ?? throw new InvalidOperationException("The code can't be read.");
    }

    private sealed class Matrix(BitMatrix matrix) : Binarizer(new Size(matrix.Width, matrix.Height))
    {
        public override BitMatrix BlackMatrix => matrix;

        public override BitArray getBlackRow(int y, BitArray row) => matrix.getRow(y, row);

        public override Binarizer createBinarizer(LuminanceSource source) => throw new NotSupportedException();
    }

    private sealed class Size(int width, int height) : LuminanceSource(width, height)
    {
        public override byte[] Matrix => throw new NotSupportedException();

        public override byte[] getRow(int y, byte[] row) => throw new NotSupportedException();
    }
}
