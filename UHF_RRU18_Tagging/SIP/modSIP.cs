using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualBasic.CompilerServices;
using System.Transactions;
using System.Windows.Forms;
using System.Linq.Expressions;
using System.ComponentModel.Design;
using System.Globalization;
using static SIP2Message.SIPtype;

namespace SIP2Message
{
    public static class modSIP
    {
        public const short WAIT_OBJECT_0 = 0;
        public const short WAIT_TIMEOUT = 258;
        public const int SYNCHRONIZE = 0x100000;
        public static bool CheckSCItemInformation(ref SIPtype.T_SC_ItemInformation cmd)
        {
            bool checkSCItemInformationRet = default;
            checkSCItemInformationRet = CheckField_SC(cmd.InstitutionID, true, 0, 0, 0) & CheckField_SC(cmd.ItemIdentifier, true, 0, 0, 0) & CheckField_SC(cmd.TerminalPassword, false, 0, 0, 0);

            return checkSCItemInformationRet;
        }

        public static bool CheckSCCheckin(ref SIPtype.T_SC_Checkin cmd)
        {
            
                
                bool checkSCCheckin = default;
                checkSCCheckin = CheckField_SC(cmd.NoBlock, true, 1, 0, 0) & CheckField_SC(cmd.CurrentLocation, true, 0, 0, 0) & CheckField_SC(cmd.InstitutionID, true, 0, 0, 0) & CheckField_SC(cmd.ItemIdentifier, true, 0, 0, 0) & CheckField_SC(cmd.TerminalPassword, true, 0, 0, 0) & CheckField_SC(cmd.Cancel, false, 1, 0, 0);
            
            return checkSCCheckin;
        }

        public static bool CheckSCCheckout(ref SIPtype.T_SC_Checkout cmd)
        {
            
                bool checkSCCheckout = default;
                checkSCCheckout = CheckField_SC(cmd.SCRenewalPolicy, true, 1, 0, 0) & CheckField_SC(cmd.NoBlock, true, 1, 0, 0) & CheckField_SC(cmd.InstitutionID, true, 0, 0, 0) & CheckField_SC(cmd.PatronIdentifier, true, 0, 0, 0) & CheckField_SC(cmd.ItemIdentifier, true, 0, 0, 0) & CheckField_SC(cmd.TerminalPassword, true, 0, 0, 0) & CheckField_SC(cmd.PatronPassword, false, 0, 0, 0) & CheckField_SC(cmd.ItemProperties, false, 0, 0, 0) & CheckField_SC(cmd.FeeAcknowledged, false, 0, 0, 0) & CheckField_SC(cmd.Cancel, false, 0, 0, 0);

            return checkSCCheckout;
        }

        public static string FormatSCCheckout(ref SIPtype.T_SC_Checkout cmd, ref string FieldDelimiter)
        {
            // optional fields
            string tmpAD = "";
            string tmpCH = "";
            string tmpBO = "";
            string tmpBI = "";

            // Patron password (AD)
            if (!string.IsNullOrWhiteSpace(cmd.PatronPassword))
                tmpAD = "AD" + cmd.PatronPassword + FieldDelimiter;

            // Item properties (CH)
            if (!string.IsNullOrWhiteSpace(cmd.ItemProperties))
                tmpCH = "CH" + cmd.ItemProperties + FieldDelimiter;

            // Fee acknowledged (BO) — bool
            if (cmd.FeeAcknowledged)
                tmpBO = "BO" + ChangeToString(cmd.FeeAcknowledged) + FieldDelimiter;

             //Cancel (BI) — bool
            if (cmd.Cancel)
                tmpBI = "BI" + ChangeToString(cmd.Cancel) + FieldDelimiter;

            // build the Checkout request:
            // 11<renewal policy><no block><transaction date><due date>
            //   <institution id><patron identifier><item identifier>
            //   <terminal password>[AD…][CH…][BO…][BI…]
            string FormatSCCheckout =
                "11" +
                ChangeToString(cmd.SCRenewalPolicy) +
                ChangeToString(cmd.NoBlock) +
                cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") +
                cmd.NbDueDate.ToString("yyyyMMdd    HHmmss") +
                "AO" + cmd.InstitutionID + FieldDelimiter +
                "AA" + cmd.PatronIdentifier + FieldDelimiter +
                "AB" + cmd.ItemIdentifier + FieldDelimiter +
                "AC" + cmd.TerminalPassword + FieldDelimiter +
                tmpAD +
                tmpCH +
                tmpBO +
                tmpBI;

            return FormatSCCheckout;
        }



        //public string FormatSCCheckin(ref SIPtype.T_SC_Checkin cmd, ref string FieldDelimiter)
        //{
        //    string tmpCH;
        //    string tmpBI;


        //    String FormatSC_Checkin = default;
        //        if ((cmd.ItemProperties.Trim().Length) >=1)
        //            tmpCH = "CH" + cmd.ItemProperties + FieldDelimiter;

        //        if ((cmd.Cancel.Trim().length)<=0 )
        //            tmpBI = "BI" + ChangeToString(cmd.Cancel) + FieldDelimiter;

        //     FormatSC_Checkin =
        //        "09" +
        //        ChangeToString(cmd.NoBlock) +
        //        cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") +
        //        cmd.ReturnDate.ToString("yyyyMMdd    HHmmss") +        
        //        "AP" + cmd.CurrentLocation + fieldDelimiter +
        //        "AO" + cmd.InstitutionID + fieldDelimiter +
        //        "AB" + cmd.ItemIdentifier + fieldDelimiter +
        //        "AC" + cmd.TerminalPassword + fieldDelimiter +
        //        tmpCH + tmpBI;

        //    return FormatSC_Checkin;
        //}
        public static string FormatSCCheckin(ref SIPtype.T_SC_Checkin cmd, ref string FieldDelimiter)
        {
            string tmpCH = "";
            string tmpBI = "";
            string FormatSC_Checkin;

            if (!string.IsNullOrWhiteSpace(cmd.ItemProperties))
                tmpCH = "CH" + cmd.ItemProperties + FieldDelimiter;

            if (cmd.Cancel) // Cancel is a bool, so just check it directly
                tmpBI = "BI" + ChangeToString(cmd.Cancel) + FieldDelimiter;

            FormatSC_Checkin =
                "09" +
                ChangeToString(cmd.NoBlock) +
                cmd.TransactionDate.ToString("yyyyMMdd    HHmmss") +   
                cmd.ReturnDate.ToString("yyyyMMdd    HHmmss") +
                "AP" + cmd.CurrentLocation + FieldDelimiter +
                "AO" + cmd.InstitutionID + FieldDelimiter +
                "AB" + cmd.ItemIdentifier + FieldDelimiter +
                "AC" + cmd.TerminalPassword + FieldDelimiter +
                tmpCH + tmpBI;

            return FormatSC_Checkin;
        }


        public static bool ParseResponseCheckin(string msg, out SIPtype.T_ACS_Checkin resp, string fd)
        {
            resp = default;

            // 1) Guard against null/too‐short
            if (string.IsNullOrEmpty(msg))
                throw new FormatException("ParseResponseCheckin: input 'msg' is null or empty.");
            if (msg.Length < 24)
                throw new FormatException($"ParseResponseCheckin: 'msg' length={msg.Length} but must be ≥24.");

            // 2) Existing header+date check
            if (!CheckResponseCheckin(msg, fd))
                return false;

            // 3) Extract the first 24 chars (2+1+1+1+1+18 = 24), remainder holds all tag‐value pairs
            short prefixLength = (short)(2 + 1 + 1 + 1 + 1 + 18);
            string remainder = Strings.Mid(msg, prefixLength + 1, Strings.Len(msg) - prefixLength);

            // 4) Build the T_ACS_Checkin struct
            resp = new SIPtype.T_ACS_Checkin();

            // 4a) Fixed‐width fields (always safe, because msg.Length ≥24)
            // Header (positions 1–2)
            resp.Header = Strings.Mid(msg, 1, 2);

            // OK flag (position 3). ConvertField might return a boxed bool or an Int16; we check:
            {
                object tmp = ConvertField(Strings.Mid(msg, 3, 1), "ok");
                resp.OK = (tmp is bool b) ? b : false;
            }

            // Resensitize (position 4)
            {
                object tmp = ConvertField(Strings.Mid(msg, 4, 1), "resensitize");
                resp.Resensitize = (tmp is bool b) ? b : false;
            }

            // MagneticMedia (position 5 → enum backed by Int16)
            {
                object tmp = ConvertField(Strings.Mid(msg, 5, 1), "magnetic media");
                resp.MagneticMedia = (tmp is short s)
                    ? (SIPtype.Enum_MagneticMedia)s
                    : SIPtype.Enum_MagneticMedia.emmU; // default “Unknown”
            }

            // Alert (position 6)
            {
                object tmp = ConvertField(Strings.Mid(msg, 6, 1), "alert");
                resp.Alert = (tmp is bool b) ? b : false;
            }

            // TransactionDate (positions 7–24 = length 18)
            {
                object tmp = ConvertField(Strings.Mid(msg, 7, 18), "transaction date");
                resp.TransactionDate = (tmp is DateTime dt) ? dt : DateTime.MinValue;
            }

            // 4b) Now parse each two-letter tag in remainder. Always capture in 'tmp' first:

            object tmpF;

            // InstitutionID “AO” → text
            tmpF = ConvertField(FindField(remainder, "AO", fd), "AO");
            resp.InstitutionID = (tmpF == null ? "" : tmpF.ToString());

            // ItemIdentifier “AB” → text
            tmpF = ConvertField(FindField(remainder, "AB", fd), "AB");
            resp.ItemIdentifier = (tmpF == null ? "" : tmpF.ToString());

            // PermanentLocation “AQ” → text
            tmpF = ConvertField(FindField(remainder, "AQ", fd), "AQ");
            resp.PermanentLocation = (tmpF == null ? "" : tmpF.ToString());

            // TitleIdentifier “AJ” → text
            tmpF = ConvertField(FindField(remainder, "AJ", fd), "AJ");
            resp.TitleIdentifier = (tmpF == null ? "" : tmpF.ToString());

            // SortBin “CL” → text OR numeric. We call .ToString() either way
            tmpF = ConvertField(FindField(remainder, "CL", fd), "CL");
            resp.SortBin = (tmpF == null ? "" : tmpF.ToString());

            // PatronIdentifier “AA” → text (call .ToString())
            tmpF = ConvertField(FindField(remainder, "AA", fd), "AA");
            resp.PatronIdentifier = (tmpF == null ? "" : tmpF.ToString());

            // MediaType “CK” → enum backed by Int16
            tmpF = ConvertField(FindField(remainder, "CK", fd), "CK");
            resp.MediaType = (tmpF is short s2)
                ? (SIPtype.Enum_MediaType)s2
                : SIPtype.Enum_MediaType.emtOther; // default "Other"

            // ItemProperties “CH” → text
            tmpF = ConvertField(FindField(remainder, "CH", fd), "CH");
            resp.ItemProperties = (tmpF == null ? "" : tmpF.ToString());

            // ScreenMessage “AF” → text
            tmpF = ConvertField(FindField(remainder, "AF", fd), "AF");
            resp.ScreenMessage = (tmpF == null ? "" : tmpF.ToString());

            // PrintLine “AG” → text
            tmpF = ConvertField(FindField(remainder, "AG", fd), "AG");
            resp.PrintLine = (tmpF == null ? "" : tmpF.ToString());

            return true;
        }


        //------------------------------Checkout Funcations--------------------------------------------

        //public static bool ParseResponseCheckout(string msg, out SIPtype.T_ACS_Checkout resp, string fd)
        //{
        //    string str_Renamed;
        //    short iCount;
        //    string strFld; // Field content
        //    resp = default;

        //    if (!CheckResponseCheckout(msg, fd))
        //    {

        //        return false;
        //    }

