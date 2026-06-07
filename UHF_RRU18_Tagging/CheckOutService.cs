////working code 
//using System;
//using System.Collections.Concurrent;
//using System.Collections.Generic;
//using System.Configuration;
//using System.Linq;
//using System.Threading;
//using System.Threading.Tasks;
//using NLog;

//namespace UHF_RRU18_Tagging
//{
//    // ─────────────────────────────────────────────────────────────────────────
//    // Custom exception types
//    // ─────────────────────────────────────────────────────────────────────────

//    public class SipNetworkException : Exception
//    {
//        public string Barcode { get; }
//        public SipNetworkException(string barcode, string message, Exception inner = null)
//            : base(message, inner) { Barcode = barcode; }
//    }

//    public class SipCheckoutDeniedException : Exception
//    {
//        public string Barcode { get; }
//        public string SipMessage { get; }
//        public SipCheckoutDeniedException(string barcode, string sipMessage)
//            : base($"SIP2 denied checkout for '{barcode}': {sipMessage}")
//        { Barcode = barcode; SipMessage = sipMessage; }
//    }

//    public class RfidWriteException : Exception
//    {
//        public string Barcode { get; }
//        public string EpcHex { get; }
//        public RfidWriteException(string barcode, string epcHex, string message, Exception inner = null)
//            : base(message, inner) { Barcode = barcode; EpcHex = epcHex; }
//    }

//    public class InvalidTagDataException : Exception
//    {
//        public InvalidTagDataException(string message) : base(message) { }
//    }

//    // ─────────────────────────────────────────────────────────────────────────
//    // Error-code constants
//    // ─────────────────────────────────────────────────────────────────────────
//    public static class CheckOutErrorCode
//    {
//        public const string Success = "SUCCESS";
//        public const string SipNetwork = "SIP_NETWORK_FAILURE";
//        public const string SipTimeout = "SIP_TIMEOUT";
//        public const string SipDenied = "SIP_CHECKOUT_DENIED";
//        public const string SipItemNotFound = "SIP_ITEM_NOT_FOUND";
//        public const string SipPatronInvalid = "SIP_PATRON_INVALID";
//        public const string SipItemOnHold = "SIP_ITEM_ON_HOLD";
//        public const string SipItemCheckedOut = "SIP_ITEM_ALREADY_CHECKED_OUT";
//        public const string SipItemLost = "SIP_ITEM_LOST_OR_MISSING";
//        public const string RfidWriteFailed = "RFID_WRITE_FAILED";
//        public const string RfidNoEpc = "RFID_NO_EPC_HEX";
//        public const string InvalidInput = "INVALID_TAG_DATA";
//        public const string UnexpectedError = "UNEXPECTED_ERROR";
//    }

//    // ─────────────────────────────────────────────────────────────────────────
//    // Main service
//    // ─────────────────────────────────────────────────────────────────────────
//    public static class CheckOutService
//    {
//        private static readonly Logger checkoutLogger = LogManager.GetLogger("checkoutLogger");
//        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

//        private static readonly ConcurrentDictionary<string, (DateTime Expiry, CheckOutItemResult Data)> _checkOutCache =
//             new ConcurrentDictionary<string, (DateTime, CheckOutItemResult)>();

//        // USE CASE: Processes a batch of RFID tags for checkout. Filters duplicates, handles explicit SIP rejections by passing raw SIP AF messages to the UI, and disarms RFID tags with a single write attempt.
//        public static CheckOutBatchResult ProcessCheckOut(
//            string patronId,
//            string patronName,
//            List<dynamic> tagsToProcess,
//            SIP_Socket sipClient)
//        {
//            var sessionStart = DateTime.Now;
//            var resultsList = new List<CheckOutItemResult>();
//            var processedBarcodes = new HashSet<string>();

//            checkoutLogger.Info($"--- Starting CheckOut Batch for Patron: {patronId} | Tags Received: {tagsToProcess.Count} ---");

//            foreach (var tag in tagsToProcess)
//            {
//                string bcCheck = TryGetBarcode(tag);

//                if (string.IsNullOrWhiteSpace(bcCheck)) continue;

//                // 1. INTRA-BATCH DUPLICATE FILTER
//                if (!processedBarcodes.Add(bcCheck))
//                {
//                    checkoutLogger.Info($"[DUPLICATE TAG SKIPPED] Barcode: {bcCheck}");
//                    continue;
//                }

//                // 2. CROSS-BATCH CACHE CHECK
//                if (_checkOutCache.TryGetValue(bcCheck, out var cached) && cached.Expiry > DateTime.Now)
//                {
//                    checkoutLogger.Info($"[CACHE HIT] Barcode: {bcCheck} - Skipping SIP2 Request");
//                    resultsList.Add(cached.Data);
//                    continue;
//                }

