


//using NLog;
//using ReaderB;
//using System;
//using System.Collections.Generic;
//using System.Configuration;
//using System.IO.Ports;
//using System.Text;
//using System.Threading;

//namespace UHF_RRU18_Tagging
//{
//    public static class RfidController
//    {

//        private static readonly Logger hwLogger = LogManager.GetLogger("hwLogger");
//        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

//        public static byte fComAdr = 0xFF;
//        public static int frmcomportindex = 0;
//        public static bool ComOpen = false;

//        public static readonly object hwLock = new object();
//        public static readonly object scanLock = new object();
//        public static CancellationTokenSource scanCts = null;
//        public static Thread scanThread = null;

//        public static void StartScan()
//        {
//            lock (scanLock)
//            {
//                if (scanCts != null && !scanCts.IsCancellationRequested) return;
//                scanCts = new CancellationTokenSource();
//                CancellationToken token = scanCts.Token;

//                scanThread = new Thread(() =>
//                {
//                    while (!token.IsCancellationRequested)
//                    {
//                        ScanTags();
//                        Thread.Sleep(150);
//                    }
//                });
//                scanThread.IsBackground = true;
//                scanThread.Start();
//            }
//        }
//        public static void CloseCOMPort()
//        {
//            try
//            {
//                StopScan();
//                if (ComOpen)
//                {
//                    lock (hwLock)
//                    {
//                        StaticClassReaderB.CloseSpecComPort(frmcomportindex);
//                    }
//                    ComOpen = false;
//                    Log.Info("  COM port closed.");
//                }
//            }
//            catch (Exception ex)
//            {
//                Log.Warn($"  CloseCOMPort warning: {ex.Message}");
//            }
//        }
//        public static void StopScan()
//        {
//            lock (scanLock)
//            {
//                if (scanCts == null || scanCts.IsCancellationRequested) return;
//                scanCts.Cancel();
//                scanThread?.Join(1000);
//                scanCts = null;
//                scanThread = null;
//            }
//        }

//        public static bool OpenCOMPort() // <-- Changed from void to bool
//        {
//            int ComPortNumber = int.Parse(ConfigurationManager.AppSettings["Reader_COM_Port"] ?? "3");
//            int ReaderPowerDbm = int.Parse(ConfigurationManager.AppSettings["Reader_Power_dBm"] ?? "27");

//            hwLogger.Info($"Attempting to open COM Port {ComPortNumber} at Power {ReaderPowerDbm}dBm...");

//            for (int baud = 6; baud >= 0; baud--)
//            {
//                if (baud == 3) continue;
//                int ret;
//                lock (hwLock) { ret = StaticClassReaderB.OpenComPort(ComPortNumber, ref fComAdr, (byte)baud, ref frmcomportindex); }
//                if (ret == 0)
//                {
//                    ComOpen = true;
//                    lock (hwLock) StaticClassReaderB.SetPowerDbm(ref fComAdr, (byte)ReaderPowerDbm, frmcomportindex);
//                    hwLogger.Info($"COM Port {ComPortNumber} opened successfully at Baud Code {baud}.");
//                    return true; // <-- Added return true
//                }
//            }

//            errorLogger.Error($"Failed to open COM Port {ComPortNumber}. Ensure device is connected.");
//            return false; // <-- Added return false
//        }

//        public static void CloseCOM()
//        {
//            if (ComOpen) lock (hwLock) StaticClassReaderB.CloseSpecComPort(frmcomportindex);
//        }

//        public static void ScanTags()
//        {
//            int cardNum = 0, totalLen = 0;
//            byte[] buf = new byte[5000];
//            lock (hwLock) StaticClassReaderB.Inventory_G2(ref fComAdr, 0, 0, 0, buf, ref totalLen, ref cardNum, frmcomportindex);
//        }

//        public static List<string> ReadAllEPCsOnPad(int maxTags = 10)
//        {
//            List<string> epcList = new List<string>();
//            int cardNum = 0, totalLen = 0;
//            byte[] buf = new byte[5000];

