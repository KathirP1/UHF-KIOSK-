using QRCoder;
using System;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;

namespace UHF_RRU18_Tagging
{
    public static class HardwareServices
    {
        // ── 1. QR Code Generator ─────────────────────────────────────────────
        public static string GenerateQrBase64(string textToEncode)
        {
            if (string.IsNullOrWhiteSpace(textToEncode)) return "";

            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            using (QRCodeData qrCodeData = qrGenerator.CreateQrCode(textToEncode, QRCodeGenerator.ECCLevel.Q))
            using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeData))
            {
                // Generate the PNG byte array
                byte[] qrCodeImage = qrCode.GetGraphic(5); // 5 is the pixel size

                // Convert to Base64 string for the React Frontend
                return Convert.ToBase64String(qrCodeImage);
            }
        }

        // ── 2. Physical Printer Service ──────────────────────────────────────
        public static void PrintReceipt(string receiptText)
        {
            if (string.IsNullOrWhiteSpace(receiptText)) return;

            PrintDocument p = new PrintDocument();

            // Format the text for a standard 80mm thermal receipt printer
            p.PrintPage += delegate (object sender, PrintPageEventArgs e)
            {
                Font printFont = new Font("Courier New", 10);
                SolidBrush brush = new SolidBrush(Color.Black);

                // Draw the text
                e.Graphics.DrawString(receiptText, printFont, brush, new PointF(10, 10));
            };

            // This fires off to the Default Windows Printer instantly
            p.Print();
        }

        // ── 3. Local Photo Storage Service ───────────────────────────────────
        public static string SavePatronPhotoLocal(string patronId, string base64Image)
        {
            if (string.IsNullOrWhiteSpace(patronId)) throw new ArgumentException("Patron ID is required.");
            if (string.IsNullOrWhiteSpace(base64Image)) throw new ArgumentException("Image data is required.");

            // 1. Define the folder path (Creates a "PatronPhotos" folder next to your .exe)
            string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PatronPhotos");

            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // 2. Clean the Base64 string
            // React webcam libraries often include a prefix like "data:image/jpeg;base64,"
            // We must strip this out before C# can convert it.
            string cleanBase64 = base64Image;
            if (cleanBase64.Contains(","))
            {
                cleanBase64 = cleanBase64.Split(',')[1];
            }

            // 3. Convert Base64 back to raw image bytes
            byte[] imageBytes = Convert.FromBase64String(cleanBase64);

            // 4. Save the file as PatronId.jpg
            string filePath = Path.Combine(folderPath, $"{patronId}.jpg");
            File.WriteAllBytes(filePath, imageBytes);

            return filePath; // Return the path so we can log it or return it to the frontend
        }
    }
}