//                CheckOutItemResult itemResult;
//                try
//                {
//                    itemResult = ProcessSingleTag(patronId, tag, sipClient);
//                }
//                catch (InvalidTagDataException ex)
//                {
//                    errorLogger.Warn($"[INVALID TAG] Barcode: {bcCheck} | {ex.Message}");
//                    itemResult = new CheckOutItemResult
//                    {
//                        Barcode = bcCheck,
//                        Success = false,
//                        ErrorCode = CheckOutErrorCode.InvalidInput,
//                        ScreenMessage = "Invalid tag data. Please scan manually.",
//                        TechnicalDetail = ex.Message,
//                        DueDate = DateTime.MinValue
//                    };
//                }
//                catch (SipNetworkException ex)
//                {
//                    errorLogger.Warn($"[CHECKOUT FAILED] SIP Network Failure for Barcode: {bcCheck}. Detail: {ex.Message}");
//                    itemResult = new CheckOutItemResult
//                    {
//                        Barcode = bcCheck,
//                        Success = false,
//                        ErrorCode = ex.Message.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0 ? CheckOutErrorCode.SipTimeout : CheckOutErrorCode.SipNetwork,
//                        ScreenMessage = "Network Error: Could not reach the library system.",
//                        TechnicalDetail = ex.ToString(),
//                        DueDate = DateTime.MinValue
//                    };
//                }
//                catch (SipCheckoutDeniedException ex)
//                {
//                    checkoutLogger.Warn($"[CHECKOUT REJECTED] Barcode: {bcCheck} | Raw Reason: {ex.SipMessage}");
//                    itemResult = new CheckOutItemResult
//                    {
//                        Barcode = bcCheck,
//                        Success = false,
//                        SipApproved = false,
//                        ErrorCode = CheckOutErrorCode.SipDenied,
//                        ScreenMessage = string.IsNullOrWhiteSpace(ex.SipMessage) ? "Checkout denied by library system." : ex.SipMessage,
//                        TechnicalDetail = "SIP2 returned OK = 0",
//                        DueDate = DateTime.MinValue
//                    };
//                }
//                catch (Exception ex)
//                {
//                    errorLogger.Error(ex, $"[CHECKOUT UNEXPECTED ERROR] Barcode: {bcCheck}");
//                    itemResult = new CheckOutItemResult
//                    {
//                        Barcode = bcCheck,
//                        Success = false,
//                        ErrorCode = CheckOutErrorCode.UnexpectedError,
//                        ScreenMessage = "An unexpected error occurred processing this item.",
//                        TechnicalDetail = ex.ToString(),
//                        DueDate = DateTime.MinValue
//                    };
//                }

//                if (!string.IsNullOrWhiteSpace(itemResult.Barcode) && (itemResult.Success || itemResult.SipApproved))
//                {
//                    _checkOutCache[itemResult.Barcode] = (DateTime.Now.AddSeconds(30), itemResult);
//                }

//                resultsList.Add(itemResult);
//                Thread.Sleep(100);
//            }

//            // Generate Receipt using SharedBuilder
//            var receiptItems = new List<ReceiptItemModel>();
//            foreach (var r in resultsList)
//            {
//                if (r.Success || r.SipApproved)
//                {
//                    receiptItems.Add(new ReceiptItemModel
//                    {
//                        Barcode = r.Barcode,
//                        Title = r.Title,
//                        StatusLine = r.DueDate != DateTime.MinValue
//                            ? $"Due: {r.DueDate:dd-MM-yyyy}"
//                            : "Due: Date Not Returned"
//                    });
//                }
//            }

//            string finalReceipt = SharedReceiptBuilder.Build("Check out", sessionStart, patronId, patronName, receiptItems);
//            checkoutLogger.Info($"--- CheckOut Batch Complete | Processed: {tagsToProcess.Count} | Success: {receiptItems.Count} ---");

//            return new CheckOutBatchResult
//            {
//                TotalProcessed = tagsToProcess.Count,
//                TotalSuccess = receiptItems.Count,
//                TotalFailed = resultsList.Count - receiptItems.Count,
//                Results = resultsList,
//                ReceiptText = finalReceipt
//            };
//        }

//        // ─────────────────────────────────────────────────────────────────────
//        // Core per-tag logic
//        // ─────────────────────────────────────────────────────────────────────
//        public static CheckOutItemResult ProcessSingleTag1(string patronId, dynamic tag, SIP_Socket sipClient)
//        {
//            string barcode = tag?.Barcode?.ToString();
//            string epcHex = tag?.EpcHex?.ToString();

//            if (string.IsNullOrWhiteSpace(barcode))
//                throw new InvalidTagDataException("Tag is missing a barcode value.");

//            var req = new SIPtype.T_SC_Checkout
//            {
//                Header = "11",
//                SCRenewalPolicy = false,
//                NoBlock = false,
//                TransactionDate = DateTime.Now,
//                NbDueDate = DateTime.Now, // Let SIP dictate the date
//                InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
//                PatronIdentifier = patronId,
//                ItemIdentifier = barcode,
//                TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? "",
//                Cancel = false
//            };

//            var sipResp = new SIPtype.T_ACS_Checkout();
//            bool sipOk;

//            try
//            {
//                sipOk = sipClient.SC_Checkout(req, ref sipResp);
//            }
//            catch (TimeoutException ex)
//            {
//                throw new SipNetworkException(barcode, "SIP2 connection timed out.", ex);
//            }
//            catch (Exception ex)
//            {
//                throw new SipNetworkException(barcode, $"SIP2 socket error: {ex.Message}", ex);
//            }

//            if (!sipOk)
//                throw new SipNetworkException(barcode, "SIP2 call returned false (network/protocol failure).");