//            lock (hwLock) StaticClassReaderB.Inventory_G2(ref fComAdr, 0, 0, 0, buf, ref totalLen, ref cardNum, frmcomportindex);

//            if (cardNum == 0) return epcList;

//            byte[] data = new byte[totalLen];
//            Array.Copy(buf, data, totalLen);
//            int index = 0;

//            for (int i = 0; i < Math.Min(cardNum, maxTags); i++)
//            {
//                if (index >= totalLen) break;
//                int epcLen = data[index++];
//                if (epcLen <= 0 || index + epcLen > totalLen) break;

//                byte[] epcBytes = new byte[epcLen];
//                Array.Copy(data, index, epcBytes, 0, epcLen);
//                index += epcLen;

//                string epcHex = BitConverter.ToString(epcBytes).Replace("-", "");
//                if (!epcList.Contains(epcHex)) epcList.Add(epcHex);
//            }
//            return epcList;
//        }

//        public static bool WriteEpcToSpecificTag(string currentEpcHex, string newEpcHexPayload)
//        {
//            byte[] currentEpcBytes = HexStringToByteArray(currentEpcHex);
//            byte[] newEpcBytes = HexStringToByteArray(newEpcHexPayload);
//            byte[] password = new byte[4];
//            byte epcWordLen = (byte)(currentEpcBytes.Length / 2);

//            hwLogger.Info($"[RFID WRITE] Attempting rewrite. Old EPC: {currentEpcHex} -> New EPC: {newEpcHexPayload}");

//            for (int attempt = 0; attempt < 3; attempt++)
//            {
//                Thread.Sleep(attempt == 0 ? 50 : 300);
//                int errorcode = -1;
//                int ret;
//                lock (hwLock)
//                {
//                    ret = StaticClassReaderB.WriteCard_G2(ref fComAdr, currentEpcBytes, 0x01, 2, (byte)newEpcBytes.Length, newEpcBytes, password, 0, 0, 0, 0, epcWordLen, ref errorcode, frmcomportindex);
//                }

//                if (ret == 0)
//                {
//                    hwLogger.Info($"[RFID WRITE SUCCESS] EPC rewritten successfully on attempt {attempt + 1}.");
//                    return true;
//                }
//                else
//                {
//                    hwLogger.Warn($"[RFID WRITE FAIL] Attempt {attempt + 1} failed. Error Code: {errorcode}");
//                }
//            }

//            errorLogger.Error($"[RFID WRITE FATAL] Failed to rewrite tag after 3 attempts. Target EPC: {currentEpcHex}");
//            return false;
//        }

//        //public static string BuildEpcAsciiHex(string barcode, string alarm)
//        //{
//        //    string barcodeHex = AsciiToHex(barcode);
//        //    if (barcodeHex.Length < 26) barcodeHex = barcodeHex + "FF";
//        //    string delimHex = "7C";
//        //    string alarmHex = AsciiToHex(alarm);
//        //    return barcodeHex + delimHex + alarmHex;
//        //}


//        public static string BuildEpcAsciiHex(string barcode, string alarm)
//        {
//            string barcodeHex = AsciiToHex(barcode);   // "39303531"
//            string delimHex = "7C";                     // "|"
//            string alarmHex = AsciiToHex(alarm);        // "4646"

//            string suffix = delimHex + alarmHex;        // "7C4646" — always goes at END
//            int suffixLen = suffix.Length;              // 6 chars

//            // Pad barcodeHex with F's to fill up to (32 - suffixLen) chars
//            string paddedBarcode = barcodeHex.PadRight(32 - suffixLen, 'F');  // 26 F-padded chars

//            return paddedBarcode + suffix;  // "39303531FFFFFFFFFFFFFFFFFF" + "7C4646"
//        }

