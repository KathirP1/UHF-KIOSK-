



using System;
using System.Collections.Concurrent;
using System.Configuration;
using NLog;

namespace UHF_RRU18_Tagging
{
    public static class PatronInfoService
    {
        // Setup NLog specific to this service
        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");
        private static readonly Logger sipLogger = LogManager.GetLogger("checkinLogger");

        // Thread-safe cache for duplicate prevention
        private static readonly ConcurrentDictionary<string, (DateTime Expiry, object Data)> _patronCache =
            new ConcurrentDictionary<string, (DateTime, object)>();

        // USE CASE: Queries the SIP2 server to retrieve a patron's information
        public static object ProcessPatronInfo(string patronId, SIP_Socket sipClient)
        {
            if (string.IsNullOrWhiteSpace(patronId))
            {
                Log.Warn("  [PATRON INFO] Rejected: Patron ID is empty.");
                return new { Success = false, Error = "Patron ID cannot be empty." };
            }

            // 1. CHECK CACHE FIRST
            if (_patronCache.TryGetValue(patronId, out var cachedItem) && cachedItem.Expiry > DateTime.Now)
            {
                Log.Info($"  [CACHE HIT] Patron Info for ID: {patronId} - Skipping SIP2 Request");
                return cachedItem.Data;
            }

            try
            {
                Log.Info($"  [PATRON INFO] Requesting details from SIP2 for ID: {patronId}");

                var req = new SIPtype.T_SC_PatronInformation
                {
                    Header = "63",
                    TransactionDate = DateTime.Now,
                    InstitutionID = ConfigurationManager.AppSettings["InstitutionID"] ?? "LIBRARY",
                    PatronIdentifier = patronId,
                    TerminalPassword = ConfigurationManager.AppSettings["SIP_TerminalPassword"] ?? ""
                };

                SIPtype.T_ACS_PatronInformation sipResp = new SIPtype.T_ACS_PatronInformation();
                bool sipOk = sipClient.SC_PatronInformation(req, ref sipResp);

                // 2. NETWORK FAILURE CHECK
                if (!sipOk)
                {
                    Log.Error($"  [PATRON INFO] SIP Network Failure or Timeout for ID: {patronId}");
                    errorLogger.Error($"SIP Network Failure during PatronInfo request for ID: {patronId}");
                    return new { Success = false, Error = "SIP NETWORK FAILURE OR NO RESPONSE" };
                }

                // 3. SIP LOGICAL FAILURE CHECK
                if (string.IsNullOrWhiteSpace(sipResp.PersonalName) && !string.IsNullOrWhiteSpace(sipResp.ScreenMessage))
                {
                    Log.Warn($"  [PATRON INFO] SIP Rejected Lookup for ID {patronId}: {sipResp.ScreenMessage}");
                    sipLogger.Warn($"Patron lookup rejected by SIP for {patronId}: {sipResp.ScreenMessage}");
                    return new { Success = false, Error = sipResp.ScreenMessage };
                }

                // 4. VALIDATE FINES & STATUS
                decimal fine = 0;
                decimal.TryParse(sipResp.FeeAmount, out fine); // If FeeAmount is "", fine stays 0 safely
                bool isValid = fine <= 99; // Deny if fine is greater than 99

                string reason = "";
                if (!isValid)
                {
                    reason = !string.IsNullOrWhiteSpace(sipResp.ScreenMessage)
                        ? sipResp.ScreenMessage
                        : $"Patron blocked due to excessive fines (Current: {fine})";

                    Log.Warn($"  [PATRON INFO] ID: {patronId} is blocked. Reason: {reason}");
                }
                else
                {
                    Log.Success($"  [PATRON INFO] Retrieved successfully for: {sipResp.PersonalName}");
                }

                // 5. CREATE RESULT OBJECT
                var resultObj = new
                {
                    Success = true,
                    Valid = isValid,
                    PatronId = patronId,
                    Name = sipResp.PersonalName ?? "Unknown Patron",
                    Email = sipResp.EmailAddress ?? "",
                    Phone = sipResp.HomePhoneNumber ?? "",
                    BorrowLimit = sipResp.ChargedItemsLimit,
                    BorrowedCount = sipResp.ChargedItemsCount,
                    OverdueCount = sipResp.OverdueItemsCount,

                    // ==========================================
                    // NEW FIX: Use the parsed 'fine' variable
                    // ==========================================
                    FineAmount = fine.ToString("0.00"),

                    Reason = reason
                };

                // 6. SAVE TO CACHE
                _patronCache[patronId] = (DateTime.Now.AddSeconds(30), resultObj);

                return resultObj;
            }
            catch (Exception ex)
            {
                Log.Error($"  [PATRON INFO] Unexpected error for ID {patronId}: {ex.Message}");
                errorLogger.Error(ex, $"Unexpected error processing patron info for ID: {patronId}");
                return new { Success = false, Error = "An unexpected error occurred while looking up the patron." };
            }
        }
    }
}