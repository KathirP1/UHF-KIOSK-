using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace UHF_RRU18_Tagging
{
    //public class RequestWorkItem
    //{
    //    public HttpListenerContext Context { get; set; }
    //}

    public class SIPtype
    {
        public struct T_SC_Renew
        {
            public string Header;
            public bool ThirdPartyAllowed;
            public bool NoBlock;
            public DateTime TransactionDate;
            public DateTime NbDueDate;
            public string InstitutionID;
            public string PatronIdentifier;
            public string ItemIdentifier;
            public string TitleIdentifier;
            public string TerminalPassword;
            public string PatronPassword;
            public string ItemProperties;
            public bool FeeAcknowledged;
        }

        public struct T_ACS_Renew
        {
            public string Header;
            public bool OK;
            public bool RenewalOK;
            public Enum_MagneticMedia MagneticMedia;
            public Enum_Desensitize Desensitize;
            public DateTime TransactionDate;
            public string InstitutionID;
            public string PatronIdentifier;
            public string ItemIdentifier;
            public string TitleIdentifier;
            public DateTime DueDate;
            public string ScreenMessage;
            public string PrintLine;
            public string FeeType;
            public string SecurityInhibit;
            public string CurrencyType;
            public string FeeAmount;
            public string MediaType;
            public string ItemProperties;
            public string TransactionId;
        }

        public struct T_SC_Checkout
        {
            public string Header;
            public bool SCRenewalPolicy;
            public bool NoBlock;
            public DateTime TransactionDate;
            public DateTime NbDueDate;
            public string InstitutionID;
            public string PatronIdentifier;
            public string ItemIdentifier;
            public string TerminalPassword;
            public string PatronPassword;
            public string ItemProperties;
            public bool FeeAcknowledged;
            public bool Cancel;
        }

        public struct T_ACS_Checkout
        {
            public string Header;
            public bool OK;
            public bool RenewalOK;
            public Enum_MagneticMedia MagneticMedia;
            public Enum_Desensitize Desensitize;
            public DateTime TransactionDate;
            public string InstitutionID;
            public string PatronIdentifier;
            public string ItemIdentifier;
            public string TitleIdentifier;
            public DateTime DueDate;
            public string ScreenMessage;
            public string PrintLine;
            public string FeeType;
            public string SecurityInhibit;
            public string CurrencyType;
            public string FeeAmount;
            public string MediaType;
            public string ItemProperties;
            public string TransactionId;
        }

        public struct T_SC_Checkin
        {
            public string Header;
            public bool NoBlock;
            public DateTime TransactionDate;
            public DateTime ReturnDate;
            public string CurrentLocation;
            public string InstitutionID;
            public string ItemIdentifier;
            public string TerminalPassword;
            public string ItemProperties;
            public bool Cancel;
        }

        public struct T_ACS_Checkin
        {
            public string Header;
            public bool OK;
            public bool Resensitize;
            public Enum_MagneticMedia MagneticMedia;
            public bool Alert;
            public DateTime TransactionDate;
            public string InstitutionID;
            public string ItemIdentifier;
            public string PermanentLocation;
            public string TitleIdentifier;
            public string SortBin;
            public string PatronIdentifier;
            public string MediaType;
            public string ItemProperties;
            public string ScreenMessage;
            public string PrintLine;
            public string CustomCallNumber;
            public string CustomUserId;
            public string CustomCollectionType;
            public string CustomPatronDetails;
            public string CustomStatus;
        }

        public struct T_SC_Login
        {
            public string Header;
            public string UIDAlgorithm;
            public string PWDAlgorithm;
            public string LoginUserID;
            public string LoginPassword;
            public string LocationCode;
        }

        public struct T_ACS_Login
        {
            public string Header;
            public bool OK;
            public string ScreenMessage;
        }
        // ── ENUMS REQUIRED FOR PATRON INFO (63) ──────────────────────────────
        public enum Enum_Language
        {
            elgUnknown = 0,
            elgEnglish = 1,
            elgFrench = 2,
            elgGerman = 3,
            elgItalian = 4,
            elgDutch = 5,
            elgSwedish = 6,
            elgFinnish = 7,
            elgSpanish = 8,
            elgDanish = 9,
            elgPortuguese = 10,
            elgCanadian_French = 11,
            elgNorwegian = 12,
            elgHebrew = 13,
            elgJapanese = 14,
            elgRussian = 15,
            elgArabic = 16,
            elgPolish = 17,
            elgGreek = 18,
            elgChinese = 19,
            elgKorean = 20,
            elgNorth_American_Spanish = 21,
            elgTamil = 22,
            elgMalay = 23,
            elgUnited_Kingdom = 24,
            elgIcelandic = 25,
            elgBelgian = 26,
            elgTaiwanese = 27
        }

        public enum Enum_Summary
        {
            // Note: In standard SIP2, Summary is usually a 10-character string (e.g. "          ")
            // If your existing code casts an integer to Enum_Summary (like `(Enum_Summary)127`), 
            // you'll need this definition.
            None = 0,
            All = 127
        }

        // ── PATRON INFORMATION REQUEST (63) ──────────────────────────────────
        public struct T_SC_PatronInformation
        {
            public string Header;
            public Enum_Language Language;
            public DateTime TransactionDate;
            public Enum_Summary Summary;
            public string InstitutionID;
            public string PatronIdentifier;
            public string TerminalPassword;
            public string PatronPassword;
            public string StartItem;
            public string EndItem;
        }

        // ── PATRON INFORMATION RESPONSE (64) ─────────────────────────────────
        public struct T_ACS_PatronInformation
        {
            public string Header;
            public Enum_Language Language;
            public DateTime TransactionDate;
            public int HoldItemsCount;
            public int OverdueItemsCount;
            public int ChargedItemsCount;
            public int FineItemsCount;
            public int RecallItemsCount;
            public int UnavailableHoldsCount;
            public string InstitutionID;
            public string PatronIdentifier;
            public string PersonalName;
            public string HoldItemsLimit;
            public int ChargedItemsLimit; // Extracted from variable fields like BZ
            public string ValidPatron;    // "Y" or "N"
            public string ValidPatronPassword; // "Y" or "N"
            public string CurrencyType;
            public string FeeAmount;      // Amount owed
            public string FeeLimit;
            public string HoldItems;
            public string OverdueItems;
            public string ChargedItems;
            public string FineItems;
            public string RecallItems;
            public string UnavailableHolds;
            public string HomeAddress;
            public string EmailAddress;
            public string HomePhoneNumber;
            public string ScreenMessage;
            public string PrintLine;
        }


        // ── ITEM INFORMATION REQUEST (17) ────────────────────────────────────
        public struct T_SC_ItemInformation
        {
            public string Header;            // 17
            public DateTime TransactionDate; // 18-char fixed-length required
            public string InstitutionID;     // AO: variable-length required
            public string ItemIdentifier;    // AB: variable-length required
            public string TerminalPassword;  // AC: variable-length optional
        }

        // ── ITEM INFORMATION RESPONSE (18) ───────────────────────────────────
        public struct T_ACS_ItemInformation
        {
            public string Header;            // 18
            public string CirculationStatus; // 2-char fixed-length required
            public string SecurityMarker;    // 2-char fixed-length required
            public string FeeType;           // 2-char fixed-length required (BT)
            public DateTime TransactionDate; // 18-char fixed-length required
            public string HoldQueueLength;   // CF: variable-length optional
            public DateTime DueDate;         // AH: variable-length optional (often formatted as DateTime)
            public DateTime RecallDate;      // CJ: 18-char fixed-length optional
            public DateTime HoldPickupDate;  // CM: 18-char fixed-length optional
            public string ItemIdentifier;    // AB: variable-length required
            public string TitleIdentifier;   // AJ: variable-length required
            public string Owner;             // BG: variable-length optional
            public string CurrencyType;      // BH: 3-char fixed-length optional
            public string FeeAmount;         // BV: variable-length optional
            public string MediaType;         // CK: 3-char fixed-length optional
            public string PermanentLocation; // AQ: variable-length optional
            public string CurrentLocation;   // AP: variable-length optional
            public string ItemProperties;    // CH: variable-length optional
            public string ScreenMessage;     // AF: variable-length optional
            public string PrintLine;         // AG: variable-length optional
        }


        public enum Enum_MagneticMedia { emmN = 0, emmY = 1, emmU = 2 }
        public enum Enum_MediaType { emtOther = 0, emtBook = 1, emtMagazine = 2, emtBoundJournal = 3 }
        public enum Enum_Desensitize { ednN = 0, ednY = 1, ednU = 2 }
    }

    // ── Shared Receipt Engine ──────────────────────────────────────────────
    public class ReceiptItemModel
    {
        public string Barcode { get; set; }
        public string Title { get; set; }
        public string StatusLine { get; set; }
    }

    public static class SharedReceiptBuilder
    {
        public static string Build(string transactionType, DateTime sessionStart, string patronId, string patronName, List<ReceiptItemModel> items)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{transactionType} Receipt");
            sb.AppendLine("Library");
            sb.AppendLine();

            // Date and Time
            sb.AppendLine(sessionStart.ToString("dddd, MMMM dd, yyyy"));
            sb.AppendLine(sessionStart.ToString("h:mm:ss tt"));
            sb.AppendLine();

            // Print Patron Info (if provided)
            bool hasPatronInfo = false;
            if (!string.IsNullOrWhiteSpace(patronId))
            {
                sb.AppendLine($"Patron ID: {patronId}");
                hasPatronInfo = true;
            }
            if (!string.IsNullOrWhiteSpace(patronName))
            {
                sb.AppendLine($"Patron Name: {patronName}");
                hasPatronInfo = true;
            }

            if (hasPatronInfo) sb.AppendLine(); // Add spacing before items

            // Item Blocks
            foreach (var item in items)
            {
                sb.AppendLine($"Item: {item.Barcode}");
                sb.AppendLine($"Title: {item.Title}");
                sb.AppendLine($"Processed: {sessionStart.ToString("yyyy-MM-dd HH:mm:ss")}");
                sb.AppendLine(item.StatusLine);
                sb.AppendLine();
            }

            sb.AppendLine($"Total items: {items.Count}");
            return sb.ToString();
        }
    }



    //public class CheckOutBatchResult
    //{
    //    public int TotalProcessed { get; set; }
    //    public int TotalSuccess { get; set; }
    //    public int TotalFailed { get; set; }
    //    public List<CheckOutItemResult> Results { get; set; }
    //    public string ReceiptText { get; set; }
    //}


    //public class CheckOutItemResult
    //{
    //    public string Barcode { get; set; }
    //    public bool Success { get; set; }
    //    public bool SipApproved { get; set; }
    //    public bool RfidRewriteSuccess { get; set; }
    //    public string Title { get; set; }
    //    public string ScreenMessage { get; set; }
    //    public string ErrorCode { get; set; }
    //    public string TechnicalDetail { get; set; }
    //    public DateTime DueDate { get; set; } 
    //}
    public class CheckOutBatchResult
    {
        public int TotalProcessed { get; set; }
        public int TotalSuccess { get; set; }
        public int TotalFailed { get; set; }
        public List<CheckOutItemResult> Results { get; set; }
        public string ReceiptText { get; set; }
    }

    public class CheckOutItemResult
    {
        public string Barcode { get; set; }
        public string EpcHex { get; set; } // Added for Kiosk state
        public int Flag { get; set; } // Added for Kiosk state (1 = Success, 2 = Failed)
        public bool Success { get; set; }
        public bool SipApproved { get; set; }
        public bool RfidRewriteSuccess { get; set; }
        public string Title { get; set; }
        public string ScreenMessage { get; set; }
        public string ErrorCode { get; set; }
        public string TechnicalDetail { get; set; }
        public DateTime DueDate { get; set; }
    }

    // ── CheckIn Models ───────────────────────────────────────────────────
    public class CheckInItemResult
    {
        public string Barcode { get; set; }
        public string EpcHex { get; set; }
        public int Flag { get; set; }
        public bool Success { get; set; }
        public bool RfidRewriteSuccess { get; set; }
        public string Title { get; set; }
        public string ScreenMessage { get; set; }
    }

    //public class CheckInBatchResult
    //{
    //    public int TotalProcessed { get; set; }
    //    public int TotalSuccess { get; set; }
    //    public int TotalFailed { get; set; }
    //    public List<CheckInItemResult> Results { get; set; }
    //    public string ReceiptText { get; set; }
    //}

    public class CheckInBatchResult
    {
        public int TotalProcessed { get; set; }
        public int TotalSuccess { get; set; }
        public int TotalFailed { get; set; }

        public string PatronId { get; set; }
        public string PatronName { get; set; }
        public string PatronEmail { get; set; }

        public List<CheckInItemResult> Results { get; set; }
        public string ReceiptText { get; set; }
    }

    // ── Renew Models ─────────────────────────────────────────────────────
    public class RenewItemResult
    {
        public string Barcode { get; set; }
        public string EpcHex { get; set; }
        public int Flag { get; set; }
        public bool Success { get; set; }
        public string Title { get; set; }
        public string ScreenMessage { get; set; }
        public DateTime DueDate { get; set; }
    }

    public class RenewBatchResult
    {
        public int TotalProcessed { get; set; }
        public int TotalSuccess { get; set; }
        public int TotalFailed { get; set; }
        public List<RenewItemResult> Results { get; set; }
        public string ReceiptText { get; set; }
    }

}