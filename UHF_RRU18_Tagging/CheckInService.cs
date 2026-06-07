



//using System;
//using System.Collections.Concurrent;
//using System.Collections.Generic;
//using System.Configuration;
//using System.Linq;
//using System.Threading;
//using NLog; // Required for deep logging

//namespace UHF_RRU18_Tagging
//{
//    public static class CheckInService
//    {
//        // Setup NLog specific to this service
//        private static readonly Logger checkinLogger = LogManager.GetLogger("checkinLogger");
//        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

//        // Thread-safe cache for cross-batch duplicate prevention
//        private static readonly ConcurrentDictionary<string, (DateTime Expiry, CheckInItemResult Data)> _checkInCache =
//            new ConcurrentDictionary<string, (DateTime, CheckInItemResult)>();

//        // USE CASE: Processes a batch of RFID tags to return (check in) items to the library system via SIP2. Updates the RFID tag memory to re-arm security (FF) and generates a formatted receipt. Includes duplicate filtering and strict SIP rejection handling.
//        public static CheckInBatchResult ProcessCheckIn(
//    string patronId,
//    string patronName,
//    string patronEmail,
//    List<dynamic> tagsToProcess,
//    SIP_Socket sipClient)
//        {
//            var sessionStart = DateTime.Now;
//            var resultsList = new List<CheckInItemResult>();
//            var processedBarcodes = new HashSet<string>(); // NEW: Prevents duplicates within the exact same batch

//            checkinLogger.Info($"--- Starting CheckIn Batch | Tags Received: {tagsToProcess.Count} ---");

//            foreach (var tag in tagsToProcess)
//            {
//                string barcode = TryGetBarcode(tag);
//                string epcHex = tag?.EpcHex?.ToString();

//                if (string.IsNullOrWhiteSpace(barcode)) continue;

//                // 1. INTRA-BATCH DUPLICATE FILTER
//                // If we've already processed this barcode in this specific loop, skip it.
//                if (!processedBarcodes.Add(barcode))
//                {
//                    checkinLogger.Info($"[DUPLICATE TAG SKIPPED] Barcode: {barcode}");
//                    continue;
//                }

//                // 2. CROSS-BATCH CACHE CHECK
//                if (_checkInCache.TryGetValue(barcode, out var cachedItem) && cachedItem.Expiry > DateTime.Now)
//                {
//                    checkinLogger.Info($"[CACHE HIT] Barcode: {barcode} - Skipping SIP2 Request");
//                    resultsList.Add(cachedItem.Data);
//                    continue;
//                }

//                checkinLogger.Info($"Processing Return for Barcode: {barcode}");

//                var reqCheckin = new SIPtype.T_SC_Checkin
//                {
//                    Header = "09",
//                    TransactionDate = DateTime.Now,
//                    ReturnDate = DateTime.Now,
//                    InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
//                    ItemIdentifier = barcode,
//                    TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? "",
//                    Cancel = false
//                };

//                SIPtype.T_ACS_Checkin sipResp = new SIPtype.T_ACS_Checkin();
//                bool sipOk = false;

//                try
//                {
//                    sipOk = sipClient.SC_Checkin(reqCheckin, ref sipResp);
//                }
//                catch (Exception ex)
//                {
//                    errorLogger.Error(ex, $"[SIP NETWORK ERROR] Barcode: {barcode}");
//                }

//                // 3. HANDLE SIP NETWORK FAILURE
//                if (!sipOk)
//                {
//                    errorLogger.Warn($"[CHECKIN FAILED] SIP Network Failure for Barcode: {barcode}");
//                    resultsList.Add(new CheckInItemResult
//                    {
//                        Barcode = barcode,
//                        Success = false,
//                        RfidRewriteSuccess = false,
//                        Title = "Unknown Title",
//                        ScreenMessage = "SIP NETWORK FAILURE"
//                    });
//                    continue;
//                }

//                // 4. HANDLE SIP LOGICAL REJECTION (e.g., "Item not found")
//                if (!sipResp.OK)
//                {
//                    string reason = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage) ? sipResp.ScreenMessage : "Return rejected by library system.";
//                    checkinLogger.Warn($"[CHECKIN REJECTED] Barcode: {barcode} | Reason: {reason}");

