

//using Newtonsoft.Json;
//using Newtonsoft.Json.Converters;
//using NLog;
//using System;
//using System.Collections.Generic;
//using System.Configuration;
//using System.Net;
//using System.Net.Mail;

//namespace UHF_RRU18_Tagging
//{
//    // ── Invoice item model ────────────────────────────────────────────────────
//    public class InvoiceItem
//    {
//        public string Epc { get; set; }
//        public string Title { get; set; }
//        public string Author { get; set; }
//        public decimal Rate { get; set; }
//        public int Qty { get; set; }
//        public string Status { get; set; }

//        public string IssueDate { get; set; }
//        public string DueDate { get; set; }
//    }

//    // ── Invoice request model ─────────────────────────────────────────────────
//    public class InvoiceEmailRequest
//    {
//        public string Action { get; set; }
//        public string TransactionId { get; set; }
//        public string PatronName { get; set; }
//        public string PatronId { get; set; }
//        public string PatronEmail { get; set; }
//        public int TotalItems { get; set; }
//        public decimal TotalValue { get; set; }

//        [JsonConverter(typeof(IsoDateTimeConverter))]
//        public DateTime DueDate { get; set; }

//        public List<InvoiceItem> Items { get; set; }
//    }

//    // ── EmailService ──────────────────────────────────────────────────────────
//    // ── EmailService ──────────────────────────────────────────────────────────
//    public static class EmailService
//    {
//        private static readonly Logger _log = LogManager.GetLogger("emailLogger");

//        private static SmtpClient BuildSmtpClient()
//        {
//            string host = ConfigurationManager.AppSettings["SMTP_Host"] ?? "smtp.gmail.com";
//            int port = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"] ?? "587");
//            string user = ConfigurationManager.AppSettings["SMTP_User"] ?? "";
//            string pass = ConfigurationManager.AppSettings["SMTP_Pass"] ?? "";
//            bool useSSL = bool.Parse(ConfigurationManager.AppSettings["SMTP_SSL"] ?? "true");

//            return new SmtpClient(host, port)
//            {
//                Credentials = new NetworkCredential(user, pass),
//                EnableSsl = useSSL,
//                DeliveryMethod = SmtpDeliveryMethod.Network
//            };
//        }

//        private static MailAddress FromAddress =>
//            new MailAddress(
//                ConfigurationManager.AppSettings["SMTP_From"] ?? "library@example.com",
//                ConfigurationManager.AppSettings["SMTP_FromName"] ?? "University Library"
//            );

//        // ── 1. Plain-text receipt ─────────────────────────────────────────────
//        public static void SendReceiptEmail(string toEmail, string subject, string bodyText)
//        {
//            try
//            {
//                using (var client = BuildSmtpClient())
//                using (var msg = new MailMessage())
//                {
//                    msg.From = FromAddress;
//                    msg.Subject = subject;
//                    msg.Body = bodyText;
//                    msg.IsBodyHtml = false;
//                    msg.To.Add(toEmail);
//                    client.Send(msg);
//                }
//                _log.Info($"SendReceiptEmail: Sent to {toEmail} | Subject: {subject}");
//            }
//            catch (Exception ex)
//            {
//                _log.Error(ex, $"SendReceiptEmail failed for {toEmail}");
//                throw;
//            }
//        }

//        // ── 2. HTML Invoice Email ─────────────────────────────────────────────
//        public static void SendInvoiceEmail(InvoiceEmailRequest req)
//        {
//            if (req == null) throw new ArgumentNullException(nameof(req));
//            ValidateEmail(req.PatronEmail);

//            // 🚨 FIX: Determine the Title based on the Action string passed from the Services
//            string invoiceTitle = "Checkout Invoice";
//            if (req.Action == "RENEWAL_RECEIPT") invoiceTitle = "Renewal Invoice";
//            else if (req.Action == "CHECKIN_RECEIPT") invoiceTitle = "Check-In Receipt";

//            // Apply dynamic title to Subject
//            string subject = $"Library {invoiceTitle} — {req.TransactionId}";

//            // Apply dynamic title to HTML body
//            string htmlBody = BuildInvoiceHtml(req, invoiceTitle);