//        public static string PadEpcHex(string hex)
//        {
//            if (hex.Length > 32) hex = hex.Substring(0, 32);
//            if (hex.Length < 32) hex = hex.PadRight(32, 'F');
//            return hex;
//        }

//        public static string HexToASCIIClean(string hex)
//        {
//            var sb = new StringBuilder();
//            for (int i = 0; i + 1 < hex.Length; i += 2)
//            {
//                string h = hex.Substring(i, 2);
//                if (h == "FF" || h == "00") continue;
//                try
//                {
//                    uint val = Convert.ToUInt32(h, 16);
//                    if (val >= 32 && val < 127) sb.Append((char)val);
//                }
//                catch { }
//            }
//            return sb.ToString();
//        }

//        public static string ExtractBarcodeFromEpcAscii(string ascii)
//        {
//            if (string.IsNullOrEmpty(ascii)) return null;
//            int pipe = ascii.IndexOf('|');
//            if (pipe > 0) return ascii.Substring(0, pipe).TrimEnd(' ').TrimEnd('\xFF');
//            return ascii.Length > 0 ? ascii : null;
//        }

//        public static string AsciiToHex(string ascii)
//        {
//            var sb = new StringBuilder();
//            foreach (char c in ascii) sb.Append(((int)c).ToString("X2"));
//            return sb.ToString();
//        }

//        public static byte[] HexStringToByteArray(string hex)
//        {
//            if (string.IsNullOrEmpty(hex)) return new byte[0];
//            hex = hex.Replace(" ", "").Replace("-", "");
//            if (hex.Length % 2 != 0) hex = "0" + hex;
//            byte[] bytes = new byte[hex.Length / 2];
//            for (int i = 0; i < bytes.Length; i++) bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
//            return bytes;
//        }
//    }
//}

using NLog;
using ReaderB;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading;

namespace UHF_RRU18_Tagging
{
    public static class RfidController
    {
        // Add these EFMTS config properties at the top of RfidController
        public static readonly string SecurityMode = ConfigurationManager.AppSettings["Security_Mode"] ?? "Both";
        public static readonly string CheckinFront = ConfigurationManager.AppSettings["Checkin_Front_Chars"] ?? "26";
        public static readonly string CheckoutFront = ConfigurationManager.AppSettings["Checkout_Front_Chars"] ?? "36";
        public static readonly string CheckinBack = ConfigurationManager.AppSettings["Checkin_Back_Chars"] ?? "FF";
        public static readonly string CheckoutBack = ConfigurationManager.AppSettings["Checkout_Back_Chars"] ?? "00";
        public static readonly int EpcWriteRetries = int.TryParse(ConfigurationManager.AppSettings["EPC_Write_Retries"], out int r) ? r : 3;

        public static readonly int ReaderPowerDbm = int.TryParse(ConfigurationManager.AppSettings["Reader_Power_dBm"], out int p) ? p : 27;
        public static readonly int TagCountPowerThreshold = int.TryParse(ConfigurationManager.AppSettings["Tag_Count_Power_Threshold"], out int th) ? th : 5;
        public static readonly int TagCountPowerBoostDbm = int.TryParse(ConfigurationManager.AppSettings["Tag_Count_Power_Boost_dBm"], out int pb) ? pb : 27;


        private static readonly Logger hwLogger = LogManager.GetLogger("hwLogger");
        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

        public static byte fComAdr = 0xFF;
        public static int frmcomportindex = 0;
        public static bool ComOpen = false;

        public static readonly object hwLock = new object();
        public static readonly object scanLock = new object();
        public static CancellationTokenSource scanCts = null;
        public static Thread scanThread = null;

        public static void StartScan()
        {
            lock (scanLock)
            {
                if (scanCts != null && !scanCts.IsCancellationRequested) return;
                scanCts = new CancellationTokenSource();
                CancellationToken token = scanCts.Token;

                scanThread = new Thread(() =>
                {
                    while (!token.IsCancellationRequested)
                    {
                        ScanTags();
                        Thread.Sleep(150);
                    }
                });
                scanThread.IsBackground = true;
                scanThread.Start();
            }
        }