//            if (!sipResp.OK)
//                throw new SipCheckoutDeniedException(barcode, sipResp.ScreenMessage ?? "No reason provided by library system.");

//            // ==========================================
//            // CAPTURE DUE DATE FROM SIP SERVER
//            // ==========================================
//            DateTime finalDueDate = sipResp.DueDate;

//            if (finalDueDate <= DateTime.MinValue)
//            {
//                int fallbackDays = int.TryParse(ConfigurationManager.AppSettings["RenewDays"], out int days) ? days : 14;
//                finalDueDate = DateTime.Now.AddDays(fallbackDays);
//            }

//            // SIP2 approved — rewrite RFID to Disarmed (00)
//            if (string.IsNullOrWhiteSpace(epcHex))
//            {
//                checkoutLogger.Warn($"[CHECKOUT] ⚠ {barcode} — SIP2 OK but EpcHex is empty; RFID tag not updated.");
//                return new CheckOutItemResult
//                {
//                    Barcode = barcode,
//                    Success = true,
//                    SipApproved = true,
//                    RfidRewriteSuccess = false,
//                    Title = sipResp.TitleIdentifier,
//                    ErrorCode = CheckOutErrorCode.RfidNoEpc,
//                    ScreenMessage = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage) ? sipResp.ScreenMessage : $"'{sipResp.TitleIdentifier}' has been checked out. Note: security tag could not be updated.",
//                    TechnicalDetail = "EpcHex was null or empty; RFID write skipped.",
//                    DueDate = finalDueDate
//                };
//            }

//            bool rfidOk = false;
//            string rfidErrorDetail = "WriteEpcToSpecificTag failed to write.";

//            // USE CASE: Attempt to write the disarm command to the physical RFID tag exactly once.
//            try
//            {
//                string newEpc = RfidController.PadEpcHex(RfidController.BuildEpcAsciiHex(barcode, "00"));
//                rfidOk = RfidController.WriteEpcToSpecificTag(epcHex, newEpc);

//                if (rfidOk)
//                {
//                    checkoutLogger.Info($"[RFID DISARMED] Security disarmed successfully for Barcode: {barcode}");
//                }
//                else
//                {
//                    checkoutLogger.Warn($"[RFID WRITE FAILED] Failed to disarm Barcode: {barcode}");
//                }
//            }
//            catch (Exception ex)
//            {
//                rfidErrorDetail = ex.Message;
//                checkoutLogger.Warn($"[RFID WRITE ERROR] Exception disarming Barcode: {barcode} | {ex.Message}");
//            }

//            if (!rfidOk)
//            {
//                checkoutLogger.Warn($"[CHECKOUT] ⚠ {barcode} — SIP2 OK but RFID rewrite failed.");
//                return new CheckOutItemResult
//                {
//                    Barcode = barcode,
//                    Success = false,
//                    SipApproved = true,
//                    RfidRewriteSuccess = false,
//                    Title = sipResp.TitleIdentifier,
//                    ErrorCode = CheckOutErrorCode.RfidWriteFailed,
//                    ScreenMessage = "Checkout approved, but security tag failed to disarm. Please see staff.",
//                    TechnicalDetail = rfidErrorDetail,
//                    DueDate = finalDueDate
//                };
//            }

//            checkoutLogger.Info($"[CHECKOUT] ✓ {barcode} — SIP2 OK + RFID rewritten to 00");

//            return new CheckOutItemResult
//            {
//                Barcode = barcode,
//                Success = true,
//                SipApproved = true,
//                RfidRewriteSuccess = true,
//                Title = sipResp.TitleIdentifier,
//                ErrorCode = CheckOutErrorCode.Success,
//                ScreenMessage = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage) ? sipResp.ScreenMessage : $"'{sipResp.TitleIdentifier}' has been checked out successfully.",
//                DueDate = finalDueDate
//            };
//        }


//        public static CheckOutItemResult ProcessSingleTag(
//    string patronId,
//    dynamic tag,
//    SIP_Socket sipClient)
//        {
//            string barcode = tag?.Barcode?.ToString();
//            string epcHex = tag?.EpcHex?.ToString();

//            if (string.IsNullOrWhiteSpace(barcode))
//                throw new InvalidTagDataException("Tag is missing a barcode value.");

//            var req = new SIPtype.T_SC_Checkout
//            {
//                Header = "11",
//                SCRenewalPolicy = false,
//                NoBlock = false,
//                TransactionDate = DateTime.Now,
//                NbDueDate = DateTime.Now, // Let SIP dictate the date
//                InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
//                PatronIdentifier = patronId,
//                ItemIdentifier = barcode,
//                TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? "",
//                Cancel = false
//            };

//            var sipResp = new SIPtype.T_ACS_Checkout();
//            bool sipOk;

//            try
//            {
//                sipOk = sipClient.SC_Checkout(req, ref sipResp);
//            }
//            catch (TimeoutException ex)
//            {
//                throw new SipNetworkException(barcode, "SIP2 connection timed out.", ex);
//            }
//            catch (Exception ex)
//            {
//                throw new SipNetworkException(barcode, $"SIP2 socket error: {ex.Message}", ex);
//            }

//            if (!sipOk)
//                throw new SipNetworkException(barcode, "SIP2 call returned false (network/protocol failure).");