//                    resultsList.Add(new CheckInItemResult
//                    {
//                        Barcode = barcode,
//                        Success = false,
//                        RfidRewriteSuccess = false,
//                        Title = sipResp.TitleIdentifier ?? "Unknown Title",
//                        ScreenMessage = reason
//                    });
//                    continue; // Skip the RFID rewrite since the library didn't accept the return
//                }

//                //// 5. REWRITE RFID (Re-arm security to 'FF' with up to 3 retries)
//                //bool rfidRewriteSuccess = false;
//                //if (!string.IsNullOrWhiteSpace(epcHex))
//                //{
//                //    int maxRetries = 3;
//                //    for (int attempt = 1; attempt <= maxRetries; attempt++)
//                //    {
//                //        try
//                //        {
//                //            // "FF" typically denotes Armed/Checked In
//                //            string epcHexPayload = RfidController.PadEpcHex(RfidController.BuildEpcAsciiHex(barcode, "FF"));
//                //            rfidRewriteSuccess = RfidController.WriteEpcToSpecificTag(epcHex, epcHexPayload);

//                //            if (rfidRewriteSuccess)
//                //            {
//                //                checkinLogger.Info($"[RFID ARMED] Security reactivated for Barcode: {barcode} on attempt {attempt}.");
//                //                break; // Exit retry loop on success
//                //            }
//                //            else
//                //            {
//                //                checkinLogger.Warn($"[RFID ARM ATTEMPT FAILED] Hardware failed write for Barcode: {barcode} (Attempt {attempt}/{maxRetries})");
//                //                if (attempt < maxRetries)
//                //                {
//                //                    Thread.Sleep(150); // Pause briefly before retrying
//                //                }
//                //            }
//                //        }
//                //        catch (Exception ex)
//                //        {
//                //            errorLogger.Error(ex, $"[RFID WRITE ERROR] Barcode: {barcode} on attempt {attempt}.");
//                //            if (attempt == maxRetries) throw;
//                //        }
//                //    }

//                //    if (!rfidRewriteSuccess)
//                //    {
//                //        errorLogger.Error($"[RFID WRITE FATAL] Failed to arm tag after {maxRetries} attempts for Barcode: {barcode}");
//                //    }
//                //}
//                bool rfidRewriteSuccess = false;
//                if (!string.IsNullOrWhiteSpace(epcHex) && epcHex.Length == 32)
//                {
//                    string frontHex = epcHex.Substring(0, 4);
//                    string middleHex = epcHex.Substring(4, 24); // Untouched Barcode
//                    string backHex = epcHex.Substring(28, 4);

//                    if (RfidController.SecurityMode == "Front" || RfidController.SecurityMode == "Both")
//                        frontHex = RfidController.AsciiToHex(RfidController.CheckinFront);

//                    if (RfidController.SecurityMode == "Back" || RfidController.SecurityMode == "Both")
//                        backHex = RfidController.AsciiToHex(RfidController.CheckinBack);

//                    string newEpcHexPayload = frontHex + middleHex + backHex;

//                    rfidRewriteSuccess = RfidController.WriteEpcToSpecificTag(epcHex, newEpcHexPayload);

//                    if (rfidRewriteSuccess)
//                        checkinLogger.Info($"[RFID ARMED] Security reactivated for Barcode: {barcode}");
//                    else
//                        errorLogger.Error($"[RFID WRITE FATAL] Failed to arm tag for Barcode: {barcode}");
//                }
//                else
//                {
//                    errorLogger.Warn($"[RFID WRITE SKIPPED] EPC {epcHex} is invalid length for Barcode: {barcode}");
//                }

//                // 6. CREATE SUCCESS RESULT
//                var resultObj = new CheckInItemResult
//                {
//                    Barcode = barcode,
//                    Success = true,
//                    RfidRewriteSuccess = rfidRewriteSuccess,
//                    Title = sipResp.TitleIdentifier ?? "Unknown Title",
//                    ScreenMessage = sipResp.ScreenMessage ?? "Returned successfully."
//                };

//                // 7. SAVE TO CACHE (Expires in 30 seconds)
//                _checkInCache[barcode] = (DateTime.Now.AddSeconds(30), resultObj);

//                resultsList.Add(resultObj);
//                Thread.Sleep(100); // Small buffer to prevent spamming the SIP server
//            }