        public static void CloseCOMPort()
        {
            try
            {
                StopScan();
                if (ComOpen)
                {
                    lock (hwLock)
                    {
                        StaticClassReaderB.CloseSpecComPort(frmcomportindex);
                    }
                    ComOpen = false;
                    Log.Info("  COM port closed.");
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"  CloseCOMPort warning: {ex.Message}");
            }
        }

        public static void StopScan()
        {
            lock (scanLock)
            {
                if (scanCts == null || scanCts.IsCancellationRequested) return;
                scanCts.Cancel();
                scanThread?.Join(1000);
                scanCts = null;
                scanThread = null;
            }
        }

        public static bool OpenCOMPort()
        {
            int ComPortNumber = int.Parse(ConfigurationManager.AppSettings["Reader_COM_Port"] ?? "3");
            int ReaderPowerDbm = int.Parse(ConfigurationManager.AppSettings["Reader_Power_dBm"] ?? "27");

            hwLogger.Info($"Attempting to open COM Port {ComPortNumber} at Power {ReaderPowerDbm}dBm...");

            for (int baud = 6; baud >= 0; baud--)
            {
                if (baud == 3) continue;
                int ret;
                lock (hwLock) { ret = StaticClassReaderB.OpenComPort(ComPortNumber, ref fComAdr, (byte)baud, ref frmcomportindex); }
                if (ret == 0)
                {
                    ComOpen = true;
                    lock (hwLock) StaticClassReaderB.SetPowerDbm(ref fComAdr, (byte)ReaderPowerDbm, frmcomportindex);
                    hwLogger.Info($"COM Port {ComPortNumber} opened successfully at Baud Code {baud}.");
                    return true;
                }
            }

            errorLogger.Error($"Failed to open COM Port {ComPortNumber}. Ensure device is connected.");
            return false;
        }

        public static void CloseCOM()
        {
            if (ComOpen) lock (hwLock) StaticClassReaderB.CloseSpecComPort(frmcomportindex);
        }

        public static void ScanTags()
        {
            int cardNum = 0, totalLen = 0;
            byte[] buf = new byte[5000];
            lock (hwLock) StaticClassReaderB.Inventory_G2(ref fComAdr, 0, 0, 0, buf, ref totalLen, ref cardNum, frmcomportindex);
        }

        public static List<string> ReadAllEPCsOnPad(int maxTags = 10)
        {
            List<string> epcList = new List<string>();
            int cardNum = 0, totalLen = 0;
            byte[] buf = new byte[5000];

            lock (hwLock) StaticClassReaderB.Inventory_G2(ref fComAdr, 0, 0, 0, buf, ref totalLen, ref cardNum, frmcomportindex);

            if (cardNum == 0) return epcList;

            byte[] data = new byte[totalLen];
            Array.Copy(buf, data, totalLen);
            int index = 0;

            for (int i = 0; i < Math.Min(cardNum, maxTags); i++)
            {
                if (index >= totalLen) break;
                int epcLen = data[index++];
                if (epcLen <= 0 || index + epcLen > totalLen) break;

                byte[] epcBytes = new byte[epcLen];
                Array.Copy(data, index, epcBytes, 0, epcLen);
                index += epcLen;

                string epcHex = BitConverter.ToString(epcBytes).Replace("-", "");
                if (!epcList.Contains(epcHex)) epcList.Add(epcHex);
            }
            return epcList;
        }

