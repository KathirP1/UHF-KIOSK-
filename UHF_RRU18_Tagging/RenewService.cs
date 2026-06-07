


//using System;
//using System.Collections.Concurrent;
//using System.Collections.Generic;
//using System.Configuration;
//using System.Linq;
//using System.Threading;
//using NLog;

//namespace UHF_RRU18_Tagging
//{
//    public static class RenewService
//    {
//        private static readonly Logger renewLogger = LogManager.GetLogger("renewLogger");
//        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

//        private static readonly ConcurrentDictionary<string, (DateTime Expiry, RenewItemResult Data)> _renewCache =
//            new ConcurrentDictionary<string, (DateTime, RenewItemResult)>();

//        public static RenewBatchResult ProcessRenew(string patronId, string patronName, List<dynamic> tagsToProcess, SIP_Socket sipClient)
//        {
//            var sessionStart = DateTime.Now;
//            var resultsList = new List<RenewItemResult>();

//            renewLogger.Info($"--- Starting Renew Batch for Patron: {patronId} | Items: {tagsToProcess.Count} ---");

//            foreach (var tag in tagsToProcess)
//            {
//                string barcode = tag.Barcode?.ToString();
//                if (string.IsNullOrWhiteSpace(barcode)) continue;

//                if (_renewCache.TryGetValue(barcode, out var cachedItem) && cachedItem.Expiry > DateTime.Now)
//                {
//                    renewLogger.Info($"[CACHE HIT] Barcode: {barcode}");
//                    resultsList.Add(cachedItem.Data);
//                    continue;
//                }

//                renewLogger.Info($"Attempting renewal for Barcode: {barcode}");

//                var reqRenew = new SIPtype.T_SC_Renew
//                {
//                    Header = "29",
//                    TransactionDate = DateTime.Now,
//                    // Sending a blank/placeholder due date since we rely on the ACS (SIP server) to tell us the actual new date
//                    NbDueDate = DateTime.Now,
//                    InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
//                    PatronIdentifier = patronId,
//                    ItemIdentifier = barcode,
//                    TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? ""
//                };

//                SIPtype.T_ACS_Renew sipResp = new SIPtype.T_ACS_Renew();

//                bool sipOk = false;
//                try { sipOk = sipClient.SC_Renew(reqRenew, ref sipResp); }
//                catch (Exception ex) { errorLogger.Error(ex, $"[RENEW NETWORK ERROR] Barcode: {barcode}"); }

//                if (!sipOk)
//                {
//                    errorLogger.Warn($"[RENEW FAILED] SIP Network Failure for Barcode: {barcode}");
//                    resultsList.Add(new RenewItemResult
//                    {
//                        Barcode = barcode,
//                        Success = false,
//                        Title = "Unknown",
//                        ScreenMessage = "SIP NETWORK FAILURE",
//                        DueDate = DateTime.MinValue
//                    });
//                    continue;
//                }

//                bool renewGranted = sipResp.OK && sipResp.RenewalOK;

//                // Logs with Date only
//                if (renewGranted)
//                    renewLogger.Info($"[RENEW SUCCESS] Barcode: {barcode} | Title: {sipResp.TitleIdentifier} | Due: {sipResp.DueDate:dd-MM-yyyy}");
//                else
//                    renewLogger.Warn($"[RENEW DENIED] Barcode: {barcode} | Reason: {sipResp.ScreenMessage}");

//                var resultObj = new RenewItemResult
//                {
//                    Barcode = barcode,
//                    Success = renewGranted,
//                    Title = sipResp.TitleIdentifier ?? "Unknown Title",
//                    ScreenMessage = sipResp.ScreenMessage ?? (renewGranted ? "Renewed successfully." : "Renewal denied."),
//                    DueDate = sipResp.DueDate // This will now accurately reflect the ACS SIP2 server's date
//                };

//                _renewCache[barcode] = (DateTime.Now.AddSeconds(30), resultObj);
//                resultsList.Add(resultObj);
//                Thread.Sleep(100);
//            }

//            var receiptItems = resultsList.Where(r => r.Success).Select(r => new ReceiptItemModel
//            {
//                Barcode = r.Barcode,
//                Title = r.Title,
//                StatusLine = r.DueDate != DateTime.MinValue
//                    ? $"Due: {r.DueDate:dd-MM-yyyy}"
//                    : "Due: Date Not Returned"
//            }).ToList();

//            string finalReceipt = SharedReceiptBuilder.Build("Renew", sessionStart, patronId, patronName, receiptItems);

//            return new RenewBatchResult
//            {
//                TotalProcessed = tagsToProcess.Count,
//                TotalSuccess = receiptItems.Count,
//                TotalFailed = resultsList.Count - receiptItems.Count,
//                Results = resultsList,
//                ReceiptText = finalReceipt
//            };
//        }
//    }
//}


using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks; // 🚨 Required for the background email thread
using NLog;

namespace UHF_RRU18_Tagging
{
    public static class RenewService
    {
        private static readonly Logger renewLogger = LogManager.GetLogger("renewLogger");
        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

        private static readonly ConcurrentDictionary<string, (DateTime Expiry, RenewItemResult Data)> _renewCache =
            new ConcurrentDictionary<string, (DateTime, RenewItemResult)>();