//            // ── Generate the Receipt ─────────────────────────────────────────
//            // Only successful items go on the printed receipt
//            var receiptItems = resultsList.Where(r => r.Success).Select(r => new ReceiptItemModel
//            {
//                Barcode = r.Barcode,
//                Title = r.Title,
//                StatusLine = "Status: Returned"
//            }).ToList();

//            string finalReceipt = SharedReceiptBuilder.Build("Check In", sessionStart, patronId, patronName, receiptItems);

//            checkinLogger.Info($"--- CheckIn Batch Complete | Processed: {tagsToProcess.Count} | Success: {receiptItems.Count} ---");

//            return new CheckInBatchResult
//            {
//                //TotalProcessed = tagsToProcess.Count,
//                //TotalSuccess = receiptItems.Count,
//                //TotalFailed = resultsList.Count - receiptItems.Count,
//                //Results = resultsList,
//                //ReceiptText = finalReceipt

//                TotalProcessed = tagsToProcess.Count,
//                TotalSuccess = receiptItems.Count,
//                TotalFailed = resultsList.Count - receiptItems.Count,
//                PatronId = patronId,
//                PatronName = patronName,
//                PatronEmail = patronEmail,
//                Results = resultsList,
//                ReceiptText = finalReceipt
//            };
//        }

//        // USE CASE: Safely extracts the barcode string from a dynamic JSON object.
//        private static string TryGetBarcode(dynamic tag)
//        {
//            try { return tag?.Barcode?.ToString(); } catch { return null; }
//        }
//    }
//}

//working code fine tuning

//using System;
//using System.Collections.Concurrent;
//using System.Collections.Generic;
//using System.Configuration;
//using System.Linq;
//using System.Threading;
//using NLog;

//namespace UHF_RRU18_Tagging
//{
//    public static class CheckInService
//    {
//        private static readonly Logger checkinLogger = LogManager.GetLogger("checkinLogger");
//        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

//        private static readonly ConcurrentDictionary<string, (DateTime Expiry, CheckInItemResult Data)> _checkInCache =
//            new ConcurrentDictionary<string, (DateTime, CheckInItemResult)>();

//        // 🚨 REMOVED patronEmail from parameters 🚨
//        public static CheckInBatchResult ProcessCheckIn(
//            string patronId,
//            string patronName,
//            List<dynamic> tagsToProcess,
//            SIP_Socket sipClient)
//        {
//            var sessionStart = DateTime.Now;
//            var resultsList = new List<CheckInItemResult>();
//            var processedBarcodes = new HashSet<string>();

//            // 🚨 NEW: Variable to hold the auto-fetched email
//            string fetchedPatronEmail = "";
//            string fetchedPatronId = patronId; // Fallback to provided ID if available

//            checkinLogger.Info($"--- Starting CheckIn Batch | Tags Received: {tagsToProcess.Count} ---");

//            foreach (var tag in tagsToProcess)
//            {
//                string barcode = TryGetBarcode(tag);
//                string epcHex = tag?.EpcHex?.ToString();

//                if (string.IsNullOrWhiteSpace(barcode)) continue;

//                if (!processedBarcodes.Add(barcode))
//                {
//                    checkinLogger.Info($"[DUPLICATE TAG SKIPPED] Barcode: {barcode}");
//                    continue;
//                }

//                if (_checkInCache.TryGetValue(barcode, out var cachedItem) && cachedItem.Expiry > DateTime.Now)
//                {
//                    checkinLogger.Info($"[CACHE HIT] Barcode: {barcode} - Skipping SIP2 Request");
//                    resultsList.Add(cachedItem.Data);
//                    continue;
//                }

//                checkinLogger.Info($"Processing Return for Barcode: {barcode}");

//                var reqCheckin = new SIPtype.T_SC_Checkin
//                {
//                    Header = "09",
//                    TransactionDate = DateTime.Now,
//                    ReturnDate = DateTime.Now,
//                    InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
//                    ItemIdentifier = barcode,
//                    TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? "",
//                    Cancel = false
//                };

//                SIPtype.T_ACS_Checkin sipResp = new SIPtype.T_ACS_Checkin();
//                bool sipOk = false;

//                try { sipOk = sipClient.SC_Checkin(reqCheckin, ref sipResp); }
//                catch (Exception ex) { errorLogger.Error(ex, $"[SIP NETWORK ERROR] Barcode: {barcode}"); }