//            if (!sipResp.OK)
//                throw new SipCheckoutDeniedException(barcode, sipResp.ScreenMessage ?? "No reason provided by library system.");

//            // ==========================================
//            // CAPTURE DUE DATE FROM SIP SERVER
//            // ==========================================
//            DateTime finalDueDate = sipResp.DueDate;

//            if (finalDueDate <= DateTime.MinValue)
//            {
//                int fallbackDays = int.TryParse(ConfigurationManager.AppSettings["RenewDays"], out int days) ? days : 14;
//                finalDueDate = DateTime.Now.AddDays(fallbackDays);
//            }

//            // ==========================================
//            // EFMTS SURGICAL RFID REWRITE LOGIC
//            // ==========================================

//            bool rfidOk = false;
//            string rfidErrorDetail = "WriteEpcToSpecificTag failed to write.";

//            // EFMTS requirement: EPC must be exactly 32 chars to safely slice the middle barcode out
//            if (string.IsNullOrWhiteSpace(epcHex) || epcHex.Length != 32)
//            {
//                checkoutLogger.Warn($"[CHECKOUT] ⚠ {barcode} — SIP2 OK but EpcHex is empty or invalid length; RFID skipped.");
//                return new CheckOutItemResult
//                {
//                    Barcode = barcode,
//                    Success = true,
//                    SipApproved = true,
//                    RfidRewriteSuccess = false,
//                    Title = sipResp.TitleIdentifier,
//                    ErrorCode = CheckOutErrorCode.RfidNoEpc,
//                    ScreenMessage = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage) ? sipResp.ScreenMessage : $"'{sipResp.TitleIdentifier}' has been checked out. Note: security tag could not be updated.",
//                    TechnicalDetail = $"EpcHex invalid (Length: {epcHex?.Length ?? 0}); skipped.",
//                    DueDate = finalDueDate
//                };
//            }

//            // USE CASE: Attempt to surgically write the disarm command to the physical RFID tag
//            try
//            {
//                string frontHex = epcHex.Substring(0, 4);
//                string middleHex = epcHex.Substring(4, 24); // Untouched Barcode
//                string backHex = epcHex.Substring(28, 4);

//                if (RfidController.SecurityMode == "Front" || RfidController.SecurityMode == "Both")
//                    frontHex = RfidController.AsciiToHex(RfidController.CheckoutFront);

//                if (RfidController.SecurityMode == "Back" || RfidController.SecurityMode == "Both")
//                    backHex = RfidController.AsciiToHex(RfidController.CheckoutBack);

//                string newEpcHexPayload = frontHex + middleHex + backHex;

//                rfidOk = RfidController.WriteEpcToSpecificTag(epcHex, newEpcHexPayload);

//                if (rfidOk)
//                {
//                    checkoutLogger.Info($"[RFID DISARMED] Security disarmed successfully for Barcode: {barcode}");
//                }
//                else
//                {
//                    checkoutLogger.Warn($"[RFID WRITE FAILED] Failed to disarm Barcode: {barcode}");
//                }
//            }
//            catch (Exception ex)
//            {
//                rfidErrorDetail = ex.Message;
//                checkoutLogger.Warn($"[RFID WRITE ERROR] Exception disarming Barcode: {barcode} | {ex.Message}");
//            }

//            if (!rfidOk)
//            {
//                checkoutLogger.Warn($"[CHECKOUT] ⚠ {barcode} — SIP2 OK but RFID rewrite failed.");
//                return new CheckOutItemResult
//                {
//                    Barcode = barcode,
//                    Success = false,
//                    SipApproved = true,
//                    RfidRewriteSuccess = false,
//                    Title = sipResp.TitleIdentifier,
//                    ErrorCode = CheckOutErrorCode.RfidWriteFailed,
//                    ScreenMessage = "Checkout approved, but security tag failed to disarm. Please see staff.",
//                    TechnicalDetail = rfidErrorDetail,
//                    DueDate = finalDueDate
//                };
//            }

//            checkoutLogger.Info($"[CHECKOUT] ✓ {barcode} — SIP2 OK + RFID rewritten successfully");

//            return new CheckOutItemResult
//            {
//                Barcode = barcode,
//                Success = true,
//                SipApproved = true,
//                RfidRewriteSuccess = true,
//                Title = sipResp.TitleIdentifier,
//                ErrorCode = CheckOutErrorCode.Success,
//                ScreenMessage = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage) ? sipResp.ScreenMessage : $"'{sipResp.TitleIdentifier}' has been checked out successfully.",
//                DueDate = finalDueDate
//            };
//        }
//        private static string TryGetBarcode(dynamic tag)
//        {
//            try { return tag?.Barcode?.ToString(); }
//            catch { return null; }
//        }
//    }

//    // ─────────────────────────────────────────────────────────────────────────
//    // Inline Processing Manager (Producer-Consumer Queue)
//    // ─────────────────────────────────────────────────────────────────────────
//    public class InlineCheckoutManager : IDisposable
//    {
//        // Thread-safe alternative to HashSet
//        private readonly ConcurrentDictionary<string, bool> _processedBarcodes = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

//        // Thread-safe Queue
//        private readonly BlockingCollection<dynamic> _checkoutQueue = new BlockingCollection<dynamic>();
//        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();

//        private readonly SIP_Socket _sipClient;
//        private readonly string _patronId;