        //    iCount = 2 + 1 + 1 + 1 + 1 + 18;
        //    str_Renamed = Strings.Mid(msg, iCount + 1, Strings.Len(msg) - iCount);


        //    var withBlock = resp;
        //    withBlock.Header = Strings.Mid(msg, 1, 2);
        //    withBlock.OK = (bool)ConvertField(Strings.Mid(msg, 3, 1), "ok");
        //    withBlock.RenewalOK = (bool)ConvertField(Strings.Mid(msg, 4, 1), "renewal ok");
        //    withBlock.MagneticMedia = (SIPtype.Enum_MagneticMedia)ConvertField(Strings.Mid(msg, 5, 1), "magnetic media");
        //    withBlock.Desensitize = (SIPtype.Enum_Desensitize)ConvertField(Strings.Mid(msg, 6, 1), "desensitize");
        //    withBlock.TransactionDate = (DateTime)ConvertField(Strings.Mid(msg, 7, 18), "transaction date");
        //    withBlock.InstitutionID = (string)ConvertField(FindField(str_Renamed, "AO", fd), "AO");
        //    withBlock.PatronIdentifier = (string)ConvertField(FindField(str_Renamed, "AA", fd), "AA");
        //    withBlock.ItemIdentifier = (string)ConvertField(FindField(str_Renamed, "AB", fd), "AB");
        //    withBlock.TitleIdentifier = (string)ConvertField(FindField(str_Renamed, "AJ", fd), "AJ");
        //    withBlock.DueDate = (DateTime)ConvertField(FindField(str_Renamed, "AH", fd), "AH");

        //    strFld = FindField(str_Renamed, "BT", fd);
        //    withBlock.FeeType = (SIPtype.Enum_FeeType)ConvertField(strFld, "BT");

        //    strFld = FindField(str_Renamed, "CI", fd);
        //    withBlock.SecurityInhibit = (bool)ConvertField(strFld, "CI");

        //    strFld = FindField(str_Renamed, "BH", fd);
        //    withBlock.CurrencyType = (SIPtype.Enum_CurrencyType)ConvertField(strFld, "BH");

        //    strFld = FindField(str_Renamed, "BV", fd);
        //    withBlock.FeeAmount = (String)ConvertField(strFld, "BV");

        //    strFld = FindField(str_Renamed, "CK", fd);
        //    withBlock.MediaType = (SIPtype.Enum_MediaType)ConvertField(strFld, "CK");

        //    withBlock.ItemProperties = (string)ConvertField(FindField(str_Renamed, "CH", fd), "CH");

        //    strFld = FindField(str_Renamed, "BK", fd);
        //    withBlock.TransactionID = (string)ConvertField(strFld, "BK");

        //    withBlock.ScreenMessage = (string)ConvertField(FindField(str_Renamed, "AF", fd), "AF");
        //    withBlock.PrintLine = (string)ConvertField(FindField(str_Renamed, "AG", fd), "AG");


        //    return true;
        //}





        public static bool ParseResponseCheckout(string msg, out SIPtype.T_ACS_Checkout resp, string fd)
        {
            resp = default;

            // 1) Guard against null or too‐short message (must be ≥24 chars to parse fixed‐width fields)
            if (string.IsNullOrEmpty(msg) || msg.Length < 24)
            {
                return false;
            }

            // 2) Verify the ACS checkout response header and checksum/sequence (implementation elsewhere)
            if (!CheckResponseCheckout(msg, fd))
            {
                return false;
            }

            // 3) Compute prefix length (2 + 1 + 1 + 1 + 1 + 18 = 24) and extract remainder
            const int prefixLength = 2 + 1 + 1 + 1 + 1 + 18; // = 24
            // .Substring is zero‐based, so remainder begins at index 24
            string remainder = msg.Substring(prefixLength);

            // 4) Populate the T_ACS_Checkout struct safely
            resp = new SIPtype.T_ACS_Checkout();

            // 4a) Fixed‐width fields (positions 1–24)
            // Header (positions 1–2 → substring(0, 2))
            resp.Header = msg.Substring(0, 2);

            // OK flag (position 3 → substring(2, 1))
            {
                object tmp = ConvertField(msg.Substring(2, 1), "ok");
                resp.OK = (tmp is bool b) ? b : false;
            }

            // RenewalOK (position 4 → substring(3, 1))
            {
                object tmp = ConvertField(msg.Substring(3, 1), "renewal ok");
                resp.RenewalOK = (tmp is bool b) ? b : false;
            }

            // MagneticMedia (position 5 → substring(4, 1))
            {
                object tmp = ConvertField(msg.Substring(4, 1), "magnetic media");
                resp.MagneticMedia = (tmp is short s)
                    ? (SIPtype.Enum_MagneticMedia)s
                    : SIPtype.Enum_MagneticMedia.emmU; // default “Unknown”
            }

            // Desensitize (position 6 → substring(5, 1))
            {
                object tmp = ConvertField(msg.Substring(5, 1), "desensitize");
                resp.Desensitize = (tmp is short s)
                    ? (SIPtype.Enum_Desensitize)s
                    : SIPtype.Enum_Desensitize.ednU; // default “Unknown”
            }

            // TransactionDate (positions 7–24 → substring(6, 18))
            {
                object tmp = ConvertField(msg.Substring(6, 18), "transaction date");
                resp.TransactionDate = (tmp is DateTime dt) ? dt : DateTime.MinValue;
            }

            // 4b) Parse each two‐letter tag in the remainder string (after the first 24 chars)

            // InstitutionID “AO” → string
            {
                object tmp = ConvertField(FindField(remainder, "AO", fd), "AO");
                resp.InstitutionID = (tmp is string s) ? s : string.Empty;
            }

            // PatronIdentifier “AA” → string
            {
                object tmp = ConvertField(FindField(remainder, "AA", fd), "AA");
                resp.PatronIdentifier = (tmp is string s) ? s : string.Empty;
            }

            // ItemIdentifier “AB” → string
            {
                object tmp = ConvertField(FindField(remainder, "AB", fd), "AB");
                resp.ItemIdentifier = (tmp is string s) ? s : string.Empty;
            }

            // TitleIdentifier “AJ” → string
            {
                object tmp = ConvertField(FindField(remainder, "AJ", fd), "AJ");
                resp.TitleIdentifier = (tmp is string s) ? s : string.Empty;
            }

            // DueDate “AH” → DateTime
            {
                object tmp = ConvertField(FindField(remainder, "AH", fd), "AH");
                resp.DueDate = (tmp is DateTime dt) ? dt : DateTime.MinValue;
            }

            // BT → FeeType (enum backed by Int16)
            {
                string strFld = FindField(remainder, "BT", fd);
                object tmp = ConvertField(strFld, "BT");
                resp.FeeType = (tmp is short s)
                    ? (SIPtype.Enum_FeeType)s
                    : SIPtype.Enum_FeeType.eftOther; // default “Other”
            }

            // CI → SecurityInhibit (bool)
            {
                string strFld = FindField(remainder, "CI", fd);
                object tmp = ConvertField(strFld, "CI");
                resp.SecurityInhibit = (tmp is bool b) ? b : false;
            }

            // BH → CurrencyType (enum backed by Int16)
            {
                string strFld = FindField(remainder, "BH", fd);
                object tmp = ConvertField(strFld, "BH");
                resp.CurrencyType = (tmp is short s)
                    ? (SIPtype.Enum_CurrencyType)s
                    : SIPtype.Enum_CurrencyType.ectUSD; // default “USD”
            }

            // BV → FeeAmount (string)
            {
                string strFld = FindField(remainder, "BV", fd);
                object tmp = ConvertField(strFld, "BV");
                resp.FeeAmount = (tmp is string s) ? s : string.Empty;
            }

            // CK → MediaType (enum backed by Int16)
            {
                object tmp = ConvertField(FindField(remainder, "CK", fd), "CK");
                resp.MediaType = (tmp is short s)
                    ? (SIPtype.Enum_MediaType)s
                    : SIPtype.Enum_MediaType.emtOther; // default “Other”
            }

            // CH → ItemProperties (string)
            {
                object tmp = ConvertField(FindField(remainder, "CH", fd), "CH");
                resp.ItemProperties = (tmp is string s) ? s : string.Empty;
            }

            // BK → TransactionID (string)
            {
                object tmp = ConvertField(FindField(remainder, "BK", fd), "BK");
                resp.TransactionID = (tmp is string s) ? s : string.Empty;
            }

            // AF → ScreenMessage (string)
            {
                object tmp = ConvertField(FindField(remainder, "AF", fd), "AF");
                resp.ScreenMessage = (tmp is string s) ? s : string.Empty;
            }

            // AG → PrintLine (string)
            {
                object tmp = ConvertField(FindField(remainder, "AG", fd), "AG");
                resp.PrintLine = (tmp is string s) ? s : string.Empty;
            }

            return true;
        }