//                if (!sipOk)
//                {
//                    errorLogger.Warn($"[CHECKIN FAILED] SIP Network Failure for Barcode: {barcode}");
//                    resultsList.Add(new CheckInItemResult { Barcode = barcode, Success = false, RfidRewriteSuccess = false, Title = "Unknown Title", ScreenMessage = "SIP NETWORK FAILURE" });
//                    continue;
//                }

//                if (!sipResp.OK)
//                {
//                    string reason = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage) ? sipResp.ScreenMessage : "Return rejected by library system.";
//                    checkinLogger.Warn($"[CHECKIN REJECTED] Barcode: {barcode} | Reason: {reason}");

//                    resultsList.Add(new CheckInItemResult { Barcode = barcode, Success = false, RfidRewriteSuccess = false, Title = sipResp.TitleIdentifier ?? "Unknown Title", ScreenMessage = reason });
//                    continue;
//                }

//                // ========================================================================
//                // 🚨 NEW: AUTO-FETCH EMAIL USING THE PATRON ID RETURNED BY SIP CHECKIN 🚨
//                // ========================================================================
//                if (string.IsNullOrWhiteSpace(fetchedPatronEmail) && !string.IsNullOrWhiteSpace(sipResp.PatronIdentifier))
//                {
//                    try
//                    {
//                        fetchedPatronId = sipResp.PatronIdentifier;
//                        checkinLogger.Info($"[CHECKIN] Item belonged to Patron {fetchedPatronId}. Fetching email in background...");

//                        dynamic pInfo = PatronInfoService.ProcessPatronInfo(fetchedPatronId, sipClient);
//                        if (pInfo != null && pInfo.Success == true)
//                        {
//                            fetchedPatronEmail = pInfo.Email ?? "";
//                            if (string.IsNullOrWhiteSpace(patronName)) patronName = pInfo.Name ?? "";
//                            checkinLogger.Info($"[CHECKIN] Auto-fetched email successfully: {fetchedPatronEmail}");
//                        }
//                    }
//                    catch (Exception ex)
//                    {
//                        checkinLogger.Warn($"[CHECKIN] Failed to auto-fetch email for patron {sipResp.PatronIdentifier}: {ex.Message}");
//                    }
//                }
//                // ========================================================================

//                bool rfidRewriteSuccess = false;
//                if (!string.IsNullOrWhiteSpace(epcHex) && epcHex.Length == 32)
//                {
//                    string frontHex = epcHex.Substring(0, 4);
//                    string middleHex = epcHex.Substring(4, 24);
//                    string backHex = epcHex.Substring(28, 4);

//                    if (RfidController.SecurityMode == "Front" || RfidController.SecurityMode == "Both")
//                        frontHex = RfidController.AsciiToHex(RfidController.CheckinFront);

//                    if (RfidController.SecurityMode == "Back" || RfidController.SecurityMode == "Both")
//                        backHex = RfidController.AsciiToHex(RfidController.CheckinBack);

//                    string newEpcHexPayload = frontHex + middleHex + backHex;
//                    rfidRewriteSuccess = RfidController.WriteEpcToSpecificTag(epcHex, newEpcHexPayload);

//                    if (rfidRewriteSuccess) checkinLogger.Info($"[RFID ARMED] Security reactivated for Barcode: {barcode}");
//                    else errorLogger.Error($"[RFID WRITE FATAL] Failed to arm tag for Barcode: {barcode}");
//                }
//                else
//                {
//                    errorLogger.Warn($"[RFID WRITE SKIPPED] EPC {epcHex} is invalid length for Barcode: {barcode}");
//                }

//                var resultObj = new CheckInItemResult
//                {
//                    Barcode = barcode,
//                    Success = true,
//                    RfidRewriteSuccess = rfidRewriteSuccess,
//                    Title = sipResp.TitleIdentifier ?? "Unknown Title",
//                    ScreenMessage = sipResp.ScreenMessage ?? "Returned successfully."
//                };

//                _checkInCache[barcode] = (DateTime.Now.AddSeconds(30), resultObj);
//                resultsList.Add(resultObj);
//                Thread.Sleep(100);
//            }

//            var receiptItems = resultsList.Where(r => r.Success).Select(r => new ReceiptItemModel
//            {
//                Barcode = r.Barcode,
//                Title = r.Title,
//                StatusLine = "Status: Returned"
//            }).ToList();