//        // Event to tell the UI when a single book finishes processing
//        public event EventHandler<CheckOutItemResult> OnItemProcessed;

//        public InlineCheckoutManager(string patronId, SIP_Socket sipClient)
//        {
//            _patronId = patronId;
//            _sipClient = sipClient;

//            // Start the background worker immediately
//            Task.Run(() => ProcessQueueAsync());
//        }

//        // =================================================================
//        // 1. THE PRODUCER: Call this EXACTLY when the RFID fires a read event
//        // =================================================================
//        public void EnqueueTag(dynamic tag)
//        {
//            string barcode = TryGetBarcode(tag);
//            if (string.IsNullOrWhiteSpace(barcode)) return;

//            // TryAdd returns true ONLY if the barcode wasn't already in the dictionary
//            if (_processedBarcodes.TryAdd(barcode, true))
//            {
//                // Instantly push to the processing queue and return control to the RFID reader
//                _checkoutQueue.Add(tag);
//            }
//        }

//        // =================================================================
//        // 2. THE CONSUMER: Runs on a background thread, strictly sequential
//        // =================================================================
//        private void ProcessQueueAsync()
//        {
//            try
//            {
//                // GetConsumingEnumerable() waits for new items and yields them sequentially
//                foreach (var tag in _checkoutQueue.GetConsumingEnumerable(_cancellation.Token))
//                {
//                    CheckOutItemResult result;
//                    try
//                    {
//                        // Safely processes one tag at a time, ensuring SIP doesn't get flooded
//                        result = CheckOutService.ProcessSingleTag(_patronId, tag, _sipClient);
//                    }
//                    catch (Exception ex)
//                    {
//                        string bc = TryGetBarcode(tag) ?? "Unknown";
//                        result = new CheckOutItemResult
//                        {
//                            Barcode = bc,
//                            Success = false,
//                            ErrorCode = CheckOutErrorCode.UnexpectedError,
//                            ScreenMessage = "Failed to process item.",
//                            TechnicalDetail = ex.Message,
//                            DueDate = DateTime.MinValue
//                        };
//                    }

//                    // Fire the event back to the UI (Form) so it can update the DataGridView instantly
//                    OnItemProcessed?.Invoke(this, result);
//                }
//            }
//            catch (OperationCanceledException)
//            {
//                // Normal shutdown
//            }
//        }

//        public void StopAndCleanup()
//        {
//            _checkoutQueue.CompleteAdding();
//            _cancellation.Cancel();
//        }

//        public void Dispose()
//        {
//            StopAndCleanup();
//            _checkoutQueue.Dispose();
//            _cancellation.Dispose();
//        }

//        private static string TryGetBarcode(dynamic tag)
//        {
//            try { return tag?.Barcode?.ToString(); }
//            catch { return null; }
//        }
//    }
//}



//working code 
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;

namespace UHF_RRU18_Tagging
{
    // ─────────────────────────────────────────────────────────────────────────
    // Custom exception types
    // ─────────────────────────────────────────────────────────────────────────

    public class SipNetworkException : Exception
    {
        public string Barcode { get; }
        public SipNetworkException(string barcode, string message, Exception inner = null)
            : base(message, inner) { Barcode = barcode; }
    }

    public class SipCheckoutDeniedException : Exception
    {
        public string Barcode { get; }
        public string SipMessage { get; }
        public SipCheckoutDeniedException(string barcode, string sipMessage)
            : base($"SIP2 denied checkout for '{barcode}': {sipMessage}")
        { Barcode = barcode; SipMessage = sipMessage; }
    }

    public class RfidWriteException : Exception
    {
        public string Barcode { get; }
        public string EpcHex { get; }
        public RfidWriteException(string barcode, string epcHex, string message, Exception inner = null)
            : base(message, inner) { Barcode = barcode; EpcHex = epcHex; }
    }

    public class InvalidTagDataException : Exception
    {
        public InvalidTagDataException(string message) : base(message) { }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Error-code constants
    // ─────────────────────────────────────────────────────────────────────────
    public static class CheckOutErrorCode
    {
        public const string Success = "SUCCESS";
        public const string SipNetwork = "SIP_NETWORK_FAILURE";
        public const string SipTimeout = "SIP_TIMEOUT";
        public const string SipDenied = "SIP_CHECKOUT_DENIED";
        public const string SipItemNotFound = "SIP_ITEM_NOT_FOUND";
        public const string SipPatronInvalid = "SIP_PATRON_INVALID";
        public const string SipItemOnHold = "SIP_ITEM_ON_HOLD";
        public const string SipItemCheckedOut = "SIP_ITEM_ALREADY_CHECKED_OUT";
        public const string SipItemLost = "SIP_ITEM_LOST_OR_MISSING";
        public const string RfidWriteFailed = "RFID_WRITE_FAILED";
        public const string RfidNoEpc = "RFID_NO_EPC_HEX";
        public const string InvalidInput = "INVALID_TAG_DATA";
        public const string UnexpectedError = "UNEXPECTED_ERROR";
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Main service
    // ─────────────────────────────────────────────────────────────────────────
    public static class CheckOutService
    {
        private static readonly Logger checkoutLogger = LogManager.GetLogger("checkoutLogger");
        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