//            try
//            {
//                using (var client = BuildSmtpClient())
//                using (var msg = new MailMessage())
//                {
//                    msg.From = FromAddress;
//                    msg.Subject = subject;
//                    msg.Body = htmlBody;
//                    msg.IsBodyHtml = true;
//                    msg.To.Add(req.PatronEmail);
//                    client.Send(msg);
//                }
//                _log.Info($"SendInvoiceEmail: Invoice {req.TransactionId} sent to {req.PatronEmail}. " +
//                          $"Items: {req.TotalItems}, Total Fines: ₹{req.TotalValue}");
//            }
//            catch (Exception ex)
//            {
//                _log.Error(ex, $"SendInvoiceEmail failed for {req.PatronEmail} | Txn: {req.TransactionId}");
//                throw;
//            }
//        }

//        // ── Email validator ───────────────────────────────────────────────────
//        public static void ValidateEmail(string email)
//        {
//            if (string.IsNullOrWhiteSpace(email))
//                throw new ArgumentException("Email address is empty.");

//            try
//            {
//                var addr = new MailAddress(email);
//                if (addr.Address != email)
//                    throw new FormatException("Email address mismatch after parsing.");
//            }
//            catch (FormatException)
//            {
//                throw new FormatException($"Invalid email address: {email}");
//            }
//        }

//        // ── HTML invoice builder ──────────────────────────────────────────────
//        private static string BuildInvoiceHtml(InvoiceEmailRequest req, string invoiceTitle)
//        {
//            var rows = new System.Text.StringBuilder();
//            int serial = 1;

//            string patronName = !string.IsNullOrWhiteSpace(req.PatronName)
//                ? req.PatronName
//                : req.PatronId;

//            foreach (var item in req.Items ?? new List<InvoiceItem>())
//            {
//                rows.Append($@"
//<tr style='border-bottom:1px solid #e5e7eb;'>
//    <td style='padding:12px 10px;text-align:center;'>{serial++}</td>
//    <td style='padding:12px 10px;'>
//        <div style='font-weight:600;'>{WebUtility.HtmlEncode(item.Title)}</div>
//    </td>
//    <td style='padding:12px 10px;text-align:center;font-size:12px;'>{item.IssueDate}</td>
//    <td style='padding:12px 10px;text-align:center;font-size:12px;'>{item.DueDate}</td>
//</tr>");
//            }

//            return $@"<!DOCTYPE html>
//<html>
//<body style='font-family:sans-serif;'>
//    <table width='600' align='center' style='border:1px solid #ccc;'>
//        <tr><td align='center' style='padding:20px;'>
//            <h1>City Library</h1>
//            <h2>{invoiceTitle}</h2> </td></tr>
//        <tr><td style='padding:10px;'>
//            <p><strong>Patron:</strong> {patronName}</p>
//            <p><strong>Issued On:</strong> {DateTime.Now:dd MMM yyyy}</p>
//        </td></tr>
//        <tr><td style='padding:10px;'>
//            <table width='100%' style='border-collapse:collapse;'>
//                <tr style='background:#f4f4f4;'>
//                    <th style='padding:10px;'>#</th>
//                    <th style='padding:10px;'>Book</th>
//                    <th style='padding:10px;'>Issued</th>
//                    <th style='padding:10px;'>Due</th>
//                </tr>
//                {rows}
//            </table>
//        </td></tr>
//        <tr><td style='padding:20px;text-align:right;'>
//            <p><strong>Total Items:</strong> {req.TotalItems}</p>
//            <p><strong>Outstanding Fines:</strong> &#8377;{req.TotalValue:N2}</p>
//        </td></tr>
//    </table>
//</body>
//</html>";
//        }
//    }

//}

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using NLog;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Mail;

namespace UHF_RRU18_Tagging
{
    public class InvoiceItem
    {
        public string Epc { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public decimal Rate { get; set; }
        public int Qty { get; set; }
        public string Status { get; set; }
        public string IssueDate { get; set; }
        public string DueDate { get; set; }
    }

    public class InvoiceEmailRequest
    {
        public string Action { get; set; }
        public string TransactionId { get; set; }
        public string PatronName { get; set; }
        public string PatronId { get; set; }
        public string PatronEmail { get; set; }
        public int TotalItems { get; set; }
        public decimal TotalValue { get; set; }

        [JsonConverter(typeof(IsoDateTimeConverter))]
        public DateTime DueDate { get; set; }

        public List<InvoiceItem> Items { get; set; }
    }

    public static class EmailService
    {
        private static readonly Logger _log = LogManager.GetLogger("emailLogger");