//            string finalReceipt = SharedReceiptBuilder.Build("Check In", sessionStart, fetchedPatronId, patronName, receiptItems);
//            checkinLogger.Info($"--- CheckIn Batch Complete | Processed: {tagsToProcess.Count} | Success: {receiptItems.Count} ---");

//            return new CheckInBatchResult
//            {
//                TotalProcessed = tagsToProcess.Count,
//                TotalSuccess = receiptItems.Count,
//                TotalFailed = resultsList.Count - receiptItems.Count,

//                // 🚨 RETURN THE AUTO-FETCHED DATA 🚨
//                PatronId = fetchedPatronId,
//                PatronName = patronName,
//                PatronEmail = fetchedPatronEmail,

//                Results = resultsList,
//                ReceiptText = finalReceipt
//            };
//        }

//        private static string TryGetBarcode(dynamic tag)
//        {
//            try { return tag?.Barcode?.ToString(); } catch { return null; }
//        }
//    }
//}



using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks; // 🚨 Required for background email thread
using NLog;

namespace UHF_RRU18_Tagging
{
    public static class CheckInService
    {
        private static readonly Logger checkinLogger = LogManager.GetLogger("checkinLogger");
        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

        private static readonly ConcurrentDictionary<string, (DateTime Expiry, CheckInItemResult Data)> _checkInCache =
            new ConcurrentDictionary<string, (DateTime, CheckInItemResult)>();

