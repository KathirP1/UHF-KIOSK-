//using System;
//using System.Configuration;
//using System.IO;
//using NLog;

//namespace UHF_RRU18_Tagging
//{
//    /// <summary>
//    /// Handles saving and replacing patron photo files to a configurable local directory.
//    /// Config key: PatronPhotoPath (e.g. C:\LibraryPhotos\)
//    /// File naming: {PatronId}.png
//    /// </summary>
//    internal static class ImageService
//    {
//        private static readonly Logger _logger = LogManager.GetLogger("hwLogger");

//        /// <summary>
//        /// Saves (or replaces) a patron photo from a base64 data URI string.
//        /// Reads the save directory from App.config key "PatronPhotoPath".
//        /// </summary>
//        /// <param name="patronId">The patron's ID — used as the filename.</param>
//        /// <param name="photoData">
//        ///     Full data URI string, e.g. "data:image/png;base64,iVBORw0KGgo..."
//        ///     Also accepts a raw base64 string without the data URI prefix.
//        /// </param>
//        /// <returns>The full file path where the image was saved.</returns>
//        public static string SavePatronPhoto(string patronId, string photoData)
//        {
//            if (string.IsNullOrWhiteSpace(patronId))
//                throw new ArgumentException("Patron ID must not be empty.", nameof(patronId));

//            if (string.IsNullOrWhiteSpace(photoData))
//                throw new ArgumentException("Photo data must not be empty.", nameof(photoData));

//            // ── 1. Resolve save directory from config ────────────────────────
//            string saveDir = ConfigurationManager.AppSettings["PatronPhotoPath"];

//            if (string.IsNullOrWhiteSpace(saveDir))
//            {
//                // Fallback: subfolder next to the executable
//                saveDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PatronPhotos");
//                _logger.Warn($"ImageService: 'PatronPhotoPath' not set in App.config. Defaulting to: {saveDir}");
//            }

//            // ── 2. Ensure directory exists ───────────────────────────────────
//            if (!Directory.Exists(saveDir))
//            {
//                Directory.CreateDirectory(saveDir);
//                _logger.Info($"ImageService: Created photo directory: {saveDir}");
//            }

//            // ── 3. Strip data URI prefix if present ──────────────────────────
//            //      Supports: "data:image/png;base64,..."  or  "data:image/jpeg;base64,..."
//            string base64Clean = photoData;
//            if (base64Clean.Contains(","))
//                base64Clean = base64Clean.Substring(base64Clean.IndexOf(',') + 1);

//            // ── 4. Sanitize patron ID for use as filename ────────────────────
//            foreach (char c in Path.GetInvalidFileNameChars())
//                patronId = patronId.Replace(c, '_');

//            // ── 5. Build full file path  ({patronId}.png) ────────────────────
//            string filePath = Path.Combine(saveDir, $"{patronId}.png");

//            // ── 6. Decode and write (overwrites if file already exists) ──────
//            byte[] imageBytes = Convert.FromBase64String(base64Clean);
//            File.WriteAllBytes(filePath, imageBytes);   // atomic overwrite

//            _logger.Info($"ImageService: Photo saved/replaced for Patron [{patronId}] → {filePath}");
//            return filePath;
//        }
//    }
//}


using System;
using System.Configuration;
using System.IO;
using NLog;

namespace UHF_RRU18_Tagging
{
    /// <summary>
    /// Handles saving patron photo files to a configurable local directory.
    /// Config key: PatronPhotoPath (e.g. C:\LibraryPhotos\)
    /// File naming: {BaseDir}\{Date}\{TransactionType}\{PatronId}.png
    /// </summary>
    internal static class ImageService
    {
        private static readonly Logger _logger = LogManager.GetLogger("hwLogger");

        public static string SavePatronPhoto(string patronId, string transactionType, string photoData)
        {
            if (string.IsNullOrWhiteSpace(patronId))
                throw new ArgumentException("Patron ID must not be empty.", nameof(patronId));

            if (string.IsNullOrWhiteSpace(photoData))
                throw new ArgumentException("Photo data must not be empty.", nameof(photoData));

            // 1. Resolve base directory
            string baseDir = ConfigurationManager.AppSettings["PatronPhotoPath"];
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PatronPhotos");
            }

            // 2. Build dynamic folder structure: BaseDir / yyyy-MM-dd / Type
            string dateFolder = DateTime.Now.ToString("yyyy-MM-dd");
            string safeTxnType = string.IsNullOrWhiteSpace(transactionType) ? "Session" : transactionType;

            string fullDirPath = Path.Combine(baseDir, dateFolder, safeTxnType);

            // 3. Ensure the nested directory exists
            if (!Directory.Exists(fullDirPath))
            {
                Directory.CreateDirectory(fullDirPath);
                _logger.Info($"ImageService: Created dynamic photo directory: {fullDirPath}");
            }

            // 4. Strip data URI prefix if present
            string base64Clean = photoData;
            if (base64Clean.Contains(","))
                base64Clean = base64Clean.Substring(base64Clean.IndexOf(',') + 1);

            // 5. Sanitize patron ID for use as filename
            foreach (char c in Path.GetInvalidFileNameChars())
                patronId = patronId.Replace(c, '_');

            // 6. Build full file path ({patronId}.png)
            string filePath = Path.Combine(fullDirPath, $"{patronId}.png");

            // 7. Decode and write
            byte[] imageBytes = Convert.FromBase64String(base64Clean);
            File.WriteAllBytes(filePath, imageBytes);

            _logger.Info($"ImageService: Photo saved for Patron [{patronId}] in [{safeTxnType}] → {filePath}");
            return filePath;
        }
    }
}