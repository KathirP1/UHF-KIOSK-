






using NLog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace UHF_RRU18_Tagging
{
    // ─────────────────────────────────────────────────────────────────────────
    // Result Models
    // ─────────────────────────────────────────────────────────────────────────
    public class ItemInfoItemResult
    {
        public string Barcode { get; set; }
        public string EpcHex { get; set; }
        public int Flag { get; set; } // 0 = Scanned/Info Success, 2 = Info Failed
        public int Status { get; set; }
        public bool Success { get; set; }
        public string Error { get; set; }
        public string MessageType { get; set; }
        public string Title { get; set; }
        public string Owner { get; set; }

        // 🚨 ADD THESE TWO PROPERTIES HERE 🚨
        public string PatronName { get; set; }
        public string PatronEmail { get; set; }

        public string CirculationStatus { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime RecallDate { get; set; }
        public DateTime HoldPickupDate { get; set; }
        public string PermanentLocation { get; set; }
        public string CurrentLocation { get; set; }
        public string MediaType { get; set; }
        public string FeeType { get; set; }
        public string FeeAmount { get; set; }
        public string CurrencyType { get; set; }
        public string HoldQueueLength { get; set; }
        public string ScreenMessage { get; set; }
    }

    public class ItemInfoBatchResult
    {
        public int TotalProcessed { get; set; }
        public List<ItemInfoItemResult> Results { get; set; }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Main Service
    // ─────────────────────────────────────────────────────────────────────────
    public static class ItemInfoService
    {
        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");
        private static readonly Logger sipLogger = LogManager.GetLogger("checkinLogger");

        // Thread-safe cache to store barcode -> (ExpirationTime, ResponseObject)
        private static readonly ConcurrentDictionary<string, (DateTime Expiry, ItemInfoItemResult Data)> _infoCache =
            new ConcurrentDictionary<string, (DateTime, ItemInfoItemResult)>();

        // USE CASE: Processes a batch of tags for item info. Filters duplicates and utilizes the cache.
        public static ItemInfoBatchResult ProcessItemInfo(List<dynamic> tagsToProcess, SIP_Socket sipClient)
        {
            var resultsList = new List<ItemInfoItemResult>();
            var processedBarcodes = new HashSet<string>();

            foreach (var tag in tagsToProcess)
            {
                string barcode = TryGetBarcode(tag);
                if (string.IsNullOrWhiteSpace(barcode)) continue;

                // 1. INTRA-BATCH DUPLICATE FILTER
                if (!processedBarcodes.Add(barcode))
                {
                    Log.Info($"  [DUPLICATE TAG SKIPPED] Barcode: {barcode}");
                    continue;
                }

                // 2. CROSS-BATCH CACHE CHECK
                if (_infoCache.TryGetValue(barcode, out var cachedItem) && cachedItem.Expiry > DateTime.Now)
                {
                    Log.Info($"  [CACHE HIT] Item Info for Barcode: {barcode} - Skipping SIP2 Request");
                    resultsList.Add(cachedItem.Data);
                    continue;
                }

                // 3. PROCESS SINGLE TAG
                var resultObj = ProcessSingleTag(tag, sipClient);

                // Cache successful results for 30 seconds
                if (resultObj.Success)
                {
                    _infoCache[barcode] = (DateTime.Now.AddSeconds(30), resultObj);
                }

                resultsList.Add(resultObj);
                Thread.Sleep(50); // Small rate-limiting sleep between batch lookups
            }

            return new ItemInfoBatchResult
            {
                TotalProcessed = tagsToProcess.Count,
                Results = resultsList
            };
        }

        // ─────────────────────────────────────────────────────────────────────
        // Core per-tag logic (Public so InlineManager can use it)
        // ─────────────────────────────────────────────────────────────────────
        public static ItemInfoItemResult ProcessSingleTag(dynamic tag, SIP_Socket sipClient)
        {
            string barcode = TryGetBarcode(tag);
            if (string.IsNullOrWhiteSpace(barcode))
            {
                return new ItemInfoItemResult { Success = false, Error = "Missing barcode" };
            }

            Log.Info($"  [ITEM INFO] Requesting details from SIP2 for Barcode: {barcode}");

            var reqItemInfo = new SIPtype.T_SC_ItemInformation
            {
                Header = "17",
                TransactionDate = DateTime.Now,
                InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
                ItemIdentifier = barcode,
                TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? ""
            };

            var sipResp = new SIPtype.T_ACS_ItemInformation();
            bool sipOk = false;

            try
            {
                sipOk = sipClient.SC_ItemInformation(reqItemInfo, ref sipResp);
            }
            catch (Exception ex)
            {
                errorLogger.Error(ex, $"[SIP NETWORK ERROR] Item info request failed for Barcode: {barcode}");
            }

            // HANDLE SIP NETWORK FAILURE
            if (!sipOk)
            {
                Log.Error($"  [ITEM INFO] SIP Network Failure or Timeout for Barcode: {barcode}");
                errorLogger.Error($"SIP Network Failure during ItemInfo request for Barcode: {barcode}");

                return new ItemInfoItemResult
                {
                    Barcode = barcode,
                    Status = 0,
                    Success = false,
                    Error = "SIP NETWORK FAILURE"
                };
            }

            // HANDLE SIP LOGICAL REJECTION / FAILURE
            if (string.IsNullOrWhiteSpace(sipResp.TitleIdentifier) && !string.IsNullOrWhiteSpace(sipResp.ScreenMessage))
            {
                Log.Warn($"  [ITEM INFO] SIP Lookup failed for Barcode: {barcode} | Reason: {sipResp.ScreenMessage}");
                return new ItemInfoItemResult
                {
                    Barcode = barcode,
                    Status = 0,
                    Success = false,
                    Error = sipResp.ScreenMessage
                };
            }

            Log.Success($"  [ITEM INFO] Retrieved successfully for: {sipResp.TitleIdentifier ?? "Unknown Item"}");
            // ==========================================
            // NEW: AUTO-FETCH PATRON EMAIL IF CHECKED OUT
            // ==========================================
            string ownerId = sipResp.Owner ?? "";
            string pName = "";
            string pEmail = "";

            // If the item has an Owner (meaning it is currently checked out to someone)
            if (!string.IsNullOrWhiteSpace(ownerId))
            {
                try
                {
                    // Silently call the PatronInfoService to get their email
                    dynamic pInfo = PatronInfoService.ProcessPatronInfo(ownerId, sipClient);
                    if (pInfo.Success == true)
                    {
                        pName = pInfo.Name;
                        pEmail = pInfo.Email;
                    }
                }
                catch (Exception ex)
                {
                    Log.Warn($"  [ITEM INFO] Failed to fetch background patron info for owner {ownerId}: {ex.Message}");
                }
            }

            return new ItemInfoItemResult
            {
                Barcode = barcode,
                Status = 1,
                Success = true,
                MessageType = "Item Information Response",
                Title = sipResp.TitleIdentifier ?? "Unknown Title",
                Owner = ownerId,

                // 🚨 ASSIGN THE NEW PROPERTIES 🚨
                PatronName = pName,
                PatronEmail = pEmail,

                CirculationStatus = sipResp.CirculationStatus ?? "",
                DueDate = sipResp.DueDate,
                RecallDate = sipResp.RecallDate,
                HoldPickupDate = sipResp.HoldPickupDate,
                PermanentLocation = sipResp.PermanentLocation ?? "",
                CurrentLocation = sipResp.CurrentLocation ?? "",
                MediaType = sipResp.MediaType ?? "",
                FeeType = sipResp.FeeType ?? "",
                FeeAmount = sipResp.FeeAmount ?? "0.00",
                CurrencyType = sipResp.CurrencyType ?? "",
                HoldQueueLength = sipResp.HoldQueueLength ?? "0",
                ScreenMessage = sipResp.ScreenMessage ?? ""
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
    public class InlineItemInfoManager : IDisposable
    {
        // Thread-safe dictionary to prevent processing the same barcode twice
        private readonly ConcurrentDictionary<string, bool> _processedBarcodes = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        // Thread-safe Queue
        private readonly BlockingCollection<dynamic> _infoQueue = new BlockingCollection<dynamic>();
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();

        private readonly SIP_Socket _sipClient;

        // Event to pass data back to the UI/Frontend as soon as it arrives
        public event EventHandler<ItemInfoItemResult> OnItemProcessed;

        public InlineItemInfoManager(SIP_Socket sipClient)
        {
            _sipClient = sipClient;
            Task.Run(() => ProcessQueueAsync());
        }

        // =================================================================
        // 1. THE PRODUCER: Instantly queues new unique tags
        // =================================================================
        public void EnqueueTag(dynamic tag)
        {
            string barcode = TryGetBarcode(tag);
            if (string.IsNullOrWhiteSpace(barcode)) return;

            if (_processedBarcodes.TryAdd(barcode, true))
            {
                _infoQueue.Add(tag);
            }
        }

        // =================================================================
        // 2. THE CONSUMER: Protects the SIP2 Socket by processing sequentially
        // =================================================================
        private void ProcessQueueAsync()
        {
            try
            {
                foreach (var tag in _infoQueue.GetConsumingEnumerable(_cancellation.Token))
                {
                    ItemInfoItemResult result;
                    try
                    {
                        result = ItemInfoService.ProcessSingleTag(tag, _sipClient);
                    }
                    catch (Exception ex)
                    {
                        string bc = TryGetBarcode(tag) ?? "Unknown";
                        result = new ItemInfoItemResult
                        {
                            Barcode = bc,
                            Status = 0,
                            Success = false,
                            Error = "Failed to process item info.",
                            ScreenMessage = ex.Message
                        };
                    }

                    // Fire event to send this specific book's info back immediately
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
            _infoQueue.CompleteAdding();
            _cancellation.Cancel();
        }

        public void Dispose()
        {
            StopAndCleanup();
            _infoQueue.Dispose();
            _cancellation.Dispose();
        }

        private static string TryGetBarcode(dynamic tag)
        {
            try { return tag?.Barcode?.ToString(); }
            catch { return null; }
        }
    }
}