        public static bool WriteEpcToSpecificTag1(string currentEpcHex, string newEpcHexPayload)
        {
            byte[] currentEpcBytes = HexStringToByteArray(currentEpcHex);
            byte[] newEpcBytes = HexStringToByteArray(newEpcHexPayload);
            byte[] password = new byte[4];
            byte epcWordLen = (byte)(currentEpcBytes.Length / 2);

            hwLogger.Info($"[RFID WRITE] Old EPC: {currentEpcHex} → New EPC: {newEpcHexPayload}");

            // ── PRE-WRITE SANITY: verify the tag is actually on the pad ──────────
            // Attempt up to 3 quick scans (300ms window) before touching WriteCard_G2.
            // This catches the case where the tag was scanned earlier but has since
            // been lifted off the pad, or where a raw API call is made without a
            // physical tag present.
            bool tagVisible = false;
            for (int scan = 0; scan < 3 && !tagVisible; scan++)
            {
                List<string> live = ReadAllEPCsOnPad(20);
                tagVisible = live.Any(e => string.Equals(e, currentEpcHex, StringComparison.OrdinalIgnoreCase));
                if (!tagVisible) Thread.Sleep(100);
            }

            if (!tagVisible)
            {
                hwLogger.Warn($"[RFID WRITE ABORT] Tag {currentEpcHex} not detected on pad. " +
                              "Tag may have been removed. Write skipped.");
                return false;
            }
            // ─────────────────────────────────────────────────────────────────────

            int errorcode = -1;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                int ret;
                lock (hwLock)
                {
                    ret = StaticClassReaderB.WriteCard_G2(
                        ref fComAdr,
                        currentEpcBytes,
                        0x01,
                        2,
                        (byte)newEpcBytes.Length,
                        newEpcBytes,
                        password,
                        0, 0, 0, 0,
                        epcWordLen,
                        ref errorcode,
                        frmcomportindex
                    );
                }

                if (ret == 0)
                {
                    hwLogger.Info($"[RFID WRITE SUCCESS] Attempt {attempt}.");
                    return true;
                }

                hwLogger.Warn($"[RFID WRITE FAIL] Attempt {attempt} failed. Error Code: {errorcode}");
                if (attempt < 3) Thread.Sleep(50);
            }

            errorLogger.Error($"[RFID WRITE FATAL] 3 attempts failed. Target EPC: {currentEpcHex}");
            return false;
        }

        // Replace existing WriteEpcToSpecificTag with this hardware-verified surgical version
        public static bool WriteEpcToSpecificTag2(string currentEpcHex, string newEpcHexPayload)
        {
            // 1. PRE-WRITE SANITY: verify the tag is actually on the pad
            bool tagVisible = false;
            for (int scan = 0; scan < 3 && !tagVisible; scan++)
            {
                List<string> live = ReadAllEPCsOnPad(20);
                tagVisible = live.Any(e => string.Equals(e, currentEpcHex, StringComparison.OrdinalIgnoreCase));
                if (!tagVisible) Thread.Sleep(100);
            }

            if (!tagVisible)
            {
                hwLogger.Warn($"[RFID WRITE ABORT] Tag {currentEpcHex} not detected on pad. Write skipped.");
                return false;
            }

            byte[] currentEpcBytes = HexStringToByteArray(currentEpcHex);
            byte[] password = new byte[4];
            byte epcWordLen = (byte)(currentEpcBytes.Length / 2);

            // 2. Power Boost if multiple tags are on pad
            int currentTagCount = ReadAllEPCsOnPad(20).Count;
            int writepower = currentTagCount > TagCountPowerThreshold ? TagCountPowerBoostDbm : ReaderPowerDbm;
            lock (hwLock) StaticClassReaderB.SetPowerDbm(ref fComAdr, (byte)writepower, frmcomportindex);

            bool success = true;

            // 3. SURGICAL WRITE
            if (newEpcHexPayload.Length == 32)
            {
                if (SecurityMode == "Front" || SecurityMode == "Both")
                {
                    byte[] frontBytes = HexStringToByteArray(newEpcHexPayload.Substring(0, 4));
                    success &= PerformSurgicalWrite(currentEpcBytes, 2, frontBytes, password, epcWordLen);
                }

                if ((SecurityMode == "Back" || SecurityMode == "Both") && success)
                {
                    byte[] backBytes = HexStringToByteArray(newEpcHexPayload.Substring(28, 4));
                    success &= PerformSurgicalWrite(currentEpcBytes, 9, backBytes, password, epcWordLen);
                }
            }
            else
            {
                hwLogger.Warn($"[RFID WRITE ABORT] EPC length {newEpcHexPayload.Length} != 32. Cannot perform surgical write.");
                success = false;
            }

            // Restore standard power
            lock (hwLock) StaticClassReaderB.SetPowerDbm(ref fComAdr, (byte)ReaderPowerDbm, frmcomportindex);

            return success;
        }