        private static readonly ConcurrentDictionary<string, (DateTime Expiry, CheckOutItemResult Data)> _checkOutCache =
             new ConcurrentDictionary<string, (DateTime, CheckOutItemResult)>();

        // USE CASE: Processes a batch of RFID tags for checkout. Filters duplicates, handles explicit SIP rejections, disarms tags, and AUTO-EMAILS the receipt.
        public static CheckOutBatchResult ProcessCheckOut(
            string patronId,
            string patronName,
            List<dynamic> tagsToProcess,
            SIP_Socket sipClient)
        {
            var sessionStart = DateTime.Now;
            var resultsList = new List<CheckOutItemResult>();
            var processedBarcodes = new HashSet<string>();

            checkoutLogger.Info($"--- Starting CheckOut Batch for Patron: {patronId} | Tags Received: {tagsToProcess.Count} ---");

            foreach (var tag in tagsToProcess)
            {
                string bcCheck = TryGetBarcode(tag);
                if (string.IsNullOrWhiteSpace(bcCheck)) continue;

                // 1. INTRA-BATCH DUPLICATE FILTER
                if (!processedBarcodes.Add(bcCheck))
                {
                    checkoutLogger.Info($"[DUPLICATE TAG SKIPPED] Barcode: {bcCheck}");
                    continue;
                }

                // 2. CROSS-BATCH CACHE CHECK
                if (_checkOutCache.TryGetValue(bcCheck, out var cached) && cached.Expiry > DateTime.Now)
                {
                    checkoutLogger.Info($"[CACHE HIT] Barcode: {bcCheck} - Skipping SIP2 Request");
                    resultsList.Add(cached.Data);
                    continue;
                }

                CheckOutItemResult itemResult;
                try
                {
                    itemResult = ProcessSingleTag(patronId, tag, sipClient);
                }
                catch (InvalidTagDataException ex)
                {
                    errorLogger.Warn($"[INVALID TAG] Barcode: {bcCheck} | {ex.Message}");
                    itemResult = new CheckOutItemResult { Barcode = bcCheck, Success = false, ErrorCode = CheckOutErrorCode.InvalidInput, ScreenMessage = "Invalid tag data. Please scan manually.", TechnicalDetail = ex.Message, DueDate = DateTime.MinValue };
                }
                catch (SipNetworkException ex)
                {
                    errorLogger.Warn($"[CHECKOUT FAILED] SIP Network Failure for Barcode: {bcCheck}. Detail: {ex.Message}");
                    itemResult = new CheckOutItemResult { Barcode = bcCheck, Success = false, ErrorCode = ex.Message.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0 ? CheckOutErrorCode.SipTimeout : CheckOutErrorCode.SipNetwork, ScreenMessage = "Network Error: Could not reach the library system.", TechnicalDetail = ex.ToString(), DueDate = DateTime.MinValue };
                }
                catch (SipCheckoutDeniedException ex)
                {
                    checkoutLogger.Warn($"[CHECKOUT REJECTED] Barcode: {bcCheck} | Raw Reason: {ex.SipMessage}");
                    itemResult = new CheckOutItemResult { Barcode = bcCheck, Success = false, SipApproved = false, ErrorCode = CheckOutErrorCode.SipDenied, ScreenMessage = string.IsNullOrWhiteSpace(ex.SipMessage) ? "Checkout denied by library system." : ex.SipMessage, TechnicalDetail = "SIP2 returned OK = 0", DueDate = DateTime.MinValue };
                }
                catch (Exception ex)
                {
                    errorLogger.Error(ex, $"[CHECKOUT UNEXPECTED ERROR] Barcode: {bcCheck}");
                    itemResult = new CheckOutItemResult { Barcode = bcCheck, Success = false, ErrorCode = CheckOutErrorCode.UnexpectedError, ScreenMessage = "An unexpected error occurred processing this item.", TechnicalDetail = ex.ToString(), DueDate = DateTime.MinValue };
                }

                if (!string.IsNullOrWhiteSpace(itemResult.Barcode) && (itemResult.Success || itemResult.SipApproved))
                {
                    _checkOutCache[itemResult.Barcode] = (DateTime.Now.AddSeconds(30), itemResult);
                }

                resultsList.Add(itemResult);
                Thread.Sleep(100);
            }

            // Generate Receipt using SharedBuilder
            var receiptItems = new List<ReceiptItemModel>();
            foreach (var r in resultsList)
            {
                if (r.Success || r.SipApproved)
                {
                    receiptItems.Add(new ReceiptItemModel
                    {
                        Barcode = r.Barcode,
                        Title = r.Title,
                        StatusLine = r.DueDate != DateTime.MinValue ? $"Due: {r.DueDate:dd-MM-yyyy}" : "Due: Date Not Returned"
                    });
                }
            }

            string finalReceipt = SharedReceiptBuilder.Build("Check out", sessionStart, patronId, patronName, receiptItems);
            checkoutLogger.Info($"--- CheckOut Batch Complete | Processed: {tagsToProcess.Count} | Success: {receiptItems.Count} ---");
            // =========================================================
            // 🚨 SAVE CHECKOUTS TO GLOBAL BUFFER FOR UI BUTTONS 🚨
            // =========================================================
            if (!string.IsNullOrWhiteSpace(patronId))
            {
                if (receiptItems.Count > 0)
                {
                    try
                    {
                        dynamic pInfo = PatronInfoService.ProcessPatronInfo(patronId, sipClient);
                        if (pInfo != null && pInfo.Success == true)
                        {
                            var invoiceItems = new List<InvoiceItem>();
                            DateTime targetDueDate = DateTime.Now;

                            foreach (var r in resultsList)
                            {
                                if (r.Success || r.SipApproved)
                                {
                                    invoiceItems.Add(new InvoiceItem
                                    {
                                        Epc = r.Barcode,
                                        Title = r.Title ?? "Unknown Title",
                                        Author = "",
                                        Rate = 0,
                                        Qty = 1,
                                        Status = "VALID", // Checkout Status
                                        IssueDate = DateTime.Now.ToString("dd-MM-yyyy"),
                                        DueDate = r.DueDate != DateTime.MinValue ? r.DueDate.ToString("dd-MM-yyyy") : "N/A"
                                    });

                                    if (r.DueDate > targetDueDate) targetDueDate = r.DueDate;
                                }
                            }

                            Program.PendingInvoices[patronId] = (targetDueDate, invoiceItems, patronName);
                            checkoutLogger.Info($"[CHECKOUT] PendingInvoices saved: {invoiceItems.Count} item(s) for Patron: {patronId}");
                        }
                    }
                    catch (Exception ex)
                    {
                        errorLogger.Error(ex, $"[CHECKOUT EMAIL] Failed to save pending invoice logic.");
                    }
                }
                else
                {
                    // 🚨 FIX: If everything failed, explicitly wipe any old data for this patron
                    Program.PendingInvoices.TryRemove(patronId, out _);
                    checkoutLogger.Info($"[CHECKOUT] All items failed. Cleared PendingInvoices for Patron: {patronId} to prevent stale receipts.");
                }
            }
            // =========================================================
            return new CheckOutBatchResult
            {
                TotalProcessed = tagsToProcess.Count,
                TotalSuccess = receiptItems.Count,
                TotalFailed = resultsList.Count - receiptItems.Count,
                Results = resultsList,
                ReceiptText = finalReceipt
            };
        }
        public static CheckOutItemResult ProcessSingleTag(string patronId, dynamic tag, SIP_Socket sipClient)
        {
            // ... [Keep your entire ProcessSingleTag exactly as it currently is] ...
            string barcode = tag?.Barcode?.ToString();
            string epcHex = tag?.EpcHex?.ToString();

            if (string.IsNullOrWhiteSpace(barcode))
                throw new InvalidTagDataException("Tag is missing a barcode value.");

            var req = new SIPtype.T_SC_Checkout
            {
                Header = "11",
                SCRenewalPolicy = false,
                NoBlock = false,
                TransactionDate = DateTime.Now,
                NbDueDate = DateTime.Now,
                InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
                PatronIdentifier = patronId,
                ItemIdentifier = barcode,
                TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? "",
                Cancel = false
            };

            var sipResp = new SIPtype.T_ACS_Checkout();
            bool sipOk;

            try { sipOk = sipClient.SC_Checkout(req, ref sipResp); }
            catch (TimeoutException ex) { throw new SipNetworkException(barcode, "SIP2 connection timed out.", ex); }
            catch (Exception ex) { throw new SipNetworkException(barcode, $"SIP2 socket error: {ex.Message}", ex); }

            if (!sipOk) throw new SipNetworkException(barcode, "SIP2 call returned false (network/protocol failure).");
            if (!sipResp.OK) throw new SipCheckoutDeniedException(barcode, sipResp.ScreenMessage ?? "No reason provided by library system.");

            DateTime finalDueDate = sipResp.DueDate;
            if (finalDueDate <= DateTime.MinValue)
            {
                int fallbackDays = int.TryParse(ConfigurationManager.AppSettings["RenewDays"], out int days) ? days : 14;
                finalDueDate = DateTime.Now.AddDays(fallbackDays);
            }

            bool rfidOk = false;
            string rfidErrorDetail = "WriteEpcToSpecificTag failed to write.";

            if (string.IsNullOrWhiteSpace(epcHex) || epcHex.Length != 32)
            {
                checkoutLogger.Warn($"[CHECKOUT] ⚠ {barcode} — SIP2 OK but EpcHex is empty or invalid length; RFID skipped.");
                return new CheckOutItemResult
                {
                    Barcode = barcode,
                    Success = true,
                    SipApproved = true,
                    RfidRewriteSuccess = false,
                    Title = sipResp.TitleIdentifier,
                    ErrorCode = CheckOutErrorCode.RfidNoEpc,
                    ScreenMessage = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage) ? sipResp.ScreenMessage : $"'{sipResp.TitleIdentifier}' has been checked out. Note: security tag could not be updated.",
                    TechnicalDetail = $"EpcHex invalid (Length: {epcHex?.Length ?? 0}); skipped.",
                    DueDate = finalDueDate
                };
            }