        public static CheckInBatchResult ProcessCheckIn(
            string patronId,
            string patronName,
            List<dynamic> tagsToProcess,
            SIP_Socket sipClient)
        {
            var sessionStart = DateTime.Now;
            var resultsList = new List<CheckInItemResult>();
            var processedBarcodes = new HashSet<string>();

            // 🚨 Track successful returns by Patron ID for grouping invoices
            var patronCheckins = new Dictionary<string, List<InvoiceItem>>(StringComparer.OrdinalIgnoreCase);

            string fetchedPatronId = patronId;
            string fetchedPatronName = patronName;
            string fetchedPatronEmail = "";

            checkinLogger.Info($"--- Starting CheckIn Batch | Tags Received: {tagsToProcess.Count} ---");

            foreach (var tag in tagsToProcess)
            {
                string barcode = TryGetBarcode(tag);
                string epcHex = tag?.EpcHex?.ToString();

                if (string.IsNullOrWhiteSpace(barcode)) continue;

                if (!processedBarcodes.Add(barcode))
                {
                    checkinLogger.Info($"[DUPLICATE TAG SKIPPED] Barcode: {barcode}");
                    continue;
                }

                if (_checkInCache.TryGetValue(barcode, out var cachedItem) && cachedItem.Expiry > DateTime.Now)
                {
                    checkinLogger.Info($"[CACHE HIT] Barcode: {barcode} - Skipping SIP2 Request");
                    resultsList.Add(cachedItem.Data);
                    continue;
                }

                checkinLogger.Info($"Processing Return for Barcode: {barcode}");

                // ========================================================================
                // 🚨 1. GET PATRON ID BEFORE CHECK-IN (via ItemInfo)
                // ========================================================================
                string currentItemPatronId = patronId;
                if (string.IsNullOrWhiteSpace(currentItemPatronId))
                {
                    try
                    {
                        // Call ItemInfo to get the current Owner of the book before discharging it
                        var itemInfo = ItemInfoService.ProcessSingleTag(tag, sipClient);
                        if (itemInfo != null && itemInfo.Success && !string.IsNullOrWhiteSpace(itemInfo.Owner))
                        {
                            currentItemPatronId = itemInfo.Owner;
                            checkinLogger.Info($"[CHECKIN] Pre-fetch ItemInfo found Patron ID: {currentItemPatronId} for Barcode: {barcode}");
                        }
                    }
                    catch (Exception ex)
                    {
                        checkinLogger.Warn($"[CHECKIN] Failed to pre-fetch ItemInfo for {barcode}: {ex.Message}");
                    }
                }
                // ========================================================================

                var reqCheckin = new SIPtype.T_SC_Checkin
                {
                    Header = "09",
                    TransactionDate = DateTime.Now,
                    ReturnDate = DateTime.Now,
                    InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
                    ItemIdentifier = barcode,
                    TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? "",
                    Cancel = false
                };

                SIPtype.T_ACS_Checkin sipResp = new SIPtype.T_ACS_Checkin();
                bool sipOk = false;

                try { sipOk = sipClient.SC_Checkin(reqCheckin, ref sipResp); }
                catch (Exception ex) { errorLogger.Error(ex, $"[SIP NETWORK ERROR] Barcode: {barcode}"); }

                if (!sipOk)
                {
                    errorLogger.Warn($"[CHECKIN FAILED] SIP Network Failure for Barcode: {barcode}");
                    resultsList.Add(new CheckInItemResult { Barcode = barcode, Success = false, RfidRewriteSuccess = false, Title = "Unknown Title", ScreenMessage = "SIP NETWORK FAILURE" });
                    continue;
                }

                if (!sipResp.OK)
                {
                    string reason = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage) ? sipResp.ScreenMessage : "Return rejected by library system.";
                    checkinLogger.Warn($"[CHECKIN REJECTED] Barcode: {barcode} | Reason: {reason}");

                    resultsList.Add(new CheckInItemResult { Barcode = barcode, Success = false, RfidRewriteSuccess = false, Title = sipResp.TitleIdentifier ?? "Unknown Title", ScreenMessage = reason });
                    continue;
                }

                // ========================================================================
                // 🚨 2. FALLBACK PATRON ID FROM CHECKIN RESPONSE
                // ========================================================================
                if (string.IsNullOrWhiteSpace(currentItemPatronId) && !string.IsNullOrWhiteSpace(sipResp.PatronIdentifier))
                {
                    currentItemPatronId = sipResp.PatronIdentifier;
                    checkinLogger.Info($"[CHECKIN] SIP Checkin response provided Patron ID: {currentItemPatronId} for Barcode: {barcode}");
                }

                currentItemPatronId = currentItemPatronId ?? ""; // Ensure it's not null for Dictionary grouping

                // If this is the very first patron we found, use it to populate the final API response
                if (string.IsNullOrWhiteSpace(fetchedPatronId) && !string.IsNullOrWhiteSpace(currentItemPatronId))
                {
                    fetchedPatronId = currentItemPatronId;
                }
                // ========================================================================

                bool rfidRewriteSuccess = false;
                if (!string.IsNullOrWhiteSpace(epcHex) && epcHex.Length == 32)
                {
                    string frontHex = epcHex.Substring(0, 4);
                    string middleHex = epcHex.Substring(4, 24);
                    string backHex = epcHex.Substring(28, 4);

                    if (RfidController.SecurityMode == "Front" || RfidController.SecurityMode == "Both")
                        frontHex = RfidController.AsciiToHex(RfidController.CheckinFront);

                    if (RfidController.SecurityMode == "Back" || RfidController.SecurityMode == "Both")
                        backHex = RfidController.AsciiToHex(RfidController.CheckinBack);

                    string newEpcHexPayload = frontHex + middleHex + backHex;
                    rfidRewriteSuccess = RfidController.WriteEpcToSpecificTag(epcHex, newEpcHexPayload);

                    if (rfidRewriteSuccess) checkinLogger.Info($"[RFID ARMED] Security reactivated for Barcode: {barcode}");
                    else errorLogger.Error($"[RFID WRITE FATAL] Failed to arm tag for Barcode: {barcode}");
                }
                else
                {
                    errorLogger.Warn($"[RFID WRITE SKIPPED] EPC {epcHex} is invalid length for Barcode: {barcode}");
                }

                var resultObj = new CheckInItemResult
                {
                    Barcode = barcode,
                    Success = true,
                    RfidRewriteSuccess = rfidRewriteSuccess,
                    Title = sipResp.TitleIdentifier ?? "Unknown Title",
                    ScreenMessage = sipResp.ScreenMessage ?? "Returned successfully."
                };

                // 🚨 3. RECORD SUCCESSFUL ITEM FOR INVOICING 🚨
                if (!patronCheckins.ContainsKey(currentItemPatronId))
                {
                    patronCheckins[currentItemPatronId] = new List<InvoiceItem>();
                }

                patronCheckins[currentItemPatronId].Add(new InvoiceItem
                {
                    Epc = barcode,
                    Title = resultObj.Title,
                    Author = "",
                    Rate = 0,
                    Qty = 1,
                    Status = "RETURNED",
                    IssueDate = "N/A",
                    DueDate = DateTime.Now.ToString("dd-MM-yyyy") // Maps to 'Return Date' on receipt
                });

                _checkInCache[barcode] = (DateTime.Now.AddSeconds(30), resultObj);
                resultsList.Add(resultObj);
                Thread.Sleep(100);
            }