        public static bool WriteEpcToSpecificTag(string currentEpcHex, string newEpcHexPayload)
        {
            // 1. Sanity check: Ensure EPCs are exactly 32 characters (16 bytes)
            if (string.IsNullOrWhiteSpace(currentEpcHex) || currentEpcHex.Length != 32 ||
                string.IsNullOrWhiteSpace(newEpcHexPayload) || newEpcHexPayload.Length != 32)
            {
                hwLogger.Warn($"[RFID WRITE ABORT] Invalid EPC length. Current: {currentEpcHex?.Length}, New: {newEpcHexPayload?.Length}");
                return false;
            }

            // 2. Pre-Write Sanity: verify the tag is actually on the pad
            bool tagVisible = false;
            for (int scan = 0; scan < 3 && !tagVisible; scan++)
            {
                List<string> live = ReadAllEPCsOnPad(20);
                tagVisible = live.Any(e => string.Equals(e, currentEpcHex, StringComparison.OrdinalIgnoreCase));
                if (!tagVisible) Thread.Sleep(100);
            }

            if (!tagVisible)
            {
                hwLogger.Warn($"[RFID WRITE ABORT] Target tag {currentEpcHex} not detected on pad. Write skipped.");
                return false;
            }

            byte[] currentEpcBytes = HexStringToByteArray(currentEpcHex);
            byte[] newEpcBytes = HexStringToByteArray(newEpcHexPayload);
            byte[] password = new byte[4];
            byte epcWordLen = (byte)(currentEpcBytes.Length / 2);

            hwLogger.Info($"[RFID WRITE] Old EPC: {currentEpcHex} → New EPC: {newEpcHexPayload}");

            // 3. Power Boost logic (for multi-tag stability)
            int currentTagCount = ReadAllEPCsOnPad(20).Count;
            int writepower = currentTagCount > TagCountPowerThreshold ? TagCountPowerBoostDbm : ReaderPowerDbm;
            lock (hwLock) StaticClassReaderB.SetPowerDbm(ref fComAdr, (byte)writepower, frmcomportindex);

            // 4. Proven Hardware Write (Full 16 bytes starting at Word 2)
            int errorcode = -1;
            bool success = false;

            for (int attempt = 1; attempt <= EpcWriteRetries; attempt++)
            {
                int ret;
                lock (hwLock)
                {
                    ret = StaticClassReaderB.WriteCard_G2(
                        ref fComAdr,
                        currentEpcBytes,
                        0x01,  // BANK_EPC
                        2,     // Start at Word 2
                        (byte)newEpcBytes.Length, // The DLL strictly expects the Byte Count (16)
                        newEpcBytes,
                        password,
                        0, 0, 0, 0,
                        epcWordLen,
                        ref errorcode,
                        frmcomportindex
                    );
                }

                if (ret == 0)
                {
                    hwLogger.Info($"[RFID WRITE SUCCESS] Attempt {attempt}.");
                    success = true;
                    break;
                }

                hwLogger.Warn($"[RFID WRITE FAIL] Attempt {attempt} failed. Error Code: {errorcode}");
                if (attempt < EpcWriteRetries) Thread.Sleep(50);
            }

            if (!success)
            {
                errorLogger.Error($"[RFID WRITE FATAL] {EpcWriteRetries} attempts failed. Target EPC: {currentEpcHex}");
            }

            // 5. Restore standard power
            lock (hwLock) StaticClassReaderB.SetPowerDbm(ref fComAdr, (byte)ReaderPowerDbm, frmcomportindex);

            return success;
        }
        // Helper method remains the same, ensuring it divides the length by 2 to write exactly 1 Word
        private static bool PerformSurgicalWrite(byte[] currentEpcBytes, byte wordPtr, byte[] writeData, byte[] password, byte epcWordLen)
        {
            for (int attempt = 0; attempt < EpcWriteRetries; attempt++)
            {
                Thread.Sleep(attempt == 0 ? 50 : 200);
                int errorcode = -1;
                int ret;

                lock (hwLock)
                {
                    ret = StaticClassReaderB.WriteCard_G2(
                        ref fComAdr,
                        currentEpcBytes,
                        1,
                        wordPtr,
                        (byte)(writeData.Length / 2), // Forces exactly 1 Word (2 bytes)
                        writeData,
                        password, 0, 0, 0, 0,
                        epcWordLen,
                        ref errorcode,
                        frmcomportindex);
                }

                if (ret == 0) return true;
            }
            return false;
        }
        // Helper for Surgical Writes
        private static bool PerformSurgicalWrite1(byte[] currentEpcBytes, byte wordPtr, byte[] writeData, byte[] password, byte epcWordLen)
        {
            for (int attempt = 0; attempt < EpcWriteRetries; attempt++)
            {
                Thread.Sleep(attempt == 0 ? 50 : 200);
                int errorcode = -1;
                int ret;

                lock (hwLock)
                {
                    ret = StaticClassReaderB.WriteCard_G2(
                        ref fComAdr, currentEpcBytes, 1, wordPtr, (byte)(writeData.Length / 2), writeData, //KATHIR to by /2
                        password, 0, 0, 0, 0, epcWordLen, ref errorcode, frmcomportindex);
                }

                if (ret == 0) return true;
            }
            return false;
        }

