using System;
using Microsoft.VisualBasic;

namespace UHF_RRU18_Tagging
{
    public static class SipParser
    {
        // ── LOGIN ─────────────────────────────────────────────────────────────
        public static string FormatSCLogin(ref SIPtype.T_SC_Login cmd, ref string fd)
        {
            string tmpCP = string.IsNullOrEmpty(cmd.LocationCode) ? "" : "CP" + cmd.LocationCode + fd;
            return "93" + "0" + "0" + "CN" + cmd.LoginUserID + fd + "CO" + cmd.LoginPassword + fd + tmpCP;
        }

        public static bool ParseResponseLogin(string msg, ref SIPtype.T_ACS_Login resp, string fd)
        {
            if (string.IsNullOrEmpty(msg) || !msg.StartsWith("94")) return false;
            resp.Header = "94";
            resp.OK = msg.Length >= 3 && msg[2] == '1';
            resp.ScreenMessage = FindField(msg.Substring(3), "AF", fd);
            return true;
        }

        // ── CHECKIN ───────────────────────────────────────────────────────────
        public static string FormatSCCheckin(ref SIPtype.T_SC_Checkin cmd, ref string fd)
        {
            string tmpCH = string.IsNullOrWhiteSpace(cmd.ItemProperties) ? "" : "CH" + cmd.ItemProperties + fd;
            string tmpBI = cmd.Cancel ? "BI" + ChangeToString(cmd.Cancel) + fd : "";
            return "09" + ChangeToString(cmd.NoBlock) + cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") + cmd.ReturnDate.ToString("yyyyMMdd    HHmmss") + "AP" + cmd.CurrentLocation + fd + "AO" + cmd.InstitutionID + fd + "AB" + cmd.ItemIdentifier + fd + "AC" + cmd.TerminalPassword + fd + tmpCH + tmpBI;
        }

        public static bool ParseResponseCheckin(string msg, out SIPtype.T_ACS_Checkin resp, string fd)
        {
            resp = default;
            if (string.IsNullOrEmpty(msg) || msg.Length < 24) return false;
            string remainder = Strings.Mid(msg, 25, Strings.Len(msg) - 24);

            resp.Header = Strings.Mid(msg, 1, 2);
            resp.OK = Strings.Mid(msg, 3, 1) == "1";
            resp.Resensitize = Strings.Mid(msg, 4, 1) == "Y";
            resp.Alert = Strings.Mid(msg, 6, 1) == "Y";

            if (DateTime.TryParseExact(Strings.Mid(msg, 7, 18).Trim(), "yyyyMMdd    HHmmss", null, System.Globalization.DateTimeStyles.None, out DateTime dtParsed))
                resp.TransactionDate = dtParsed;

            resp.InstitutionID = FindField(remainder, "AO", fd);
            resp.ItemIdentifier = FindField(remainder, "AB", fd);
            resp.TitleIdentifier = FindField(remainder, "AJ", fd);
            resp.ScreenMessage = FindField(remainder, "AF", fd);
            return true;
        }

        // ── CHECKOUT ──────────────────────────────────────────────────────────
        //public static string FormatSCCheckout(ref SIPtype.T_SC_Checkout cmd, ref string fd)
        //{
        //    return "11" + ChangeToString(cmd.SCRenewalPolicy) + ChangeToString(cmd.NoBlock) + cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") + cmd.NbDueDate.ToString("yyyyMMdd    HHmmss") + "AO" + cmd.InstitutionID + fd + "AA" + cmd.PatronIdentifier + fd + "AB" + cmd.ItemIdentifier + fd + "AC" + cmd.TerminalPassword + fd;
        //}

        //public static bool ParseResponseCheckout(string msg, out SIPtype.T_ACS_Checkout resp, string fd)
        //{
        //    resp = default;
        //    if (string.IsNullOrEmpty(msg) || msg.Length < 24) return false;
        //    string remainder = Strings.Mid(msg, 25, Strings.Len(msg) - 24);

        //    resp.OK = Strings.Mid(msg, 3, 1) == "1";
        //    resp.RenewalOK = Strings.Mid(msg, 4, 1) == "Y";

        //    string dueStr = FindField(remainder, "AH", fd);
        //    if (DateTime.TryParseExact(dueStr.Trim(), "yyyyMMdd    HHmmss", null, System.Globalization.DateTimeStyles.None, out DateTime dtDue))
        //        resp.DueDate = dtDue;

        //    resp.TitleIdentifier = FindField(remainder, "AJ", fd);
        //    resp.ScreenMessage = FindField(remainder, "AF", fd);
        //    return true;
        //}

        // ── CHECKOUT ──────────────────────────────────────────────────────────
        public static string FormatSCCheckout(ref SIPtype.T_SC_Checkout cmd, ref string fd)
        {
            return "11" + ChangeToString(cmd.SCRenewalPolicy) + ChangeToString(cmd.NoBlock) + cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") + cmd.NbDueDate.ToString("yyyyMMdd    HHmmss") + "AO" + cmd.InstitutionID + fd + "AA" + cmd.PatronIdentifier + fd + "AB" + cmd.ItemIdentifier + fd + "AC" + cmd.TerminalPassword + fd;
        }