            try
            {
                string frontHex = epcHex.Substring(0, 4);
                string middleHex = epcHex.Substring(4, 24);
                string backHex = epcHex.Substring(28, 4);

                if (RfidController.SecurityMode == "Front" || RfidController.SecurityMode == "Both")
                    frontHex = RfidController.AsciiToHex(RfidController.CheckoutFront);

                if (RfidController.SecurityMode == "Back" || RfidController.SecurityMode == "Both")
                    backHex = RfidController.AsciiToHex(RfidController.CheckoutBack);

                string newEpcHexPayload = frontHex + middleHex + backHex;
                rfidOk = RfidController.WriteEpcToSpecificTag(epcHex, newEpcHexPayload);

                if (rfidOk) checkoutLogger.Info($"[RFID DISARMED] Security disarmed successfully for Barcode: {barcode}");
                else checkoutLogger.Warn($"[RFID WRITE FAILED] Failed to disarm Barcode: {barcode}");
            }
            catch (Exception ex)
            {
                rfidErrorDetail = ex.Message;
                checkoutLogger.Warn($"[RFID WRITE ERROR] Exception disarming Barcode: {barcode} | {ex.Message}");
            }

            if (!rfidOk)
            {
                checkoutLogger.Warn($"[CHECKOUT] ⚠ {barcode} — SIP2 OK but RFID rewrite failed.");
                return new CheckOutItemResult
                {
                    Barcode = barcode,
                    Success = false,
                    SipApproved = true,
                    RfidRewriteSuccess = false,
                    Title = sipResp.TitleIdentifier,
                    ErrorCode = CheckOutErrorCode.RfidWriteFailed,
                    ScreenMessage = "Checkout approved, but security tag failed to disarm. Please see staff.",
                    TechnicalDetail = rfidErrorDetail,
                    DueDate = finalDueDate
                };
            }