        public static string BuildEpcAsciiHex(string barcode, string alarm)
        {
            string barcodeHex = AsciiToHex(barcode);
            string delimHex = "7C";
            string alarmHex = AsciiToHex(alarm);

            string suffix = delimHex + alarmHex;
            int suffixLen = suffix.Length;

            // Pad barcodeHex with F's to fill up to (32 - suffixLen) chars
            string paddedBarcode = barcodeHex.PadRight(32 - suffixLen, 'F');

            return paddedBarcode + suffix;
        }

        public static string PadEpcHex(string hex)
        {
            if (hex.Length > 32) hex = hex.Substring(0, 32);
            if (hex.Length < 32) hex = hex.PadRight(32, 'F');
            return hex;
        }

        public static string HexToASCIIClean(string hex)
        {
            var sb = new StringBuilder();
            for (int i = 0; i + 1 < hex.Length; i += 2)
            {
                string h = hex.Substring(i, 2);
                if (h == "FF" || h == "00") continue;
                try
                {
                    uint val = Convert.ToUInt32(h, 16);
                    if (val >= 32 && val < 127) sb.Append((char)val);
                }
                catch { }
            }
            return sb.ToString();
        }

        public static string ExtractBarcodeFromEpcAscii(string ascii)
        {
            if (string.IsNullOrEmpty(ascii)) return null;
            int pipe = ascii.IndexOf('|');
            if (pipe > 0) return ascii.Substring(0, pipe).TrimEnd(' ').TrimEnd('\xFF');
            return ascii.Length > 0 ? ascii : null;
        }

        public static string AsciiToHex(string ascii)
        {
            var sb = new StringBuilder();
            foreach (char c in ascii) sb.Append(((int)c).ToString("X2"));
            return sb.ToString();
        }

        public static byte[] HexStringToByteArray(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return new byte[0];
            hex = hex.Replace(" ", "").Replace("-", "");
            if (hex.Length % 2 != 0) hex = "0" + hex;
            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++) bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }
    }
}