        private static SmtpClient BuildSmtpClient()
        {
            string host = ConfigurationManager.AppSettings["SMTP_Host"] ?? "smtp.gmail.com";
            int port = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"] ?? "587");
            string user = ConfigurationManager.AppSettings["SMTP_User"] ?? "";
            string pass = ConfigurationManager.AppSettings["SMTP_Pass"] ?? "";
            bool useSSL = bool.Parse(ConfigurationManager.AppSettings["SMTP_SSL"] ?? "true");

            return new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(user, pass),
                EnableSsl = useSSL,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };
        }

        private static MailAddress FromAddress =>
            new MailAddress(
                ConfigurationManager.AppSettings["SMTP_From"] ?? "library@example.com",
                ConfigurationManager.AppSettings["SMTP_FromName"] ?? "University Library"
            );

        public static void SendReceiptEmail(string toEmail, string subject, string bodyText)
        {
            try
            {
                using (var client = BuildSmtpClient())
                using (var msg = new MailMessage())
                {
                    msg.From = FromAddress;
                    msg.Subject = subject;
                    msg.Body = bodyText;
                    msg.IsBodyHtml = false;
                    msg.To.Add(toEmail);
                    client.Send(msg);
                }
                _log.Info($"SendReceiptEmail: Sent to {toEmail} | Subject: {subject}");
            }
            catch (Exception ex)
            {
                _log.Error(ex, $"SendReceiptEmail failed for {toEmail}");
                throw;
            }
        }

        public static void SendInvoiceEmail(InvoiceEmailRequest req)
        {
            if (req == null) throw new ArgumentNullException(nameof(req));
            ValidateEmail(req.PatronEmail);

            string subject = "";
            string htmlBody = "";

            // Route to correct template based on Status
            bool isRenew = req.Action == "RENEWAL_RECEIPT" || req.Items.Any(i => i.Status?.ToUpper() == "RENEWED");
            bool isCheckin = req.Action == "CHECKIN_RECEIPT" || req.Items.Any(i => i.Status?.ToUpper() == "RETURNED");

            if (isRenew)
            {
                subject = $"Library Renewal Receipt — {req.TransactionId}";
                htmlBody = BuildRenewHtml(req);
            }
            else if (isCheckin)
            {
                subject = $"Library Check-In Receipt — {req.TransactionId}";
                htmlBody = BuildCheckinHtml(req);
            }
            else
            {
                subject = $"Library Checkout Receipt — {req.TransactionId}";
                htmlBody = BuildCheckoutHtml(req);
            }

            try
            {
                using (var client = BuildSmtpClient())
                using (var msg = new MailMessage())
                {
                    msg.From = FromAddress;
                    msg.Subject = subject;
                    msg.Body = htmlBody;
                    msg.IsBodyHtml = true;
                    msg.To.Add(req.PatronEmail);
                    client.Send(msg);
                }
                _log.Info($"SendInvoiceEmail: {subject} sent to {req.PatronEmail}");
            }
            catch (Exception ex)
            {
                _log.Error(ex, $"SendInvoiceEmail failed for {req.PatronEmail}");
                throw;
            }
        }

        public static void ValidateEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email address is empty.");
            try
            {
                var addr = new MailAddress(email);
                if (addr.Address != email) throw new FormatException("Email address mismatch.");
            }
            catch (FormatException) { throw new FormatException($"Invalid email: {email}"); }
        }