        public static bool CheckResponseCheckout(string msg, string fd)
        {
            string str_Renamed;
            short iCount;

            iCount = 2 + 1 + 1 + 1 + 1 + 18;
            if (Strings.Len(msg) < iCount)
                return false;
            
            str_Renamed = Strings.Mid(msg, iCount + 1, Strings.Len(msg) - iCount);

            return CheckField_ACS(Strings.Mid(msg, 1, 2), "Integer", true, 2, null/* Conversion error: Set to default value for this argument */, 12, 12) & CheckField_ACS(Strings.Mid(msg, 3, 1), "Boolean", true, 1, null/* Conversion error: Set to default value for this argument */, 0, 1) & CheckField_ACS(Strings.Mid(msg, 4, 1), "Boolean", true, 1, null/* Conversion error: Set to default value for this argument */, 0, 0) & CheckField_ACS(Strings.Mid(msg, 5, 1), "String", true, 1, null/* Conversion error: Set to default value for this argument */, 0, 2) & CheckField_ACS(Strings.Mid(msg, 6, 1), "String", true, 1, null/* Conversion error: Set to default value for this argument */, 0, 2) & CheckField_ACS(Strings.Mid(msg, 7, 18), "Date", true, 18, null/* Conversion error: Set to default value for this argument */, 0, 0) & CheckField_ACS(FindField(str_Renamed, "AO", fd), "String", true, 0, "AO", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AA", fd), "String", true, 0, "AA", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AB", fd), "String", true, 0, "AB", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AJ", fd), "String", true, 0, "AJ", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AH", fd), "String", true, 0, "AH", 0, 0) & CheckField_ACS(FindField(str_Renamed, "BT", fd), "Long", false, 2, "BT", 1, 99) & CheckField_ACS(FindField(str_Renamed, "CI", fd), "Boolean", false, 1, "CI", 0, 0) & CheckField_ACS(FindField(str_Renamed, "BH", fd), "String", false, 3, "BH", 1, 8) & CheckField_ACS(FindField(str_Renamed, "BV", fd), "Currency", false, 0, "BV", 0, 0) & CheckField_ACS(FindField(str_Renamed, "CK", fd), "Integer", false, 3, "CK", 0, 10) & CheckField_ACS(FindField(str_Renamed, "BK", fd), "String", false, 0, "BK", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AF", fd), "String", false, 0, "AF", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AG", fd), "String", false, 0, "AG", 0, 0);
        }


        //--------------------------------------------Patron Status---------------------------------------------------------------


        public static bool CheckSCPatronStatus(ref SIPtype.T_SC_PatronStatus cmd)
        {
            return CheckField_SC(cmd.Language, true, 3, 0, 27)
                && CheckField_SC(cmd.InstitutionID, true, 0, 0, 0)
                && CheckField_SC(cmd.PatronIdentifier, true, 0, 0, 0)
                && CheckField_SC(cmd.TerminalPassword, true, 0, 0, 0)
                && CheckField_SC(cmd.PatronPassword, true, 0, 0, 0);
        }


        //public static string FormatSCPatronStatus(ref SIPtype.T_SC_PatronStatus cmd, ref string fieldDelimiter)
        //{
        //    // Language is a numeric code in your VB – format as three digits:
        //    string language = cmd.Language.ToString("000");

        //    // TransactionDate → “yyyyMMdd    HHmmss” (four spaces between date & time)
        //    string transactionDate = cmd.TransactionDate
        //        .ToString("yyyyMMdd    HHmmss");

        //    // Build the SIP2 request string exactly as in your VB:
        //    return "23"
        //        + language
        //        + transactionDate
        //        + "AO" + cmd.InstitutionID + fieldDelimiter
        //        + "AA" + cmd.PatronIdentifier + fieldDelimiter
        //        + "AC" + cmd.TerminalPassword + fieldDelimiter
        //        + "AD" + cmd.PatronPassword + fieldDelimiter;
        //}


        //public static string FormatSCPatronStatus(ref SIPtype.T_SC_PatronStatus cmd, ref string FieldDelimiter)
        //{
            
        //        var withBlock = cmd;
        //        return "23" + Format(ChangeToString(withBlock.Language), "000") + Format(withBlock.TransactionDate, "yyyyMMdd    hhmmss") + "AO" + withBlock.InstitutionID + FieldDelimiter + "AA" + withBlock.PatronIdentifier + FieldDelimiter + "AC" + withBlock.TerminalPassword + FieldDelimiter + "AD" + withBlock.PatronPassword + FieldDelimiter;
            
        //}

        public static string FormatSCPatronStatus(ref T_SC_PatronStatus cmd,ref string fieldDelimiter)
        {
            var sb = new StringBuilder();

            // “23” prefix
            sb.Append("23");

            // Language as a 3-digit number (e.g. 001, 023, 123)
            // If cmd.Language is an enum:
            sb.Append(((int)cmd.Language).ToString("D3", CultureInfo.InvariantCulture));
            // If it's already an int, you can do: cmd.Language.ToString("D3")

            // TransactionDate formatted exactly as "yyyyMMdd    hhmmss"
            // (including the four literal spaces you had in VB)
            sb.Append(cmd.TransactionDate
                       .ToString("yyyyMMdd    hhmmss", CultureInfo.InvariantCulture));

            // The AO/AA/AC/AD fields, each followed by the delimiter
            sb.Append("AO").Append(cmd.InstitutionID).Append(fieldDelimiter)
              .Append("AA").Append(cmd.PatronIdentifier).Append(fieldDelimiter)
              .Append("AC").Append(cmd.TerminalPassword).Append(fieldDelimiter)
              .Append("AD").Append(cmd.PatronPassword).Append(fieldDelimiter);

            return sb.ToString();
        }


        public static bool CheckPatronStatus(string str)
        {
            // Must be exactly 14 chars
            if (string.IsNullOrEmpty(str) || str.Length != 14)
                return false;

            // Every character must be 'Y' or ' '
            foreach (char c in str)
            {
                if (c != 'Y' && c != ' ')
                    return false;
            }

            return true;
        }


        public static bool CheckResponsePatronStatus(string msg, string fd)
        {
            // must have at least the fixed‐width header (2 + 14 + 3 + 18 = 37 chars)
            const int prefixLength = 2 + 14 + 3 + 18;  // = 37
            if (msg.Length < prefixLength)
                return false;

            // remainder after the fixed header
            string remainder = msg.Length > prefixLength
                ? msg.Substring(prefixLength)
                : string.Empty;

            return
                // header “23” – 2 chars, integer, exactly 2 digits, value must be 24
                CheckField_ACS(msg.Substring(0, 2), "Integer", true, 2, null, 24, 24)

                // patron status code – 14 chars
                && CheckPatronStatus(msg.Substring(2, 14))

                // language – 3 chars, long
                && CheckField_ACS(msg.Substring(16, 3), "Long", true, 3, null, 0, 27)

                // transaction date – 18 chars, date
                && CheckField_ACS(msg.Substring(19, 18), "Date", true, 18, null, 0, 0)

                // AO InstitutionID
                && CheckField_ACS(FindField(remainder, "AO", fd), "String", true, 0, "AO", 0, 0)

                // AA PatronIdentifier
                && CheckField_ACS(FindField(remainder, "AA", fd), "String", true, 0, "AA", 0, 0)

                // AE PersonalName
                && CheckField_ACS(FindField(remainder, "AE", fd), "String", true, 0, "AE", 0, 0)

                // BL ValidPatron (Boolean, optional)
                && CheckField_ACS(FindField(remainder, "BL", fd), "Boolean", false, 1, "BL", 0, 0)

                // CQ ValidPatronPassword (Boolean, optional)
                && CheckField_ACS(FindField(remainder, "CQ", fd), "Boolean", false, 1, "CQ", 0, 0)

                // BH CurrencyType (Long, optional, 1–8)
                && CheckField_ACS(FindField(remainder, "BH", fd), "Long", false, 3, "BH", 1, 8)

                // BV FeeAmount (String, optional)
                && CheckField_ACS(FindField(remainder, "BV", fd), "String", false, 0, "BV", 0, 0)

                // AF ScreenMessage (String, optional)
                && CheckField_ACS(FindField(remainder, "AF", fd), "String", false, 0, "AF", 0, 0)

                // AG PrintLine (String, optional)
                && CheckField_ACS(FindField(remainder, "AG", fd), "String", false, 0, "AG", 0, 0)
            ;
        }


        public static bool ParseResponsePatronStatus(string msg, ref SIPtype.T_ACS_PatronStatus resp, string fd)
        {
            // 1) Bail out if the response fails basic validation
            if (!CheckResponsePatronStatus(msg, fd))
                return false;

            // 2) Peel off the fixed-width prefix (2 + 14 + 3 + 18 = 37 chars)
            const int prefixLength = 2 + 14 + 3 + 18; // = 37
                                                      // remainder holds all the tag-value pairs
            string remainder = msg.Length > prefixLength
                ? msg.Substring(prefixLength)
                : string.Empty;

            // 3) Parse the fixed fields
            // Header (positions 1–2)
            resp.Header = msg.Substring(0, 2);

            // ePatronStatus (positions 3–16, length 14)
            resp.ePatronStatus = (SIPtype.Enum_PatronStatus)ConvertField(msg.Substring(2, 14), "patron status");

            // Language (positions 17–19, length 3)
            //resp.Language = (short)ConvertField(msg.Substring(16, 3), "language");


            // TransactionDate (positions 20–37, length 18)
            resp.TransactionDate = (DateTime)ConvertField(msg.Substring(19, 18), "transaction date");

            // 4) Parse the variable-length fields from remainder
            // InstitutionID “AO”
            resp.InstitutionID = ConvertField(
                FindField(remainder, "AO", fd),
                "AO"
            ) as string;

            // PatronIdentifier “AA”
            resp.PatronIdentifier = ConvertField(
                FindField(remainder, "AA", fd),
                "AA"
            ) as string;

            // PersonalName “AE”
            resp.PersonalName = ConvertField(
                FindField(remainder, "AE", fd),
                "AE"
            ) as string;

            // ValidPatron “BL” → bool
            resp.ValidPatron = (bool)ConvertField(
                FindField(remainder, "BL", fd),
                "BL"
            );

            // ValidPatronPassword “CQ” → bool
            resp.ValidPatronPassword = (bool)ConvertField(
                FindField(remainder, "CQ", fd),
                "CQ"
            );

            // CurrencyType “BH” → enum
            //resp.CurrencyType = (SIPtype.Enum_CurrencyType)ConvertField(
            //    FindField(remainder, "BH", fd),---------------------------------->>>>>>>>>>>> FIX LANGUAGE AND CURRENCY FIELD
            //    "BH"
            //);


            // FeeAmount “BV” → string
            resp.FeeAmount = ConvertField(
                FindField(remainder, "BV", fd),
                "BV"
            ) as string;

            // ScreenMessage “AF”
            resp.ScreenMessage = ConvertField(
                FindField(remainder, "AF", fd),
                "AF"
            ) as string;

            // PrintLine “AG”
            resp.PrintLine = ConvertField(
                FindField(remainder, "AG", fd),
                "AG"
            ) as string;

            return true;
        }

        //----------------------------------------------------Patron Information----------------------------------------------------------------------------------

        public static bool CheckSCPatronInformation(ref SIPtype.T_SC_PatronInformation cmd)
        {
            return
                CheckField_SC(cmd.Language, true, 3, 0, 27) &&
                //CheckSummary(cmd.Summary) &&------->>>>>FIX  THIS ERROR
                CheckField_SC(cmd.InstitutionID, true, 0, 0, 0) &&
                CheckField_SC(cmd.PatronIdentifier, true, 0, 0, 0) &&
                CheckField_SC(cmd.TerminalPassword, false, 0, 0, 0) &&
                CheckField_SC(cmd.PatronPassword, false, 0, 0, 0) &&
                CheckField_SC(cmd.StartItem, false, 0, 0, 0) &&
                CheckField_SC(cmd.EndItem, false, 0, 0, 0);
        }

        public static bool CheckSummary(long Number)
        {
            // Dim i As Long
            // i = 0
            // While i < 10
            // If 2 ^ i And Number Then
            // CheckSummary = True
            // Exit Function
            // End If
            // i = i + 1
            // Wend

            return true;
        }

        public static string FormatSCPatronInformation(ref SIPtype.T_SC_PatronInformation cmd, string fieldDelimiter)
        {
            // Build any optional two‐letter fields
            string tmpAC = string.Empty;
            string tmpAD = string.Empty;
            string tmpBP = string.Empty;
            string tmpBQ = string.Empty;

            if (!string.IsNullOrEmpty(cmd.TerminalPassword))
                tmpAC = "AC" + cmd.TerminalPassword + fieldDelimiter;
            if (!string.IsNullOrEmpty(cmd.PatronPassword))
                tmpAD = "AD" + cmd.PatronPassword + fieldDelimiter;
            if (!string.IsNullOrEmpty(cmd.StartItem))
                tmpBP = "BP" + cmd.StartItem + fieldDelimiter;
            if (!string.IsNullOrEmpty(cmd.EndItem))
                tmpBQ = "BQ" + cmd.EndItem + fieldDelimiter;

            // Fixed‐width prefix:
            //  - “63” command identifier
            //  - Language as 3‐digit code
            //  - TransactionDate formatted “yyyyMMdd    hhmmss” (4 spaces between date and time)
            string languageField = ((int)cmd.Language).ToString("D3");
            string dateField = cmd.TransactionDate.ToString("yyyyMMdd    hhmmss");

            // Now concatenate everything in order
            return
                "63" +
                languageField +
                dateField +
                FormatSummary((int)cmd.Summary) +
                "AO" + cmd.InstitutionID + fieldDelimiter +
                "AA" + cmd.PatronIdentifier + fieldDelimiter +
                tmpAC +
                tmpAD +
                tmpBP +
                tmpBQ;
        }

        public static string FormatSummary(int number)
        {
            var sb = new StringBuilder();

            // Loop over bits 0 through 9
            for (int i = 0; i < 10; i++)
            {
                // If the i-th bit is set, append 'Y'; otherwise a space
                sb.Append(((number & (1 << i)) != 0) ? 'Y' : ' ');
            }

            return sb.ToString();
        }

        public static bool CheckResponsePatronInformation(string msg, string fd)
        {
            // 1) Guard against null or too-short message (must be ≥61 chars to include all fixed-width fields)
            const int prefixLength = 2 + 14 + 3 + 18 + 4 + 4 + 4 + 4 + 4 + 4; // = 61
            if (string.IsNullOrEmpty(msg) || msg.Length < prefixLength)
            {
                return false;
            }

            // 2) Peel off the fixed-width prefix and get the remainder for variable-length tags
            string remainder = msg.Substring(prefixLength);

            // 3) Perform each field check in turn, combining with &&
            bool ok =
                // Header (positions 1–2)
                CheckField_ACS(msg.Substring(0, 2), "Integer", true, 2, string.Empty, 64, 64)
                // PatronStatus summary bitmask (positions 3–16)
                && CheckPatronStatus(msg.Substring(2, 14))
                // Language (positions 17–19)
                && CheckField_ACS(msg.Substring(16, 3), "Long", true, 3, string.Empty, 0, 27)
                // TransactionDate (positions 20–37)
                && CheckField_ACS(msg.Substring(19, 18), "Date", true, 18, string.Empty, 0, 0)
                // Six 4-char integer fields at positions 38–61
                && CheckField_ACS(msg.Substring(37, 4), "Integer", true, 4, string.Empty, 0, 9999)
                && CheckField_ACS(msg.Substring(41, 4), "Integer", true, 4, string.Empty, 0, 9999)
                && CheckField_ACS(msg.Substring(45, 4), "Integer", true, 4, string.Empty, 0, 9999)
                && CheckField_ACS(msg.Substring(49, 4), "Integer", true, 4, string.Empty, 0, 9999)
                && CheckField_ACS(msg.Substring(53, 4), "Integer", true, 4, string.Empty, 0, 9999)
                && CheckField_ACS(msg.Substring(57, 4), "Integer", true, 4, string.Empty, 0, 9999)
                // Variable-length tagged fields in the remainder
                && CheckField_ACS(FindField(remainder, "AO", fd), "String", true, 0, "AO", 0, 0)
                && CheckField_ACS(FindField(remainder, "AA", fd), "String", true, 0, "AA", 0, 0)
                && CheckField_ACS(FindField(remainder, "AE", fd), "String", true, 0, "AE", 0, 0)
                && CheckField_ACS(FindField(remainder, "BZ", fd), "Integer", false, 4, "BZ", 0, 9999)
                && CheckField_ACS(FindField(remainder, "CA", fd), "Integer", false, 4, "CA", 0, 9999)
                && CheckField_ACS(FindField(remainder, "CB", fd), "Integer", false, 4, "CB", 0, 9999)
                && CheckField_ACS(FindField(remainder, "BL", fd), "Boolean", false, 1, "BL", 0, 0)
                && CheckField_ACS(FindField(remainder, "CQ", fd), "Boolean", false, 1, "CQ", 0, 0)
                && CheckField_ACS(FindField(remainder, "BH", fd), "Long", false, 3, "BH", 0, 7)
                && CheckField_ACS(FindField(remainder, "BV", fd), "String", false, 0, "BV", 0, 0)
                && CheckField_ACS(FindField(remainder, "CC", fd), "Currency", false, 0, "CC", 0, 0)
                && CheckField_ACS(FindField(remainder, "BD", fd), "String", false, 0, "BD", 0, 0)
                && CheckField_ACS(FindField(remainder, "BE", fd), "String", false, 0, "BE", 0, 0)
                && CheckField_ACS(FindField(remainder, "BF", fd), "String", false, 0, "BF", 0, 0)
                // Finally screen‐ and print‐line messages
                && CheckField_ACS(FindField(remainder, "AF", fd), "String", false, 0, "AF", 0, 0)
                && CheckField_ACS(FindField(remainder, "AG", fd), "String", false, 0, "AG", 0, 0);

            return ok;
        }

        public static bool ParseResponsePatronInformation(string msg, out SIPtype.T_ACS_PatronInformation resp, string fd)
        {
            // 1) Bail out if the response fails validation
            if (!CheckResponsePatronInformation(msg, fd))
            {
                resp = default;
                return false;
            }

            // 2) Peel off the fixed‐width prefix (2 + 14 + 3 + 18 + six×4 = 61 chars)
            const int prefixLength = 2 + 14 + 3 + 18 + 4 + 4 + 4 + 4 + 4 + 4; // = 61
            string remainder = msg.Substring(prefixLength);

            // 3) Initialize the out struct
            resp = new SIPtype.T_ACS_PatronInformation();

            // 4a) Fixed‐width fields:

            // Header (positions 1–2)
            resp.Header = (string)ChangeType(msg.Substring(0, 2), nameof(resp.Header));

            // Patron‐status bitmask (positions 3–16)
            resp.ePatronStatus = 0;
            string bitmask = msg.Substring(2, 14);
            for (int i = 0; i < bitmask.Length; i++)
            {
                if (bitmask[i] == 'Y')
                    resp.ePatronStatus |= (SIPtype.Enum_PatronStatus)(1 << i);
            }

            // Language (positions 17–19)
            resp.Language = (SIPtype.Enum_Language)ChangeType( msg.Substring(16, 3),nameof(resp.Language)
            );

            // TransactionDate (positions 20–37)
            resp.TransactionDate = (DateTime)ChangeType(msg.Substring(19, 18),nameof(resp.TransactionDate)
            );
                
            // Six fixed 4-char counts:
            resp.HoldItemsCount = (short)ChangeType(msg.Substring(37, 4), nameof(resp.HoldItemsCount)); 
            resp.OverdueItemsCount = (short)ChangeType(msg.Substring(41, 4), nameof(resp.OverdueItemsCount));
            resp.ChargedItemsCount = (short)ChangeType(msg.Substring(45, 4), nameof(resp.ChargedItemsCount));
            resp.FineItemsCount = (short)ChangeType(msg.Substring(49, 4), nameof(resp.FineItemsCount));
            resp.RecallItemCount = (short)ChangeType(msg.Substring(53, 4), nameof(resp.RecallItemCount));
            resp.UnavailableHoldsCount = (short)ChangeType(msg.Substring(57, 4), nameof(resp.UnavailableHoldsCount));

            // 4b) Variable‐length tagged fields:

            resp.InstitutionID = (string)ChangeType(FindField(remainder, "AO", fd), nameof(resp.InstitutionID));
            resp.PatronIdentifier = (string)ChangeType(FindField(remainder, "AA", fd), nameof(resp.PatronIdentifier));
            resp.PersonalName = (string)ChangeType(FindField(remainder, "AE", fd), nameof(resp.PersonalName));

            resp.HoldItemsLimit = (short)ChangeType(FindField(remainder, "BZ", fd), nameof(resp.HoldItemsLimit));
            resp.OverdueItemsLimit = (short)ChangeType(FindField(remainder, "CA", fd), nameof(resp.OverdueItemsLimit));
            resp.ChargedItemsLimit = (short)ChangeType(FindField(remainder, "CB", fd), nameof(resp.ChargedItemsLimit));

            resp.ValidPatron = (bool)ChangeType(FindField(remainder, "BL", fd), nameof(resp.ValidPatron));
            resp.ValidPatronPassword = (bool)ChangeType(FindField(remainder, "CQ", fd), nameof(resp.ValidPatronPassword));

            resp.CurrencyType = (SIPtype.Enum_CurrencyType)ChangeType(FindField(remainder, "BH", fd), nameof(resp.CurrencyType));
            resp.FeeAmount = (string)ChangeType(FindField(remainder, "BV", fd), nameof(resp.FeeAmount));
            resp.FeeLimit = ((string)ChangeType(FindField(remainder, "CC", fd), nameof(resp.FeeLimit)));



            resp.HoldItems = FindFieldArray(remainder, "AS", (short)resp.HoldItemsCount, fd);
            resp.OverdueItems = FindFieldArray(remainder, "AT", (short)resp.OverdueItemsCount, fd);
            resp.ChargedItems = FindFieldArray(remainder, "AU", (short)resp.ChargedItemsCount, fd);
            resp.FineItems = FindFieldArray(remainder, "AV", (short)resp.FineItemsCount, fd);
            resp.RecallItems = FindFieldArray(remainder, "BU", (short)resp.RecallItemCount, fd);
            resp.UnavailableHoldItems = FindFieldArray(remainder, "CD", (short)resp.UnavailableHoldsCount, fd);

            resp.HomeAddress = (string)ChangeType(FindField(remainder, "BD", fd), nameof(resp.HomeAddress));
            resp.EmailAddress = (string)ChangeType(FindField(remainder, "BE", fd), nameof(resp.EmailAddress));
            resp.HomePhoneNumber = (string)ChangeType(FindField(remainder, "BF", fd), nameof(resp.HomePhoneNumber));

            resp.ScreenMessage = (string)ChangeType(FindField(remainder, "AF", fd), "String");
            resp.PrintLine = (string)ChangeType(FindField(remainder, "AG", fd), "String");

            return true;
        }


        //public static object ChangeType(string dataStr, string typeStr)
        //    {
        //        object tmpData = null;

        //        switch (typeStr)
        //        {
        //            case "Integer":
        //                if (short.TryParse(dataStr, out short sVal))
        //                    tmpData = sVal;
        //                break;

        //            case "Long":
        //                // Bitmask from a string of 'Y'/'N'
        //                int lVal = 0;
        //                for (int i = 0; i < dataStr.Length; i++)
        //                {
        //                    if (dataStr[i] == 'Y')
        //                        lVal |= 1 << i;
        //                }
        //                tmpData = lVal;
        //                break;

        //            case "Boolean":
        //                if (dataStr == "Y" || dataStr == "1")
        //                    tmpData = true;
        //                else if (dataStr == "N" || dataStr == "0")
        //                    tmpData = false;
        //                break;

        //            case "Currency":
        //                // Format as local currency string
        //                if (int.TryParse(dataStr, out int cVal))
        //                    tmpData = cVal.ToString("C", CultureInfo.CurrentCulture);
        //                break;

        //            case "String":
        //            case "Nothing":
        //                tmpData = dataStr;
        //                break;

        //            case "Date":
        //                // Expect "YYYYMMDDZZZZHHMMSS" or at least 18 chars
        //                if (!string.IsNullOrEmpty(dataStr) && dataStr.Length >= 18)
        //                {
        //                    if (int.TryParse(dataStr.Substring(0, 4), out int yr) &&
        //                        int.TryParse(dataStr.Substring(4, 2), out int mo) &&
        //                        int.TryParse(dataStr.Substring(6, 2), out int dy) &&
        //                        int.TryParse(dataStr.Substring(12, 2), out int hh) &&
        //                        int.TryParse(dataStr.Substring(14, 2), out int mm) &&
        //                        int.TryParse(dataStr.Substring(16, 2), out int ss))
        //                    {
        //                        tmpData = new DateTime(yr, mo, dy, hh, mm, ss);
        //                    }
        //                }
        //                break;

        //            default:
        //                // Unknown type – return the raw string
        //                tmpData = dataStr;
        //                break;
        //        }

        //        return tmpData;
        //    }

        public static string[] FindFieldArray(string str, string subStr, short di, string fieldDelimiter)
        {
            // Prepare the result array (will hold up to di entries)
            var result = new string[di];
            int count = 0;

            for (int pos = 0; pos < str.Length && count < di; pos++)
            {
                bool isAtStart = pos == 0
                                 && pos + subStr.Length <= str.Length
                                 && str.Substring(pos, subStr.Length) == subStr;
                bool isAfterDelimiter = pos > 0
                                        && pos + subStr.Length <= str.Length
                                        && str.Substring(pos, subStr.Length) == subStr
                                        && str[pos - 1].ToString() == fieldDelimiter;

                if (isAtStart || isAfterDelimiter)
                {
                    // Find end of this field (next delimiter or end of string)
                    int end = str.IndexOf(fieldDelimiter, pos);
                    if (end < 0) end = str.Length;

                    // Extract the entire tag+value, then drop the two‐char tag prefix
                    string fullField = str.Substring(pos, end - pos);
                    result[count++] = fullField.Substring(subStr.Length);

                    // Advance past this field
                    pos = end;
                }
            }

            return result;
        }

        //======================================================================================================================================================

        public static Object ConvertField(string field, string fieldID)
        {
            if (field == null) return false;

            switch (fieldID)
            {
                // 1-char flags "Y"/"N"

                case "AU":
                case "BI":
                case "CI":
                case "BL":
                case "CQ":
                case "ACS renewal policy":
                case "alert":
                case "available":
                case "card retained":
                case "checkin ok":
                case "checkout ok":
                case "end session":
                case "no block":
                case "off-line ok":
                case "on-line status":
                case "payment accepted":
                case "renewal ok":
                case "resensitize":
                case "SC renewal policy":
                case "status update ok":
                case "third party allowed":
                    if (field == "Y") return true;
                    if (field == "N") return false;
                    return null;

                // 1-char "1"/"0" for OK
                case "ok":
                    if (field == "1") return true;
                    if (field == "0") return false;
                    return null;

                // Variable-length string fields & protocol/version identifiers
                case "AL":
                case "AP":
                case "BE":
                case "BQ":
                case "AV":
                case "AS":
                case "AM":
                case "CP":
                case "CO":
                case "CN":
                case "AT":
                case "BG":
                case "AA":
                case "AD":
                case "AQ":
                case "AE":
                case "BS":
                case "AG":
                case "BU":
                case "BM":
                case "AF":
                case "AN":
                case "AC":
                case "AJ":
                case "BK":
                case "CD":
                case "BN":
                case "AO":
                case "AB":
                case "protocol version":
                case "PWD algorithm":
                case "UID algorithm":
                    return field;

                // 16-bit signed integer
                case "CB":
                //case "BQ": Error after VB to C# because of two "BQ" existence in switch case
                case "BZ":
                case "CF":
                case "BD":
                case "BF":
                case "CH":
                case "AY":
                case "CK":
                case "CA":
                case "BR":
                case "CL":
                case "charged items count":
                case "fine items count":
                case "hold items count":
                case "overdue items count":
                case "recall items count":
                case "unavailable holds count":
                case "max print width":
                case "renewed count":
                case "unrenewed count":
                case "retries allowed":
                case "timeout period":
                    if (short.TryParse(field, out short sVal))
                        return sVal;
                    return null;

                // 32-bit signed integer (CI removed)
                case "BT": /*case "CI":*/
                case "BY":
                case "language":
                    if (short.TryParse(field, out short cVal))
                        return cVal;
                    return null;
                case "payment type":
                case "status code":
                    if (int.TryParse(field, out int iVal))
                        return iVal;
                    return null;

                // Double
                case "BV":
                case "CC":
                    if (double.TryParse(field, out double dVal))
                        return dVal;
                    else
                        return null;
                    //return null;

                // Currency type
                case "BH":

                    switch (field)
                    {
                        case "USD":
                            return SIPtype.Enum_CurrencyType.ectUSD;
                        case "CAD":
                            return SIPtype.Enum_CurrencyType.ectCAD;
                        case "GBP":
                            return SIPtype.Enum_CurrencyType.ectGBP;
                        case "FRF":
                            return SIPtype.Enum_CurrencyType.ectFRF;
                        case "DEM":
                            return SIPtype.Enum_CurrencyType.ectDEM;
                        case "ITL":
                            return SIPtype.Enum_CurrencyType.ectITL;
                        case "ESP":
                            return SIPtype.Enum_CurrencyType.ectESP;
                        case "JPY":
                            return SIPtype.Enum_CurrencyType.ectJPY;
                        default:
                            return null;
                    }
                //switch(field)
                //{
                //    case "USD":
                //        return SIPtype.Enum_CurrencyType.ectUSD;
                //        break;
                //    case "CAD":
                //        return SIPtype.Enum_CurrencyType.ectCAD;
                //    case "GBP":
                //        return SIPtype.Enum_CurrencyType.ectGBP;
                //    case "FRF":
                //        return SIPtype.Enum_CurrencyType.ectFRF;
                //    case "DEM":
                //        return SIPtype.Enum_CurrencyType.ectDEM;
                //    case "ITL":
                //        return SIPtype.Enum_CurrencyType.ectITL;
                //    case "ESP":
                //        return SIPtype.Enum_CurrencyType.ectESP;
                //    case "JPY":
                //        return SIPtype.Enum_CurrencyType.ectJPY;
                //    default:

                //        break; 
                //"USD" => SIPtype.Enum_CurrencyType.ectUSD,
                //"CAD" => SIPtype.Enum_CurrencyType.ectCAD,
                //"GBP" => SIPtype.Enum_CurrencyType.ectGBP,
                //"FRF" => SIPtype.Enum_CurrencyType.ectFRF,
                //"DEM" => SIPtype.Enum_CurrencyType.ectDEM,
                //"ITL" => SIPtype.Enum_CurrencyType.ectITL,
                //"ESP" => SIPtype.Enum_CurrencyType.ectESP,
                //"JPY" => SIPtype.Enum_CurrencyType.ectJPY,
                //_ => (SIPtype.Enum_CurrencyType?)null


                // Single-char date/time tag
                case "AH":
                    //if (DateTime.TryParse(field, out DateTime dt))
                    //    return dt;
                    //else
                    //    return null;

                    // Date/time in "YYYYMMDDZZZZHHMMSS"



                    // SIP2 “AH” field comes in as “MM/dd/yyyy hh:mm:ss tt”
                    // e.g. "09/27/2012 11:59:00 PM"
                    const string sip2AhFormat = "MM/dd/yyyy hh:mm:ss tt";

                    // Trim any stray spaces before parsing
                    var trimmedField = field?.Trim();
                    if (trimmedField == null)
                        return null;

                    if (DateTime.TryParseExact(
                            trimmedField,
                            sip2AhFormat,
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out DateTime parsed))
                    {
                        return parsed;
                    }
                    else
                    {
                        return null;
                    }
                case "CM":
                case "CJ":
                case "date/time sync":
                case "nb due date":
                case "return date":
                case "transaction date":
                    if (field.Length >= 17)
                    {
                        string fmt =
                            $"{field.Substring(0, 4)}/" +
                            $"{field.Substring(4, 2)}/" +
                            $"{field.Substring(6, 2)} " +
                            $"{field.Substring(12, 2)}:" +
                            $"{field.Substring(14, 2)}:" +
                            $"{field.Substring(16, 2)}";
                        if (DateTime.TryParse(fmt, out DateTime dt2))
                            return dt2;
                    }
                    return null;

                // Summary/patron-status bitmask
                case "summary":
                case "BX":
                case "patron status":
                    int mask = 0;
                    for (int idx = 0; idx < field.Length && idx < 32; idx++)
                        if (field[idx] == 'Y')
                            mask |= 1 << idx;
                    return mask;

                // Magnetic-media enum
                case "magnetic media":
                    if (field == "Y")
                    {
                        return SIPtype.Enum_MagneticMedia.emmY;
                    }
                    if (field == "N")
                    {
                        return SIPtype.Enum_MagneticMedia.emmN;
                    }
                    if (field == "U")
                    {
                        return SIPtype.Enum_MagneticMedia.emmU;
                    }
                    return null;
                //return field switch
                //{
                //    "Y" => SIPtype.Enum_MagneticMedia.emmY,
                //    "N" => SIPtype.Enum_MagneticMedia.emmN,
                //    "U" => SIPtype.Enum_MagneticMedia.emmU,
                //    _ => (SIPtype.Enum_MagneticMedia?)null
                //};

                // Desensitize enum
                case "desensitize":
                    if (field == "Y")
                    {
                        return SIPtype.Enum_Desensitize.ednY;
                    }
                    if (field == "N")
                    {
                        return SIPtype.Enum_Desensitize.ednN;
                    }
                    if (field == "U")
                    {
                        return SIPtype.Enum_Desensitize.ednU;
                    }
                    return null;
                //return field switch
                //{
                //    "Y" => SIPtype.Enum_Desensitize.ednY,
                //    "N" => SIPtype.Enum_Desensitize.ednN,
                //    "U" => SIPtype.Enum_Desensitize.ednU,
                //    _ => (SIPtype.Enum_Desensitize?)null
                //};

                default:
                    return null;
            }
        }




        public static bool CheckResponseCheckin(string msg, string fd)
        {
            // Compute the fixed‐length header size (2 + 1 + 1 + 1 + 1 + 18 = 24)
            int iCount = 2 + 1 + 1 + 1 + 1 + 18;

            // If the message is too short, fail immediately
            if (msg.Length < iCount)
                return false;

            // Remainder of the message after the fixed header
            string remainder = msg.Substring(iCount);

            // Perform all the same checks as the VB version, using zero‐based Substring
            return
                CheckField_ACS(msg.Substring(0, 2), "Integer", true, 2, "", 10, 10) &&  // Mid(msg,1,2)
                CheckField_ACS(msg.Substring(2, 1), "Boolean", true, 1, "", 0, 0) &&  // Mid(msg,3,1)
                CheckField_ACS(msg.Substring(3, 1), "Boolean", true, 1, "", 0, 0) &&  // Mid(msg,4,1)
                CheckField_ACS(msg.Substring(4, 1), "String", true, 1, "", 0, 2) &&  // Mid(msg,5,1)
                CheckField_ACS(msg.Substring(5, 1), "Boolean", true, 1, "", 0, 0) &&  // Mid(msg,6,1)
                CheckField_ACS(msg.Substring(6, 18), "Date", true, 18, "", 0, 0) &&  // Mid(msg,7,18)

                CheckField_ACS(FindField(remainder, "AO", fd), "String", true, 0, "AO", 0, 0) &&
                CheckField_ACS(FindField(remainder, "AB", fd), "String", true, 0, "AB", 0, 0) &&
                CheckField_ACS(FindField(remainder, "AQ", fd), "String", true, 0, "AQ", 0, 0) &&

                CheckField_ACS(FindField(remainder, "AJ", fd), "String", false, 0, "AJ", 0, 0) &&
                CheckField_ACS(FindField(remainder, "CL", fd), "String", false, 0, "CL", 0, 0) &&
                CheckField_ACS(FindField(remainder, "AA", fd), "String", false, 0, "AA", 0, 0) &&

                CheckField_ACS(FindField(remainder, "CK", fd), "Long", false, 3, "AJ", 0, 10) &&
                CheckField_ACS(FindField(remainder, "CH", fd), "String", false, 0, "CH", 0, 0) &&
                CheckField_ACS(FindField(remainder, "AJ", fd), "String", false, 0, "AJ", 0, 0) &&

                CheckField_ACS(FindField(remainder, "AF", fd), "String", false, 0, "AF", 0, 0) &&
                CheckField_ACS(FindField(remainder, "AG", fd), "String", false, 0, "AG", 0, 0);
        }



        //public static object ConvertField(string field, string fieldID)
        //{
        //    int l;
        //    string strRenamed;

        //    switch (fieldID)
        //    {
        //        // Boolean fields: "Y" or "N"
        //        case "AU":
        //        case "BI":
        //        case "CI":
        //        case "BL":
        //        case "CQ":
        //        case "ACS renewal policy":
        //        case "alert":
        //        case "available":
        //        case "card retained":
        //        case "checkin ok":
        //        case "checkout ok":
        //        case "end session":
        //        case "no block":
        //        case "off-line ok":
        //        case "on-line status":
        //        case "payment accepted":
        //        case "renewal ok":
        //        case "resensitize":
        //        case "SC renewal policy":
        //        case "status update ok":
        //        case "third party allowed":
        //            return field == "Y" ? true : field == "N" ? false : null;

        //        // Boolean: "1" or "0"
        //        case "ok":
        //            return field == "1" ? true : field == "0" ? false : null;

        //        // Direct string passthrough
        //        case "AL":
        //        case "AP":
        //        case "BE":
        //        case "BQ":
        //        case "AV":
        //        case "AS":
        //        case "AM":
        //        case "CP":
        //        case "CO":
        //        case "CN":
        //        case "AT":
        //        case "BG":
        //        case "AA":
        //        case "AD":
        //        case "AQ":
        //        case "AE":
        //        case "BS":
        //        case "AG":
        //        case "BU":
        //        case "BM":
        //        case "AF":
        //        case "AN":
        //        case "AC":
        //        case "AJ":
        //        case "BK":
        //        case "CD":
        //        case "BN":
        //        case "AO":
        //        case "AB":
        //        case "protocol version":
        //        case "PWD algorithm":
        //        case "UID algorithm":
        //            return field;

        //        // 16-bit integer
        //        case "CB":
        //        case "BZ":
        //        case "CF":
        //        case "BD":
        //        case "BF":
        //        case "CH":
        //        case "AY":
        //        case "CK":
        //        case "CA":
        //        case "BR":
        //        case "CL":
        //        case "charged items count":
        //        case "fine items count":
        //        case "hold items count":
        //        case "overdue items count":
        //        case "recall items count":
        //        case "unavailable holds count":
        //        case "max print width":
        //        case "renewed count":
        //        case "unrenewed count":
        //        case "retries allowed":
        //        case "timeout period":
        //            if (short.TryParse(field, out short sVal))
        //                return sVal;
        //            else
        //                return null;

        //        // 32-bit integer
        //        case "BT":
        //        case "CI":
        //        case "BY":
        //        case "language":
        //        case "payment type":
        //        case "status code":
        //            if (int.TryParse(field, out int iVal))
        //                return iVal;
        //            else
        //                return null;

        //        // Double
        //        case "BV":
        //        case "CC":
        //            if (double.TryParse(field, out double dVal))
        //                return dVal;
        //            else
        //                return null;

        //        // Enum_CurrencyType
        //        case "BH":
        //            return field switch
        //            {
        //                "USD" => SIPtype.Enum_CurrencyType.ectUSD,
        //                "CAD" => SIPtype.Enum_CurrencyType.ectCAD,
        //                "GBP" => SIPtype.Enum_CurrencyType.ectGBP,
        //                "FRF" => SIPtype.Enum_CurrencyType.ectFRF,
        //                "DEM" => SIPtype.Enum_CurrencyType.ectDEM,
        //                "ITL" => SIPtype.Enum_CurrencyType.ectITL,
        //                "ESP" => SIPtype.Enum_CurrencyType.ectESP,
        //                "JPY" => SIPtype.Enum_CurrencyType.ectJPY,
        //                _ => null
        //            };

        //        // AH – regular date
        //        case "AH":
        //            if (DateTime.TryParse(field, out DateTime dateVal1))
        //                return dateVal1;
        //            else
        //                return null;

        //        // Date/time: YYYYMMDD____HHMMSS (4 spaces between date and time)
        //        case "CM":
        //        case "CJ":
        //        case "date/time sync":
        //        case "nb due date":
        //        case "return date":
        //        case "transaction date":
        //            if (field.Length >= 17)
        //            {
        //                try
        //                {
        //                    strRenamed = field.Substring(0, 4) + "/" +
        //                                 field.Substring(4, 2) + "/" +
        //                                 field.Substring(6, 2) + " " +
        //                                 field.Substring(12, 2) + ":" +
        //                                 field.Substring(14, 2) + ":" +
        //                                 field.Substring(16, 2);
        //                    if (DateTime.TryParse(strRenamed, out DateTime dateVal2))
        //                        return dateVal2;
        //                }
        //                catch
        //                {
        //                    return null;
        //                }
        //            }
        //            return null;

        //        // Bitfield to integer (patron status, summary, BX)
        //        case "summary":
        //        case "BX":
        //        case "patron status":
        //            l = 0;
        //            for (int i = 0; i < Math.Min(field.Length, 32); i++)
        //            {
        //                if (field[i] == 'Y')
        //                    l += (1 << i);
        //            }
        //            return l;

        //        // Magnetic media enum
        //        case "magnetic media":
        //            return field switch
        //            {
        //                "Y" => SIPtype.Enum_MagneticMedia.emmY,
        //                "N" => SIPtype.Enum_MagneticMedia.emmN,
        //                "U" => SIPtype.Enum_MagneticMedia.emmU,
        //                _ => null
        //            };

        //        // Desensitize enum
        //        case "desensitize":
        //            return field switch
        //            {
        //                "Y" => SIPtype.Enum_Desensitize.ednY,
        //                "N" => SIPtype.Enum_Desensitize.ednN,
        //                "U" => SIPtype.Enum_Desensitize.ednU,
        //                _ => null
        //            };

        //        // Default fallback
        //        default:
        //            // You may optionally log: $"Unknown field ID: {fieldID}"
        //            return null;
        //    }
        //}

        //public static bool CheckResponsePatronStatus(string msg, string fd)
        //{
        //    // VB iCount = 2 + 14 + 3 + 18
        //    int iCount = 2 + 14 + 3 + 18;

        //    // If Len(msg) < iCount Then … Exit Function
        //    if (msg.Length < iCount)
        //        return false;

        //    // str_Renamed = Mid(msg, iCount+1, Len(msg)-iCount)
        //    string strRenamed = msg.Substring(iCount);

        //    // Build up the AND-chain
        //    bool isValid =
        //        // CheckField_ACS(Mid(msg,1,2), "Integer", True, 2, , 24, 24)
        //        CheckField_ACS(
        //            msg.Substring(0, 2),
        //            "Integer",
        //            true,
        //            2,
        //            string.Empty,   // VB omitted 5th param
        //            24,
        //            24
        //        )
        //        // And CheckPatronStatus(Mid(msg,3,14))
        //        && CheckPatronStatus(msg.Substring(2, 14))
        //        // And CheckField_ACS(Mid(msg,17,3), "Long", True, 3, , 0, 27)
        //        && CheckField_ACS(
        //            msg.Substring(16, 3),
        //            "Long",
        //            true,
        //            3,
        //            string.Empty,
        //            0,
        //            27
        //        )
        //        // And CheckField_ACS(Mid(msg,20,18), "Date", True, 18, , 0, 0)
        //        && CheckField_ACS(
        //            msg.Substring(19, 18),
        //            "Date",
        //            true,
        //            18,
        //            string.Empty,
        //            0,
        //            0
        //        )
        //        // And CheckField_ACS(FindField(str_Renamed, "AO", fd), "String", True, 0, "AO", 0, 0)
        //        && CheckField_ACS(FindField(strRenamed, "AO", fd), "String", true, 0, "AO", 0, 0)
        //        && CheckField_ACS(FindField(strRenamed, "AA", fd), "String", true, 0, "AA", 0, 0)
        //        && CheckField_ACS(FindField(strRenamed, "AE", fd), "String", true, 0, "AE", 0, 0)
        //        // And CheckField_ACS(FindField(str_Renamed, "BL", fd), "Boolean", False, 1, "BL", 0, 0)
        //        && CheckField_ACS(FindField(strRenamed, "BL", fd), "Boolean", false, 1, "BL", 0, 0)
        //        && CheckField_ACS(FindField(strRenamed, "CQ", fd), "Boolean", false, 1, "CQ", 0, 0)
        //        && CheckField_ACS(FindField(strRenamed, "BH", fd), "Long", false, 3, "BH", 1, 8)
        //        && CheckField_ACS(FindField(strRenamed, "BV", fd), "String", false, 0, "BV", 0, 0)
        //        && CheckField_ACS(FindField(strRenamed, "AF", fd), "String", false, 0, "AF", 0, 0)
        //        && CheckField_ACS(FindField(strRenamed, "AG", fd), "String", false, 0, "AG", 0, 0)
        //        ;

        //    return isValid;
        //}

        //public static bool ParseResponsePatronStatus(string msg, ref SIPtype.T_ACS_PatronStatus resp, string fd)
        //{
        //    string strRenamed;
        //    short iCount;
        //    string strFld;

        //    // Validate response message first
        //    if (!CheckResponsePatronStatus(msg, fd))
        //    {
        //        return false;
        //    }

        //    iCount = (short)(2 + 14 + 3 + 18); // static field prefix
        //    strRenamed = msg.Substring(iCount, msg.Length - iCount); // like Mid(msg, iCount+1, ...)

        //    // Parse fixed fields
        //    resp.Header = msg.Substring(0, 2); // Mid(msg, 1, 2)
        //    resp.ePatronStatus = ConvertField(msg.Substring(2, 14), "patron status"); // Mid(msg, 3, 14)
        //    resp.Language = ConvertField(msg.Substring(16, 3), "language"); // Mid(msg, 17, 3)
        //    resp.TransactionDate = ConvertField(msg.Substring(19, 18), "transaction date"); // Mid(msg, 20, 18)

        //    // Parse delimited fields
        //    resp.InstitutionID = ConvertField(FindField(strRenamed, "AO", fd), "AO");
        //    resp.PatronIdentifier = ConvertField(FindField(strRenamed, "AA", fd), "AA");
        //    resp.PersonalName = ConvertField(FindField(strRenamed, "AE", fd), "AE");

        //    strFld = FindField(strRenamed, "BL", fd);
        //    resp.ValidPatron = ConvertField(strFld, "BL");

        //    strFld = FindField(strRenamed, "CQ", fd);
        //    resp.ValidPatronPassword = ConvertField(strFld, "CQ");

        //    strFld = FindField(strRenamed, "BH", fd);
        //    resp.CurrencyType = ConvertField(strFld, "BH");

        //    strFld = FindField(strRenamed, "BV", fd);
        //    resp.FeeAmount = ConvertField(strFld, "BV");

        //    resp.ScreenMessage = ConvertField(FindField(strRenamed, "AF", fd), "AF");
        //    resp.PrintLine = ConvertField(FindField(strRenamed, "AG", fd), "AG");

        //    return true;
        //}









        public static bool CheckField_SC(object ValueOfField , bool Required, int Length, int Min = 0, int Max = 0)


        {
            bool CheckField_SCRet = default;
            try
            {

                if (Information.TypeName(ValueOfField) == "Empty" & Required == true)
                {
                    CheckField_SCRet = false;
                    return CheckField_SCRet;
                }

                if (Length > 0)
                {
                    if (Information.TypeName(ValueOfField) == "String" & Strings.Len(ValueOfField) != Length)
                    {
                        CheckField_SCRet = false;
                        return CheckField_SCRet;
                    }
                }

                if (Information.TypeName(ValueOfField) == "Integer" | Information.TypeName(ValueOfField) == "Long")
                {
                    {
                        if ((Convert.ToInt32(ValueOfField) < Min) | Convert.ToInt32 (ValueOfField) > Max)
                        {
                           // CheckField_SC = false;
                            return false;
                        }
                    }

                }

                CheckField_SCRet = true;
                return CheckField_SCRet;
            }
            catch
            {

                Information.Err().Clear();
                CheckField_SCRet = false;
                // CheckField_SC = false;
                return false;
            }
        }

        public static string FormatSCItemInformation(ref SIPtype.T_SC_ItemInformation cmd, ref string FieldDelimiter)
        {
            string FormatSCItemInformationRet = default;
            var tmpAC = default(string);
            if (Information.TypeName(cmd.TerminalPassword) != "Empty")
                tmpAC = "AC" + cmd.TerminalPassword + FieldDelimiter;

            FormatSCItemInformationRet = "17" + Strings.Format(cmd.TransactionDate, "yyyyMMdd    hhmmss") + "AO" + cmd.InstitutionID + FieldDelimiter + "AB" + cmd.ItemIdentifier + FieldDelimiter + tmpAC;
            return FormatSCItemInformationRet;
        }


        public static bool CheckSCLogin(ref SIPtype.T_SC_Login cmd)
        {
            bool CheckSCLoginRet = default;
            CheckSCLoginRet = CheckField_SC(cmd.UIDAlgorithm, true, 1, 0, 0) & CheckField_SC(cmd.PWDAlgorithm, true, 1, 0, 0) & CheckField_SC(cmd.LoginUserID, true, 0, 0, 0) & CheckField_SC(cmd.LoginPassword, true, 0, 0, 0) & CheckField_SC(cmd.LocationCode, false, 0, 0, 0);



            return CheckSCLoginRet;
        }


        public static string FormatSCLogin(ref SIPtype.T_SC_Login cmd, ref string FieldDelimiter)
        {
            string FormatSCLoginRet = default;
            var tmpCP = default(string);

            if (Information.TypeName(cmd.LocationCode) != "Empty")
                tmpCP = "CP" + cmd.LocationCode + FieldDelimiter;

            FormatSCLoginRet = "93" + cmd.UIDAlgorithm + cmd.PWDAlgorithm + "CN" + cmd.LoginUserID + FieldDelimiter + "CO" + cmd.LoginPassword + FieldDelimiter + tmpCP;
            return FormatSCLoginRet;
        }

        public static bool CheckSCSCStatus(ref SIPtype.T_SC_SCStatus cmd)
        {
            bool CheckSCSCStatusRet = default;
            CheckSCSCStatusRet = CheckField_SC(cmd.StatusCode, true, 1, 0, 2) & CheckField_SC(cmd.MaxPrintWidth, true, 3, 0, 999) & CheckVersion(cmd.ProtocolVersion);

            return CheckSCSCStatusRet;
        }

        public static bool CheckVersion(string str)
        {
            bool CheckVersionRet = default;
            CheckVersionRet = Operators.CompareString(Strings.Mid(str, 1, 1), "0", false) >= 0 & Operators.CompareString(Strings.Mid(str, 1, 1), "9", false) <= 0 & Strings.Mid(str, 2, 1) == "." & Operators.CompareString(Strings.Mid(str, 3, 1), "0", false) >= 0 & Operators.CompareString(Strings.Mid(str, 3, 1), "9", false) <= 0 & Operators.CompareString(Strings.Mid(str, 4, 1), "0", false) >= 0 & Operators.CompareString(Strings.Mid(str, 4, 1), "9", false) <= 0;

            return CheckVersionRet;
        }

        public static string FormatSCSCStatus(ref SIPtype.T_SC_SCStatus cmd, ref string FieldDelimiter)
        {
            string FormatSCSCStatusRet = default;
            FormatSCSCStatusRet = "99" + ChangeToString(cmd.StatusCode) + Strings.Format(cmd.MaxPrintWidth, "00#") + cmd.ProtocolVersion;
            return FormatSCSCStatusRet;
        }

        public static string ChangeToString(object InValue)
        {
            string ChangeToStringRet = default;
            if (Information.TypeName(InValue) == "Boolean")
            {
                if (Conversions.ToString(InValue) == "False")
                {
                    ChangeToStringRet = "N";
                }
                else
                {
                    ChangeToStringRet = "Y";
                }
            }
            else
            {
                ChangeToStringRet = Conversions.ToString(InValue);
            }

            return ChangeToStringRet;
        }

        public static string FormatSCACSResend(ref SIPtype.T_SC_ACSResend cmd, ref string FieldDelimiter)
        {
            string FormatSCACSResendRet = default;
            FormatSCACSResendRet = "97";
            return FormatSCACSResendRet;
        }

        public static bool ParseResponseItemInformation(string msg, ref SIPtype.T_ACS_ItemInformation resp, string fd)
        {
            bool ParseResponseItemInformationRet = default;

            string str_Renamed;
            short iCount;

            if (!CheckResponseItemInformation(msg, fd))
            {
                ParseResponseItemInformationRet = false;
                return ParseResponseItemInformationRet;
            }

            iCount = 2 + 2 + 2 + 2 + 18;
            str_Renamed = Strings.Mid(msg, iCount + 1, Strings.Len(msg) - iCount);

            resp.Header = (string)ChangeType(Strings.Mid(msg, 1, 2), Information.TypeName(resp.Header));
            resp.CirculationStatus = (SIPtype.Enum_CirculationStatus)Convert.ToInt32(ChangeType(Strings.Mid(msg, 3, 2), Information.TypeName(resp.CirculationStatus)));
            resp.SecurityMarker = (SIPtype.Enum_SecurityMarker)Convert.ToInt32(ChangeType(Strings.Mid(msg, 5, 2), Information.TypeName(resp.SecurityMarker)));
            resp.FeeType = (SIPtype.Enum_FeeType)Convert.ToInt32(ChangeType(Strings.Mid(msg, 7, 2), Information.TypeName(resp.FeeType)));
            resp.TransactionDate =(DateTime) ChangeType(Strings.Mid(msg, 9, 18), Information.TypeName(resp.TransactionDate));
           // resp.HoldQueueLength = Convert.ToInt32(ChangeType(FindField(str_Renamed, "CF", fd), Information.TypeName(resp.HoldQueueLength)));
           // resp.DueDate =(DateTime) ChangeType(FindField(str_Renamed, "AH", fd), Information.TypeName(resp.DueDate));
            //resp.RecallDate = (DateTime)  ChangeType(FindField(str_Renamed, "CJ", fd), Information.TypeName(resp.RecallDate));
           // resp.HoldPickupDate =   (DateTime) ChangeType(FindField(str_Renamed, "CM", fd), Information.TypeName(resp.HoldPickupDate));
            resp.ItemIdentifier = (string)ChangeType(FindField(str_Renamed, "AB", fd), Information.TypeName(resp.ItemIdentifier));
            resp.TitleIdentifier = (string)ChangeType(FindField(str_Renamed, "AJ", fd), Information.TypeName(resp.TitleIdentifier));
            resp.Owner =  (string) ChangeType(FindField(str_Renamed, "BG", fd), Information.TypeName(resp.Owner));
            resp.CurrencyType =(SIPtype.Enum_CurrencyType)Convert.ToInt32(ChangeType(FindField(str_Renamed, "BH", fd), Information.TypeName(resp.CurrencyType)));
            resp.FeeAmount = (string)ChangeType(FindField(str_Renamed, "BV", fd), Information.TypeName(resp.FeeAmount));
            resp.MediaType = (SIPtype.Enum_MediaType)Convert.ToInt32(ChangeType(FindField(str_Renamed, "CK", fd), Information.TypeName(resp.MediaType)));
            resp.PermanentLocation = (string)ChangeType(FindField(str_Renamed, "AQ", fd), Information.TypeName(resp.PermanentLocation));
            resp.CurrentLocation = (string)ChangeType(FindField(str_Renamed, "AP", fd), Information.TypeName(resp.CurrentLocation));
            resp.ItemProperties = (string)ChangeType(FindField(str_Renamed, "CS", fd), Information.TypeName(resp.ItemProperties));

            resp.ScreenMessage = (string)ChangeType(FindField(str_Renamed, "AF", fd), "String");
            resp.PrintLine = (string)ChangeType(FindField(str_Renamed, "AG", fd), "String");

            ParseResponseItemInformationRet = true;
            return ParseResponseItemInformationRet;
        }

        public static object ChangeType(string DataStr, string TypeStr)
        {
            object ChangeTypeRet = default;
            
//#error Cannot convert OnErrorResumeNextStatementSyntax - see comment for details
            /* Cannot convert OnErrorResumeNextStatementSyntax, CONVERSION ERROR: Conversion for OnErrorResumeNextStatement not implemented, please report this issue in 'On Error Resume Next' at character 128


                    Input:
                          On Error Resume Next

                     */
            var tmpData = default(object);
            short i;
            int l;

            i = 0;
            l = 0;

            switch (TypeStr ?? "")
            {
                case "Integer":
                    {
                        tmpData = Conversions.ToShort(DataStr);
                        break;
                    }
                case "Long":
                    {
                        for (i = 0; i <= 13; i++)
                        {
                            if (Strings.Mid(DataStr, i + 1, 1) == "Y")
                            {
                                l = (int)Math.Round(l + Math.Pow(2d, i));
                            }
                        }
                        tmpData = l;
                        break;
                    }
                case "Boolean":
                    {
                        if (DataStr == "Y" | DataStr == "1")
                        {
                            tmpData = true;
                        }
                        else if (DataStr == "N" | DataStr == "0")
                        {
                            tmpData = false;
                        }

                        break;
                    }
                case "Currency":
                    {
                        tmpData = Strings.FormatCurrency(Conversions.ToInteger(DataStr), GroupDigits: TriState.UseDefault);
                        break;
                    }
                case "String":
                    {
                        tmpData = DataStr;
                        break;
                    }
                case "Date":
                    {
                        

                        if (DataStr.ToUpper().Trim().Length > 8)
                        {
                            tmpData = Conversions.ToDate(Strings.Mid(DataStr, 1, 4) + "/" + Strings.Mid(DataStr, 5, 2) + "/" + Strings.Mid(DataStr, 7, 2) + " " + Strings.Mid(DataStr, 13, 2) + ":" + Strings.Mid(DataStr, 15, 2) + ":" + Strings.Mid(DataStr, 17, 2));
                        }
                        else
                        {
                           // tmpData = "01/01/2000 12:00:00";
                            tmpData = "01/11/2000 12:00:00 am";

                        }
                        break;
                    }
                case "Nothing":
                    {
                        tmpData = DataStr;
                        break;
                    }

                default:
                    {
                        break;
                    }

            }

            ChangeTypeRet = tmpData;
            return ChangeTypeRet;

        }


        public static string FindField(string str_Renamed, string subStr, string FieldDelimiter)
        {
            string FindFieldRet = default;

            var FindTmpStr = default(string);
            short iCount;
            bool Flag;

            iCount = 1;
            FindFieldRet = "";
            while (iCount < Strings.Len(str_Renamed)) // And Mid(str, iCount, 1) <> FieldDelimiter
            {
                if (iCount == 1)
                {
                    if ((Strings.Mid(str_Renamed, iCount, 2) ?? "") == (subStr ?? ""))
                    {
                        Flag = true;
                        while ((Strings.Mid(str_Renamed, iCount, 1) ?? "") != (FieldDelimiter ?? "") & iCount < Strings.Len(str_Renamed))
                        {
                            FindTmpStr = FindTmpStr + Strings.Mid(str_Renamed, iCount, 1);
                            iCount = (short)(iCount + 1);
                        }
                        if (Strings.Len(FindTmpStr) > 0)
                        {
                            FindFieldRet = Strings.Mid(FindTmpStr, 3);
                        }
                        else
                        {
                            FindFieldRet = "";
                        }
                        return FindFieldRet;
                    }
                }
                else if (iCount > 1)
                {
                    if ((Strings.Mid(str_Renamed, iCount, 2) ?? "") == (subStr ?? "") & (Strings.Mid(str_Renamed, iCount - 1, 1) ?? "") == (FieldDelimiter ?? ""))
                    {
                        Flag = true;
                        while ((Strings.Mid(str_Renamed, iCount, 1) ?? "") != (FieldDelimiter ?? "") & iCount < Strings.Len(str_Renamed))
                        {
                            FindTmpStr = FindTmpStr + Strings.Mid(str_Renamed, iCount, 1);
                            iCount = (short)(iCount + 1);
                        }
                        if (Strings.Len(FindTmpStr) > 0)
                        {
                            FindFieldRet = Strings.Mid(FindTmpStr, 3);
                        }
                        else
                        {
                            FindFieldRet = "";
                        }
                        return FindFieldRet;
                    }
                }
                iCount = (short)(iCount + 1);
            }

            return FindFieldRet;

        }

        public static bool CheckResponseItemInformation(string msg, string fd)
        {
            bool CheckResponseItemInformationRet = default;

            string str_Renamed;
            short iCount;

            iCount = 2 + 2 + 2 + 2 + 18;
            if (Strings.Len(msg) < iCount)
            {
                CheckResponseItemInformationRet = false;
                return CheckResponseItemInformationRet;
            }

            str_Renamed = Strings.Mid(msg, iCount + 1, Strings.Len(msg) - iCount);

            CheckResponseItemInformationRet = CheckField_ACS(Strings.Mid(msg, 1, 2), "Integer", true, 2, default, 18, 18) & CheckField_ACS(Strings.Mid(msg, 3, 2), "Long", true, 2, default, 0, 99) & CheckField_ACS(Strings.Mid(msg, 5, 2), "Long", true, 2, default, 0, 99) & CheckField_ACS(Strings.Mid(msg, 7, 2), "Long", true, 2, default, 0, 99) & CheckField_ACS(Strings.Mid(msg, 9, 18), "Date", true, 18, default, 0, 0) & CheckField_ACS(FindField(str_Renamed, "CF", fd), "String", false, 0, "CF", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AH", fd), "String", false, 0, "AH", 0, 0) & CheckField_ACS(FindField(str_Renamed, "CJ", fd), "Date", false, 18, "CJ", 0, 0) & CheckField_ACS(FindField(str_Renamed, "CM", fd), "Date", false, 18, "CM", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AB", fd), "String", true, 0, "AB", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AJ", fd), "String", true, 0, "AJ", 0, 0) & CheckField_ACS(FindField(str_Renamed, "BG", fd), "String", false, 0, "BG", 0, 0) & CheckField_ACS(FindField(str_Renamed, "BH", fd), "Long", false, 3, "BH", 1, 8) & CheckField_ACS(FindField(str_Renamed, "BV", fd), "String", false, 0, "BV", 0, 0) & CheckField_ACS(FindField(str_Renamed, "CK", fd), "Long", false, 0, "CK", 0, 10) & CheckField_ACS(FindField(str_Renamed, "AQ", fd), "String", false, 0, "AQ", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AP", fd), "String", false, 0, "AP", 0, 0) & CheckField_ACS(FindField(str_Renamed, "CH", fd), "String", false, 0, "CH", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AF", fd), "String", false, 0, "AF", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AG", fd), "String", false, 0, "AG", 0, 0);
            return CheckResponseItemInformationRet;
        }


        public static bool CheckField_ACS(string DataValue, string DataType, bool Required, int Length, string subStr = "", long Min = 0L, long Max = 0L)

        {
            bool CheckField_ACSRet = default;
            try
            {

                if (Required == true & Length > 0)
                {
                    if ((DataType == "Integer" | DataType == "Long") & Max > 0L)
                    {
                        if (Conversions.ToDouble(DataValue) < Min | Conversions.ToDouble(DataValue) > Max)
                        {
                            CheckField_ACSRet = false;
                            return CheckField_ACSRet;
                        }
                    }

                    if (DataType == "Boolean")
                    {
                        if (DataValue != "Y" & DataValue != "N" & DataValue != "1" & DataValue != "0")
                        {
                            CheckField_ACSRet = false;
                            return CheckField_ACSRet;
                        }
                    }

                    if (DataType == "String")
                    {
                        // If DataValue < CStr(Min) Or DataValue > CStr(Max) Then
                        // CheckField_ACS = False
                        // Exit Function
                        // End If
                    }

                    if (DataType == "Currency")
                    {

                    }

                    if (DataType == "Date")
                    {
                        DataValue = Strings.Mid(DataValue, 1, 4) + "/" + Strings.Mid(DataValue, 5, 2) + "/" + Strings.Mid(DataValue, 7, 2) + " " + Strings.Mid(DataValue, 13, 2) + ":" + Strings.Mid(DataValue, 15, 2) + ":" + Strings.Mid(DataValue, 17, 2);
                        if (!Information.IsDate(DataValue))
                        {
                            CheckField_ACSRet = false;
                            return CheckField_ACSRet;
                        }
                    }

                }

                if (Required == true & Length == 0)
                {
                    // TO DO: Check the code
                    // If TypeName(FindField(DataValue, subStr)) = "Boolean" Then
                    // CheckField_ACS = False
                    // Exit Function
                    // End If
                }

                if (Required == false & Length > 0)
                {
                    if (Strings.Len(DataValue) != 0 & Strings.Len(DataValue) != Length)
                    {
                        CheckField_ACSRet = false;
                        return CheckField_ACSRet;
                    }
                }

                if (Required == false & Length == 0)
                {

                }

                CheckField_ACSRet = true;
                return CheckField_ACSRet;
            }
            catch
            {

                Information.Err().Clear();
                CheckField_ACSRet = false;
                return CheckField_ACSRet;
            }
        }


        public static bool ParseResponseLogin(string msg, ref SIPtype.T_ACS_Login resp, string fd)
        {
            bool ParseResponseLoginRet = default;

            if (!CheckResponseLogin(msg, fd))
            {
                ParseResponseLoginRet = false;
                return ParseResponseLoginRet;
            }


            resp.Header = (string)ChangeType(Strings.Mid(msg, 1, 2), Information.TypeName(resp.Header));

            ParseResponseLoginRet = true;
            return ParseResponseLoginRet;
        }

        public static bool CheckResponseLogin(string msg, string fd)

        {
            bool CheckResponseACSStatusRet = default;
            CheckResponseACSStatusRet = CheckField_ACS(Strings.Mid(msg, 1, 2), "Integer", true, 2, null/* Conversion error: Set to default value for this argument */, 94, 94) & CheckField_ACS(Strings.Mid(msg, 3, 1), "Boolean", true, 1, null/* Conversion error: Set to default value for this argument */, 0, 0);
            return CheckResponseACSStatusRet;


        }


        public static bool CheckResponseACSStatus(string msg, string fd)
        {
            bool CheckResponseACSStatusRet = default;

            string str_Renamed;
            short iCount;
            short i;

            iCount = 2 + 1 + 1 + 1 + 1 + 1 + 1 + 3 + 3 + 18 + 4;
            if (Strings.Len(msg) < iCount)
            {
                CheckResponseACSStatusRet = false;
                return CheckResponseACSStatusRet;
            }

            str_Renamed = Strings.Mid(msg, iCount + 1, Strings.Len(msg) - iCount);
            iCount = (short)(iCount + 1);

            CheckResponseACSStatusRet = CheckField_ACS(Strings.Mid(msg, 1, 2), "Integer", true, 2, default, 98, 98) & CheckField_ACS(Strings.Mid(msg, 3, 1), "Boolean", true, 1, default, 0, 0) & CheckField_ACS(Strings.Mid(msg, 4, 1), "Boolean", true, 1, default, 0, 0) & CheckField_ACS(Strings.Mid(msg, 5, 1), "Boolean", true, 1, default, 0, 0) & CheckField_ACS(Strings.Mid(msg, 6, 1), "Boolean", true, 1, default, 0, 0) & CheckField_ACS(Strings.Mid(msg, 7, 1), "Boolean", true, 1, default, 0, 0) & CheckField_ACS(Strings.Mid(msg, 8, 1), "Boolean", true, 1, default, 0, 0) & CheckField_ACS(Strings.Mid(msg, 9, 3), "Integer", true, 3, default, 0, 999) & CheckField_ACS(Strings.Mid(msg, 12, 3), "Integer", true, 3, default, 0, 999) & CheckField_ACS(Strings.Mid(msg, 15, 18), "Date", true, 18, default, 0, 0) & CheckVersion(Strings.Mid(msg, 33, 4)) & CheckField_ACS(FindField(str_Renamed, "AO", fd), "String", true, 0, "AO", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AM", fd), "String", false, 0, "AM", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AN", fd), "String", false, 0, "AN", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AF", fd), "String", false, 0, "AF", 0, 0) & CheckField_ACS(FindField(str_Renamed, "AG", fd), "String", false, 0, "AG", 0, 0);
            return CheckResponseACSStatusRet;
        }


        public static bool ParseResponseACSStatus(string msg, ref SIPtype.T_ACS_ACSStatus resp, string fd)
        {
            bool ParseResponseACSStatusRet = default;

            string str_Renamed;
            short iCount;
            short i;

            if (!CheckResponseACSStatus(msg, fd))
            {
                ParseResponseACSStatusRet = false;
                return ParseResponseACSStatusRet;
            }

            iCount = 2 + 1 + 1 + 1 + 1 + 1 + 1 + 3 + 3 + 18 + 4;
            str_Renamed = Strings.Mid(msg, iCount + 1, Strings.Len(msg) - iCount);

            resp.Header = (string)ChangeType(Strings.Mid(msg, 1, 2), Information.TypeName(resp.Header));

            resp.OnlineStatus = (bool)ChangeType(Strings.Mid(msg, 3, 1), Information.TypeName(resp.OnlineStatus));

            resp.CheckinOK = (bool)ChangeType(Strings.Mid(msg, 4, 1), Information.TypeName(resp.CheckinOK));

            resp.CheckoutOK = (bool)ChangeType(Strings.Mid(msg, 5, 1), Information.TypeName(resp.CheckoutOK));

            resp.ACSRenewalPolicy =(bool)ChangeType(Strings.Mid(msg, 6, 1), Information.TypeName(resp.ACSRenewalPolicy));

            resp.StatusUpdateOK = (bool)ChangeType(Strings.Mid(msg, 7, 1), Information.TypeName(resp.StatusUpdateOK));

            resp.OfflineOK = (bool)ChangeType(Strings.Mid(msg, 8, 1), Information.TypeName(resp.OfflineOK));

            resp.TimeoutPeriod = Convert.ToInt32(ChangeType(Strings.Mid(msg, 9, 3), Information.TypeName(resp.TimeoutPeriod)));

            resp.RetriesAllowed = Convert.ToInt32(ChangeType(Strings.Mid(msg, 12, 3), Information.TypeName(resp.RetriesAllowed)));

            resp.DateTimeSync = (DateTime)ChangeType(Strings.Mid(msg, 15, 18), Information.TypeName(resp.DateTimeSync));

            resp.ProtocolVersion = (string)ChangeType(Strings.Mid(msg, 33, 4), Information.TypeName(resp.ProtocolVersion));

            resp.InstitutionID = (string)ChangeType(FindField(str_Renamed, "AO", fd), Information.TypeName(resp.InstitutionID));

            resp.LibraryName = (string)ChangeType(FindField(str_Renamed, "AM", fd), Information.TypeName(resp.LibraryName));

            if ((FindField(str_Renamed, "BX", fd)).Trim().Length > 0)
            {
                var loopTo = (short)(FindField(str_Renamed, "BX", fd).Trim().Length);
                for (i = 0; i <= loopTo; i++)
                {
                    if (Strings.Mid(FindField(str_Renamed, "BX", fd), i + 1, 1) == "Y")
                    {
                       // resp.SupportedMessage = (((resp.SupportedMessage) || ((Math.Pow(2d, i))));
                    }
                }
            }

            resp.TerminalLocation =(string) ChangeType(FindField(str_Renamed, "AN", fd), Information.TypeName(resp.TerminalLocation));

            resp.ScreenMessage = (string)ChangeType(FindField(str_Renamed, "AF", fd), "String");
            resp.PrintLine = (string)ChangeType(FindField(str_Renamed, "AG", fd), "String");

            ParseResponseACSStatusRet = true;
            return ParseResponseACSStatusRet;
        }

        public static short ExtractSequenceNumber(ref string str_Renamed, ref bool fChecksum)
        {
            string strSeq;

            if (fChecksum)
            {
                if (Strings.Len(str_Renamed) < 10)
                {
                   // ExtractSequenceNumber = -1;
                    return -1;
                }
            }
            else if (Strings.Len(str_Renamed) < 4)
            {
               // ExtractSequenceNumber = -1;
                return -1;
            }

            // Extract the sequence number
            if (fChecksum)
                strSeq = Strings.Mid(str_Renamed, Strings.Len(str_Renamed) - 6 - 1, 1);
            else
                strSeq = Strings.Mid(str_Renamed, Strings.Len(str_Renamed) - 1, 1);

            if (Information.IsNumeric(strSeq))
                
               // ExtractSequenceNumber1 = System.Convert.ToInt16(strSeq);
                return System.Convert.ToInt16(strSeq);
            else
               // ExtractSequenceNumber = -1;
            return -1;
        }

        public static string ExtractBareMessage(string strRawMessage, bool fWithSequenceNumber, bool fWithChecksum)
        {
            short n = 1;  // For CR

            if (fWithSequenceNumber)
                n = (short) (n + 3);

            if (fWithChecksum)
                n = (short) (n + 6);

            if (Strings.Len(strRawMessage) > n)
               // ExtractBareMessage = Strings.Mid(strRawMessage, 1, Strings.Len(strRawMessage) - n);
               return Strings.Mid(strRawMessage, 1, Strings.Len(strRawMessage) - n);
            else
                // ExtractBareMessage = Constants.vbNullString;
                return Constants.vbNullString;
        }




    }
}