        public static bool ParseResponseCheckout(string msg, out SIPtype.T_ACS_Checkout resp, string fd)
        {
            resp = default;
            if (string.IsNullOrEmpty(msg) || msg.Length < 24) return false;
            string remainder = Strings.Mid(msg, 25, Strings.Len(msg) - 24);

            resp.OK = Strings.Mid(msg, 3, 1) == "1";
            resp.RenewalOK = Strings.Mid(msg, 4, 1) == "Y";

            // ==========================================
            // ROBUST DATE EXTRACTION (Same as Renew)
            // ==========================================
            string dueStr = FindField(remainder, "AH", fd);
            if (!string.IsNullOrWhiteSpace(dueStr))
            {
                if (DateTime.TryParseExact(dueStr.Trim(), "yyyyMMdd    HHmmss", null, System.Globalization.DateTimeStyles.None, out DateTime dtDue))
                {
                    resp.DueDate = dtDue;
                }
                else if (dueStr.Length >= 8 && DateTime.TryParseExact(dueStr.Substring(0, 8), "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime dtDueShort))
                {
                    resp.DueDate = dtDueShort;
                }
            }

            resp.TitleIdentifier = FindField(remainder, "AJ", fd);
            resp.ScreenMessage = FindField(remainder, "AF", fd);
            return true;
        }


        // ── RENEW ─────────────────────────────────────────────────────────────
        //public static string FormatSCRenew(ref SIPtype.T_SC_Renew cmd, ref string fd)
        //{
        //    return "29" + ChangeToString(cmd.ThirdPartyAllowed) + ChangeToString(cmd.NoBlock) + cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") + cmd.NbDueDate.ToString("yyyyMMdd    HHmmss") + "AO" + cmd.InstitutionID + fd + "AA" + cmd.PatronIdentifier + fd + "AB" + cmd.ItemIdentifier + fd;
        //}



        //public static bool ParseResponseRenew(string msg, out SIPtype.T_ACS_Renew resp, string fd)
        //{
        //    resp = default;
        //    if (string.IsNullOrEmpty(msg) || msg.Length < 24) return false;
        //    string remainder = Strings.Mid(msg, 25, Strings.Len(msg) - 24);

        //    resp.OK = Strings.Mid(msg, 3, 1) == "1";
        //    resp.RenewalOK = Strings.Mid(msg, 4, 1) == "Y";
        //    resp.TitleIdentifier = FindField(remainder, "AJ", fd);
        //    resp.ScreenMessage = FindField(remainder, "AF", fd);
        //    return true;
        //}


        // ── RENEW ─────────────────────────────────────────────────────────────
        public static string FormatSCRenew(ref SIPtype.T_SC_Renew cmd, ref string fd)
        {
            return "29" + ChangeToString(cmd.ThirdPartyAllowed) + ChangeToString(cmd.NoBlock) + cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") + cmd.NbDueDate.ToString("yyyyMMdd    HHmmss") + "AO" + cmd.InstitutionID + fd + "AA" + cmd.PatronIdentifier + fd + "AB" + cmd.ItemIdentifier + fd;
        }

        public static bool ParseResponseRenew(string msg, out SIPtype.T_ACS_Renew resp, string fd)
        {
            resp = default;
            if (string.IsNullOrEmpty(msg) || msg.Length < 24) return false;
            string remainder = Strings.Mid(msg, 25, Strings.Len(msg) - 24);

            resp.OK = Strings.Mid(msg, 3, 1) == "1";
            resp.RenewalOK = Strings.Mid(msg, 4, 1) == "Y";
            resp.TitleIdentifier = FindField(remainder, "AJ", fd);
            resp.ScreenMessage = FindField(remainder, "AF", fd);

            // ==========================================
            // NEW FIX: Extract the AH (Due Date) field
            // ==========================================
            string dueStr = FindField(remainder, "AH", fd);
            if (!string.IsNullOrWhiteSpace(dueStr))
            {
                // Try exact match with time first
                if (DateTime.TryParseExact(dueStr.Trim(), "yyyyMMdd    HHmmss", null, System.Globalization.DateTimeStyles.None, out DateTime dtDue))
                {
                    resp.DueDate = dtDue;
                }
                // Fallback just in case the ACS sends a short date YYYYMMDD
                else if (dueStr.Length >= 8 && DateTime.TryParseExact(dueStr.Substring(0, 8), "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime dtDueShort))
                {
                    resp.DueDate = dtDueShort;
                }
            }

            return true;
        }


        // ── UTILS ─────────────────────────────────────────────────────────────
        private static string FindField(string str, string subStr, string fd)
        {
            int idx = str.IndexOf(subStr);
            if (idx == -1) return "";
            if (idx == 0 || str.Substring(idx - 1, 1) == fd)
            {
                int end = str.IndexOf(fd, idx);
                if (end == -1) end = str.Length;
                return str.Substring(idx + 2, end - (idx + 2));
            }
            return "";
        }
        private static string ChangeToString(object val) { return (val is bool b) ? (b ? "Y" : "N") : val?.ToString() ?? ""; }

        // ── PATRON INFORMATION (63/64) ────────────────────────────────────────
        //public static string FormatSCPatronInformation(ref SIPtype.T_SC_PatronInformation cmd, ref string fd)
        //{
        //    // 63 + Language(3) + Date(18) + Summary(10) + AO + AA + AC
        //    string lang = "001"; // 001 = English
        //    string summary = "          "; // 10 blank spaces required by SIP2 standard

        //    return "63" + lang + cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") + summary +
        //           "AO" + cmd.InstitutionID + fd +
        //           "AA" + cmd.PatronIdentifier + fd +
        //           "AC" + cmd.TerminalPassword + fd;
        //}

        //public static bool ParseResponsePatronInformation(string msg, out SIPtype.T_ACS_PatronInformation resp, string fd)
        //{
        //    resp = new SIPtype.T_ACS_PatronInformation();

        //    // Minimum length for a Message 64 is 61 characters (Fixed fields)
        //    if (string.IsNullOrEmpty(msg) || !msg.StartsWith("64") || msg.Length < 61) return false;

        //    // Fixed length mapping for 64 response
        //    // 64 + Status(14) + Lang(3) + Date(18) + Hold(4) + Overdue(4) + Charged(4) + Fine(4) + Recall(4) + Unavail(4)
        //    resp.Header = Strings.Mid(msg, 1, 2);
        //    string remainder = Strings.Mid(msg, 62);

        //    int.TryParse(Strings.Mid(msg, 42, 4), out int overdue);
        //    int.TryParse(Strings.Mid(msg, 46, 4), out int charged);

        //    resp.OverdueItemsCount = overdue;
        //    resp.ChargedItemsCount = charged;

        //    // Variable Fields
        //    resp.PersonalName = FindField(remainder, "AE", fd);
        //    resp.EmailAddress = FindField(remainder, "BE", fd);
        //    resp.HomePhoneNumber = FindField(remainder, "BF", fd);
        //    resp.FeeAmount = FindField(remainder, "CG", fd);
        //    resp.ScreenMessage = FindField(remainder, "AF", fd);

        //    // Fallback if your system passes Limits in specific variable fields like BZ
        //    string limitStr = FindField(remainder, "BZ", fd);
        //    if (int.TryParse(limitStr, out int limit)) resp.ChargedItemsLimit = limit;

        //    return true;
        //}


        // ── PATRON INFORMATION (63/64) ────────────────────────────────────────
        public static string FormatSCPatronInformation(ref SIPtype.T_SC_PatronInformation cmd, ref string fd)
        {
            // 63 + Language(3) + Date(18) + Summary(10) + AO + AA + AC
            string lang = "001"; // 001 = English
            string summary = "          "; // 10 blank spaces required by SIP2 standard

            return "63" + lang + cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") + summary +
                   "AO" + cmd.InstitutionID + fd +
                   "AA" + cmd.PatronIdentifier + fd +
                   "AC" + cmd.TerminalPassword + fd;
        }

        public static bool ParseResponsePatronInformation(string msg, out SIPtype.T_ACS_PatronInformation resp, string fd)
        {
            resp = new SIPtype.T_ACS_PatronInformation();

            // Minimum length for a Message 64 is 61 characters (Fixed fields)
            if (string.IsNullOrEmpty(msg) || !msg.StartsWith("64") || msg.Length < 61) return false;

            // Fixed length mapping for 64 response
            // 64 + Status(14) + Lang(3) + Date(18) + Hold(4) + Overdue(4) + Charged(4) + Fine(4) + Recall(4) + Unavail(4)
            resp.Header = Strings.Mid(msg, 1, 2);
            string remainder = Strings.Mid(msg, 62);

            int.TryParse(Strings.Mid(msg, 42, 4), out int overdue);
            int.TryParse(Strings.Mid(msg, 46, 4), out int charged);

            resp.OverdueItemsCount = overdue;
            resp.ChargedItemsCount = charged;

            // Variable Fields
            resp.PersonalName = FindField(remainder, "AE", fd);
            resp.EmailAddress = FindField(remainder, "BE", fd);
            resp.HomePhoneNumber = FindField(remainder, "BF", fd);
            resp.ScreenMessage = FindField(remainder, "AF", fd);

            // ==========================================
            // FIX: Koha uses BV for fees, Standard uses CG. Check both.
            // ==========================================
            string feeAmount = FindField(remainder, "CG", fd);
            if (string.IsNullOrWhiteSpace(feeAmount))
            {
                feeAmount = FindField(remainder, "BV", fd);
            }
            resp.FeeAmount = feeAmount;

            // Fallback if your system passes Limits in specific variable fields like BZ
            string limitStr = FindField(remainder, "BZ", fd);
            if (int.TryParse(limitStr, out int limit)) resp.ChargedItemsLimit = limit;

            return true;
        }

    }
}