        // ── 1. CHECKOUT TEMPLATE (Red Due Date) ──
        private static string BuildCheckoutHtml(InvoiceEmailRequest req)
        {
            var rows = new System.Text.StringBuilder();
            int serial = 1;
            foreach (var item in req.Items ?? new List<InvoiceItem>())
            {
                rows.Append($@"
                <tr style='border-bottom:1px solid #e5e7eb;'>
                    <td style='padding:12px 10px;text-align:center;'>{serial++}</td>
                    <td style='padding:12px 10px; font-weight:600;'>{WebUtility.HtmlEncode(item.Title)}</td>
                    <td style='padding:12px 10px;text-align:center;font-size:12px;'>{item.IssueDate}</td>
                    <td style='padding:12px 10px;text-align:center;font-size:12px;color:#b91c1c;font-weight:bold;'>{item.DueDate}</td>
                </tr>");
            }
            return BaseHtmlTemplate("Check-Out Receipt", req, rows.ToString(), "Issued On", "Due Date");
        }

        // ── 2. RENEWAL TEMPLATE (Blue text, Green Due Date) ──
        private static string BuildRenewHtml(InvoiceEmailRequest req)
        {
            var rows = new System.Text.StringBuilder();
            int serial = 1;
            foreach (var item in req.Items ?? new List<InvoiceItem>())
            {
                rows.Append($@"
                <tr style='border-bottom:1px solid #e5e7eb;'>
                    <td style='padding:12px 10px;text-align:center;'>{serial++}</td>
                    <td style='padding:12px 10px; font-weight:600; color:#1d4ed8;'>{WebUtility.HtmlEncode(item.Title)}</td>
                    <td style='padding:12px 10px;text-align:center;font-size:12px;'>{item.IssueDate}</td>
                    <td style='padding:12px 10px;text-align:center;font-size:12px;color:#047857;font-weight:bold;'>{item.DueDate}</td>
                </tr>");
            }
            return BaseHtmlTemplate("Renewal Receipt", req, rows.ToString(), "Renewed On", "New Due Date");
        }

        // ── 3. CHECK-IN TEMPLATE (Strikethrough title) ──
        private static string BuildCheckinHtml(InvoiceEmailRequest req)
        {
            var rows = new System.Text.StringBuilder();
            int serial = 1;
            foreach (var item in req.Items ?? new List<InvoiceItem>())
            {
                rows.Append($@"
                <tr style='border-bottom:1px solid #e5e7eb; background:#f0fdf4;'>
                    <td style='padding:12px 10px;text-align:center;'>{serial++}</td>
                    <td style='padding:12px 10px; font-weight:600; text-decoration:line-through;'>{WebUtility.HtmlEncode(item.Title)}</td>
                    <td style='padding:12px 10px;text-align:center;font-size:12px;' colspan='2'>Returned successfully on {item.DueDate}</td>
                </tr>");
            }
            return BaseHtmlTemplate("Check-In Receipt", req, rows.ToString(), "Returned On", "");
        }

        private static string BaseHtmlTemplate(string title, InvoiceEmailRequest req, string tableRows, string col3Header, string col4Header)
        {
            string patronName = !string.IsNullOrWhiteSpace(req.PatronName) ? req.PatronName : req.PatronId;
            string th4 = !string.IsNullOrWhiteSpace(col4Header) ? $"<th style='padding:10px;'>{col4Header}</th>" : "";

            return $@"<!DOCTYPE html>
            <html>
            <body style='font-family:sans-serif; color:#1f2937;'>
                <table width='600' align='center' style='border:1px solid #d1d5db; border-radius:8px; overflow:hidden;'>
                    <tr><td align='center' style='padding:20px; background:#f3f4f6; border-bottom:3px solid #3b82f6;'>
                        <h1 style='margin:0; font-size:24px; color:#111827;'>City Library</h1>
                        <h2 style='margin:5px 0 0 0; font-size:18px; color:#4b5563;'>{title}</h2> 
                    </td></tr>
                    <tr><td style='padding:15px 20px;'>
                        <p style='margin:5px 0;'><strong>Patron:</strong> {patronName}</p>
                        <p style='margin:5px 0;'><strong>Date:</strong> {DateTime.Now:dd MMM yyyy, hh:mm tt}</p>
                        <p style='margin:5px 0;'><strong>Transaction ID:</strong> {req.TransactionId}</p>
                    </td></tr>
                    <tr><td style='padding:10px 20px;'>
                        <table width='100%' style='border-collapse:collapse; border:1px solid #e5e7eb;'>
                            <tr style='background:#e5e7eb; color:#374151; text-align:left;'>
                                <th style='padding:10px; text-align:center;'>#</th>
                                <th style='padding:10px;'>Book</th>
                                <th style='padding:10px; text-align:center;'>{col3Header}</th>
                                {th4}
                            </tr>
                            {tableRows}
                        </table>
                    </td></tr>
                    <tr><td style='padding:20px; background:#f9fafb; text-align:right; border-top:1px solid #e5e7eb;'>
                        <p style='margin:5px 0;'><strong>Total Items Processed:</strong> {req.TotalItems}</p>
                        <p style='margin:5px 0; color:#991b1b;'><strong>Outstanding Fines:</strong> &#8377;{req.TotalValue:N2}</p>
                    </td></tr>
                </table>
            </body>
            </html>";
        }
    }
}