        public static RenewBatchResult ProcessRenew(string patronId, string patronName, List<dynamic> tagsToProcess, SIP_Socket sipClient)
        {
            var sessionStart = DateTime.Now;
            var resultsList = new List<RenewItemResult>();

            renewLogger.Info($"--- Starting Renew Batch for Patron: {patronId} | Items: {tagsToProcess.Count} ---");

            foreach (var tag in tagsToProcess)
            {
                string barcode = tag.Barcode?.ToString();
                if (string.IsNullOrWhiteSpace(barcode)) continue;

                if (_renewCache.TryGetValue(barcode, out var cachedItem) && cachedItem.Expiry > DateTime.Now)
                {
                    renewLogger.Info($"[CACHE HIT] Barcode: {barcode}");
                    resultsList.Add(cachedItem.Data);
                    continue;
                }

                renewLogger.Info($"Attempting renewal for Barcode: {barcode}");

                var reqRenew = new SIPtype.T_SC_Renew
                {
                    Header = "29",
                    TransactionDate = DateTime.Now,
                    NbDueDate = DateTime.Now,
                    InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
                    PatronIdentifier = patronId,
                    ItemIdentifier = barcode,
                    TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? ""
                };

                SIPtype.T_ACS_Renew sipResp = new SIPtype.T_ACS_Renew();

                bool sipOk = false;
                try { sipOk = sipClient.SC_Renew(reqRenew, ref sipResp); }
                catch (Exception ex) { errorLogger.Error(ex, $"[RENEW NETWORK ERROR] Barcode: {barcode}"); }

                if (!sipOk)
                {
                    errorLogger.Warn($"[RENEW FAILED] SIP Network Failure for Barcode: {barcode}");
                    resultsList.Add(new RenewItemResult
                    {
                        Barcode = barcode,
                        Success = false,
                        Title = "Unknown",
                        ScreenMessage = "SIP NETWORK FAILURE",
                        DueDate = DateTime.MinValue
                    });
                    continue;
                }

                bool renewGranted = sipResp.OK && sipResp.RenewalOK;

                if (renewGranted)
                    renewLogger.Info($"[RENEW SUCCESS] Barcode: {barcode} | Title: {sipResp.TitleIdentifier} | Due: {sipResp.DueDate:dd-MM-yyyy}");
                else
                    renewLogger.Warn($"[RENEW DENIED] Barcode: {barcode} | Reason: {sipResp.ScreenMessage}");

                var resultObj = new RenewItemResult
                {
                    Barcode = barcode,
                    Success = renewGranted,
                    Title = sipResp.TitleIdentifier ?? "Unknown Title",
                    ScreenMessage = sipResp.ScreenMessage ?? (renewGranted ? "Renewed successfully." : "Renewal denied."),
                    DueDate = sipResp.DueDate
                };

                _renewCache[barcode] = (DateTime.Now.AddSeconds(30), resultObj);
                resultsList.Add(resultObj);
                Thread.Sleep(100);
            }

            var receiptItems = resultsList.Where(r => r.Success).Select(r => new ReceiptItemModel
            {
                Barcode = r.Barcode,
                Title = r.Title,
                StatusLine = r.DueDate != DateTime.MinValue
                    ? $"Due: {r.DueDate:dd-MM-yyyy}"
                    : "Due: Date Not Returned"
            }).ToList();

            string finalReceipt = SharedReceiptBuilder.Build("Renew", sessionStart, patronId, patronName, receiptItems);
            renewLogger.Info($"--- Renew Batch Complete | Processed: {tagsToProcess.Count} | Success: {receiptItems.Count} ---");

            // =========================================================
            // 🚨 SAVE RENEWALS TO GLOBAL BUFFER FOR UI BUTTONS 🚨
            // =========================================================
            if (!string.IsNullOrWhiteSpace(patronId))
            {
                if (receiptItems.Count > 0)
                {
                    try
                    {
                        var invoiceItems = new List<InvoiceItem>();
                        DateTime targetDueDate = DateTime.Now;

                        foreach (var r in resultsList)
                        {
                            if (r.Success)
                            {
                                invoiceItems.Add(new InvoiceItem
                                {
                                    Epc = r.Barcode,
                                    Title = r.Title ?? "Unknown Title",
                                    Author = "",
                                    Rate = 0,
                                    Qty = 1,
                                    Status = "RENEWED", // Renew Status
                                    IssueDate = DateTime.Now.ToString("dd-MM-yyyy"),
                                    DueDate = r.DueDate != DateTime.MinValue ? r.DueDate.ToString("dd-MM-yyyy") : "N/A"
                                });

                                if (r.DueDate > targetDueDate) targetDueDate = r.DueDate;
                            }
                        }

                        Program.PendingInvoices[patronId] = (targetDueDate, invoiceItems, patronName);
                        renewLogger.Info($"[RENEW] PendingInvoices saved: {invoiceItems.Count} item(s) for Patron: {patronId}");
                    }
                    catch (Exception ex)
                    {
                        errorLogger.Error(ex, $"[RENEW EMAIL] Failed to save pending invoice logic.");
                    }
                }
                else
                {
                    // 🚨 FIX: If everything failed, explicitly wipe any old data for this patron
                    Program.PendingInvoices.TryRemove(patronId, out _);
                    renewLogger.Info($"[RENEW] All items failed. Cleared PendingInvoices for Patron: {patronId} to prevent stale receipts.");
                }
            }
            // =========================================================
            // =========================================================

            return new RenewBatchResult
            {
                TotalProcessed = tagsToProcess.Count,
                TotalSuccess = receiptItems.Count,
                TotalFailed = resultsList.Count - receiptItems.Count,
                Results = resultsList,
                ReceiptText = finalReceipt
            };
        }
    }
}