            var receiptItems = resultsList.Where(r => r.Success).Select(r => new ReceiptItemModel
            {
                Barcode = r.Barcode,
                Title = r.Title,
                StatusLine = "Status: Returned"
            }).ToList();

            string finalReceipt = SharedReceiptBuilder.Build("Check In", sessionStart, fetchedPatronId, fetchedPatronName, receiptItems);
            checkinLogger.Info($"--- CheckIn Batch Complete | Processed: {tagsToProcess.Count} | Success: {receiptItems.Count} ---");

            // =========================================================
            // 🚨 4. COMPILE EMAILS BY PATRON AND AUTO-SEND 🚨
            // =========================================================
            foreach (var kvp in patronCheckins)
            {
                string pId = kvp.Key;
                var invoiceItems = kvp.Value;

                if (string.IsNullOrWhiteSpace(pId))
                {
                    checkinLogger.Warn($"[CHECKIN EMAIL] Skipped sending receipt for {invoiceItems.Count} items because no Patron ID could be determined.");
                    continue;
                }

                try
                {
                    string pEmail = "";
                    string pName = pId;
                    decimal currentFines = 0;

                    // Fetch Patron Info to get Email, Name, and Fines
                    dynamic pInfo = PatronInfoService.ProcessPatronInfo(pId, sipClient);
                    if (pInfo != null && pInfo.Success == true)
                    {
                        pEmail = pInfo.Email?.ToString() ?? "";
                        if (!string.IsNullOrWhiteSpace(pInfo.Name?.ToString())) pName = pInfo.Name.ToString();
                        if (pInfo.FineAmount != null) decimal.TryParse(pInfo.FineAmount.ToString(), out currentFines);
                    }

                    // For the frontend response payload (if this is the primary patron we tracked)
                    if (pId == fetchedPatronId)
                    {
                        fetchedPatronName = pName;
                        fetchedPatronEmail = pEmail;
                    }

                    // 🚨 Save to Memory Array 🚨
                    Program.PendingInvoices[pId] = (DateTime.Now, invoiceItems, pName);

                    if (!string.IsNullOrWhiteSpace(pEmail))
                    {
                        var emailReq = new InvoiceEmailRequest
                        {
                            Action = "CHECKIN_RECEIPT",
                            TransactionId = "TXN-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                            PatronId = pId,
                            PatronName = pName,
                            PatronEmail = pEmail,
                            TotalItems = invoiceItems.Count,
                            TotalValue = currentFines, // Passes Outstanding Fines
                            DueDate = DateTime.Now,
                            Items = invoiceItems
                        };

                        // Send email on a BACKGROUND THREAD
                        Task.Run(() =>
                        {
                            try
                            {
                                EmailService.SendInvoiceEmail(emailReq);
                            }
                            catch (Exception e)
                            {
                                checkinLogger.Error($"[EMAIL] Failed to send auto-email: {e.Message}");
                            }
                        });
                    }
                    else
                    {
                        checkinLogger.Warn($"[CHECKIN EMAIL] Skipped: Patron '{pId}' has no email address on file.");
                    }
                }
                catch (Exception ex)
                {
                    errorLogger.Error(ex, $"[CHECKIN EMAIL] Failed to process auto-email logic for Patron {pId}.");
                }
            }
            // =========================================================

            return new CheckInBatchResult
            {
                TotalProcessed = tagsToProcess.Count,
                TotalSuccess = receiptItems.Count,
                TotalFailed = resultsList.Count - receiptItems.Count,

                // RETURN THE AUTO-FETCHED DATA
                PatronId = fetchedPatronId,
                PatronName = fetchedPatronName,
                PatronEmail = fetchedPatronEmail,

                Results = resultsList,
                ReceiptText = finalReceipt
            };
        }

        private static string TryGetBarcode(dynamic tag)
        {
            try { return tag?.Barcode?.ToString(); } catch { return null; }
        }
    }
}