            checkoutLogger.Info($"[CHECKOUT] ✓ {barcode} — SIP2 OK + RFID rewritten successfully");
            return new CheckOutItemResult
            {
                Barcode = barcode,
                Success = true,
                SipApproved = true,
                RfidRewriteSuccess = true,
                Title = sipResp.TitleIdentifier,
                ErrorCode = CheckOutErrorCode.Success,
                ScreenMessage = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage) ? sipResp.ScreenMessage : $"'{sipResp.TitleIdentifier}' has been checked out successfully.",
                DueDate = finalDueDate
            };
        }

        private static string TryGetBarcode(dynamic tag)
        {
            try { return tag?.Barcode?.ToString(); }
            catch { return null; }
        }
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Inline Processing Manager (Producer-Consumer Queue)
    // ─────────────────────────────────────────────────────────────────────────
    public class InlineCheckoutManager : IDisposable
    {
        // Thread-safe alternative to HashSet
        private readonly ConcurrentDictionary<string, bool> _processedBarcodes = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        // Thread-safe Queue
        private readonly BlockingCollection<dynamic> _checkoutQueue = new BlockingCollection<dynamic>();
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();

        private readonly SIP_Socket _sipClient;
        private readonly string _patronId;

        // Event to tell the UI when a single book finishes processing
        public event EventHandler<CheckOutItemResult> OnItemProcessed;

        public InlineCheckoutManager(string patronId, SIP_Socket sipClient)
        {
            _patronId = patronId;
            _sipClient = sipClient;

            // Start the background worker immediately
            Task.Run(() => ProcessQueueAsync());
        }

        // =================================================================
        // 1. THE PRODUCER: Call this EXACTLY when the RFID fires a read event
        // =================================================================
        public void EnqueueTag(dynamic tag)
        {
            string barcode = TryGetBarcode(tag);
            if (string.IsNullOrWhiteSpace(barcode)) return;

            // TryAdd returns true ONLY if the barcode wasn't already in the dictionary
            if (_processedBarcodes.TryAdd(barcode, true))
            {
                // Instantly push to the processing queue and return control to the RFID reader
                _checkoutQueue.Add(tag);
            }
        }

        // =================================================================
        // 2. THE CONSUMER: Runs on a background thread, strictly sequential
        // =================================================================
        private void ProcessQueueAsync()
        {
            try
            {
                // GetConsumingEnumerable() waits for new items and yields them sequentially
                foreach (var tag in _checkoutQueue.GetConsumingEnumerable(_cancellation.Token))
                {
                    CheckOutItemResult result;
                    try
                    {
                        // Safely processes one tag at a time, ensuring SIP doesn't get flooded
                        result = CheckOutService.ProcessSingleTag(_patronId, tag, _sipClient);
                    }
                    catch (Exception ex)
                    {
                        string bc = TryGetBarcode(tag) ?? "Unknown";
                        result = new CheckOutItemResult
                        {
                            Barcode = bc,
                            Success = false,
                            ErrorCode = CheckOutErrorCode.UnexpectedError,
                            ScreenMessage = "Failed to process item.",
                            TechnicalDetail = ex.Message,
                            DueDate = DateTime.MinValue
                        };
                    }

                    // Fire the event back to the UI (Form) so it can update the DataGridView instantly
                    OnItemProcessed?.Invoke(this, result);
                }
            }
            catch (OperationCanceledException)
            {
                // Normal shutdown
            }
        }

        public void StopAndCleanup()
        {
            _checkoutQueue.CompleteAdding();
            _cancellation.Cancel();
        }

        public void Dispose()
        {
            StopAndCleanup();
            _checkoutQueue.Dispose();
            _cancellation.Dispose();
        }

        private static string TryGetBarcode(dynamic tag)
        {
            try { return tag?.Barcode?.ToString(); }
            catch { return null; }
        }
    }
}

