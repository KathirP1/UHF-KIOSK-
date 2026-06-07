

using NLog;
using System;
using System.Configuration;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace UHF_RRU18_Tagging
{
    public class SIP_Socket
    {
        private static readonly Logger sipLogger = LogManager.GetLogger("checkinLogger"); // Groups network logs with transaction logs
        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");

        // Read the config value once when the class is initialized
        private static readonly bool PrintSipConsole = (ConfigurationManager.AppSettings["Print_SIP_Console"] ?? "false").ToLower() == "true";


        private TcpClient client;
        private CancellationTokenSource token = new CancellationTokenSource();
        private string mvarstrLastCommand;
        private string mvarstrLastResponse;
        private byte[] bytesReceived = new byte[1024 * 1024];
        public Boolean sip_connect(string vip, string vport, string vlogin, string vloginpas)
        {
            try
            {
                if (client != null && client.Connected) return true;
                sipLogger.Info($"Connecting to SIP Server: {vip}:{vport}");
                client = new TcpClient();
                client.Connect(vip.Trim(), Convert.ToInt32(vport));
                sipLogger.Info("Connected to SIP Server successfully.");
                return true;
            }
            catch (Exception ex)
            {
                errorLogger.Error(ex, $"SIP Connection failed to {vip}:{vport}");
                return false;
            }
        }

        private bool SendCommandMessage(string cmd)
        {
            try
            {
                cmd = cmd.Replace("AY1AZ", "");
                mvarstrLastCommand = cmd;
                if (!client.Connected) return false;

                if (!cmd.EndsWith("\r")) cmd += "\r";

                // Log to file
                string safeCmd = cmd.Replace("\r", "<CR>");
                sipLogger.Info($"[SIP SEND] {safeCmd}");

                // Log to Kiosk Console if enabled in App.config
                if (PrintSipConsole)
                {
                    Log.Dim($"  [SIP SEND] {safeCmd}");
                }

                byte[] bytesToSend = Encoding.UTF8.GetBytes(cmd);
                client.Client.Send(bytesToSend);

                token = new CancellationTokenSource();
                mvarstrLastResponse = string.Empty;
                Thread.Sleep(50);
                Task.Run(() => ListenForData());
                return true;
            }
            catch (Exception ex)
            {
                errorLogger.Error(ex, "Failed to send SIP command.");
                return false;
            }
        }

        public void ListenForData()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                while (client.Connected && !token.IsCancellationRequested)
                {
                    if (client.Client.Available == 0) { Thread.Sleep(10); continue; }
                    int length = client.Client.Receive(bytesReceived);
                    if (length <= 0) continue;

                    string chunk = Encoding.UTF8.GetString(bytesReceived, 0, length);
                    sb.Append(chunk);

                    if (chunk.Contains("\r") || chunk.Contains("\n"))
                    {
                        mvarstrLastResponse = sb.ToString().Replace("\n", "").Trim();

                        string safeResp = mvarstrLastResponse.Replace("\r", "<CR>");

                        // Log to file
                        sipLogger.Info($"[SIP RECV] {safeResp}");

                        // Log to Kiosk Console if enabled in App.config
                        if (PrintSipConsole)
                        {
                            Log.Dim($"  [SIP RECV] {safeResp}");
                        }
                        break;
                    }
                }
            }
            catch (Exception ex) { errorLogger.Error(ex, "Error listening for SIP data."); }
        }

        private long WaitIncomingMessage()
        {
            int elapsed = 0;
            while (elapsed < 10000)
            {
                if (!string.IsNullOrEmpty(mvarstrLastResponse) && mvarstrLastResponse.Trim().Length >= 2) return 1;
                Thread.Sleep(100);
                elapsed += 100;
            }
            sipLogger.Warn("SIP Response Timeout.");
            return 258; // Timeout
        }

        public bool Login(SIPtype.T_SC_Login cmd, ref SIPtype.T_ACS_Login rsp)
        {
            string fd = "|";
            string strCmd = SipParser.FormatSCLogin(ref cmd, ref fd);
            if (!SendCommandMessage(strCmd)) return false;

            if (WaitIncomingMessage() == 258) return false;
            return SipParser.ParseResponseLogin(mvarstrLastResponse, ref rsp, fd);
        }

        public bool SC_Checkin(SIPtype.T_SC_Checkin cmd, ref SIPtype.T_ACS_Checkin rsp)
        {
            string fd = "|";
            string strCmd = SipParser.FormatSCCheckin(ref cmd, ref fd);
            if (!SendCommandMessage(strCmd)) return false;

            if (WaitIncomingMessage() == 258) return false;
            return SipParser.ParseResponseCheckin(mvarstrLastResponse, out rsp, fd);
        }

        public bool SC_Checkout(SIPtype.T_SC_Checkout req, ref SIPtype.T_ACS_Checkout rsp)
        {
            string fd = "|";
            string strCmd = SipParser.FormatSCCheckout(ref req, ref fd);
            if (!SendCommandMessage(strCmd)) return false;

            if (WaitIncomingMessage() == 258) return false;
            return SipParser.ParseResponseCheckout(mvarstrLastResponse, out rsp, fd);
        }

        public bool SC_Renew(SIPtype.T_SC_Renew cmd, ref SIPtype.T_ACS_Renew rsp)
        {
            string fd = "|";
            string strCmd = SipParser.FormatSCRenew(ref cmd, ref fd);
            if (!SendCommandMessage(strCmd)) return false;

            if (WaitIncomingMessage() == 258) return false;
            return SipParser.ParseResponseRenew(mvarstrLastResponse, out rsp, fd);
        }

        public bool SC_PatronInformation(SIPtype.T_SC_PatronInformation req, ref SIPtype.T_ACS_PatronInformation rsp)
        {
            string fd = "|";
            string strCmd = SipParser.FormatSCPatronInformation(ref req, ref fd);
            if (!SendCommandMessage(strCmd)) return false;

            if (WaitIncomingMessage() == 258) return false;
            return SipParser.ParseResponsePatronInformation(mvarstrLastResponse, out rsp, fd);
        }

        public bool SC_ItemInformation(SIPtype.T_SC_ItemInformation req, ref SIPtype.T_ACS_ItemInformation resp)
        {
            try
            {
                // 1. Build the raw SIP2 Request string (Message 17)[cite: 3]
                // Format: 17<transaction date><institution id><item identifier><terminal password>
                string reqStr = "17" +
                                FormatDateTime(req.TransactionDate) +
                                "AO" + req.InstitutionID + "|" +
                                "AB" + req.ItemIdentifier + "|";

                if (!string.IsNullOrEmpty(req.TerminalPassword))
                {
                    reqStr += "AC" + req.TerminalPassword + "|";
                }

                reqStr += "\r"; // Terminator

                // 2. Send request to the ACS and wait for the response using existing class methods
                if (!SendCommandMessage(reqStr)) return false;

                // Wait for response (returns 258 on timeout)
                if (WaitIncomingMessage() == 258) return false;

                // The response is now populated in mvarstrLastResponse
                string respStr = mvarstrLastResponse;

                // 3. Check if response is valid and is Message 18[cite: 3]
                if (string.IsNullOrEmpty(respStr) || !respStr.StartsWith("18"))
                {
                    return false;
                }

                // 4. Parse fixed-length fields[cite: 3]
                // Format: 18<circulation status(2)><security marker(2)><fee type(2)><transaction date(18)>...
                if (respStr.Length >= 8)
                {
                    resp.Header = respStr.Substring(0, 2);
                    resp.CirculationStatus = respStr.Substring(2, 2);
                    resp.SecurityMarker = respStr.Substring(4, 2);
                    resp.FeeType = respStr.Substring(6, 2);
                }

                // 5. Parse variable-length fields using the helper method[cite: 3]
                resp.HoldQueueLength = ExtractVariableField(respStr, "CF");
                resp.ItemIdentifier = ExtractVariableField(respStr, "AB");
                resp.TitleIdentifier = ExtractVariableField(respStr, "AJ");
                resp.Owner = ExtractVariableField(respStr, "BG");
                resp.CurrencyType = ExtractVariableField(respStr, "BH");
                resp.FeeAmount = ExtractVariableField(respStr, "BV");
                resp.MediaType = ExtractVariableField(respStr, "CK");
                resp.PermanentLocation = ExtractVariableField(respStr, "AQ");
                resp.CurrentLocation = ExtractVariableField(respStr, "AP");
                resp.ItemProperties = ExtractVariableField(respStr, "CH");
                resp.ScreenMessage = ExtractVariableField(respStr, "AF");
                resp.PrintLine = ExtractVariableField(respStr, "AG");

                // Safely handle dates if present
                string dueDateStr = ExtractVariableField(respStr, "AH");
                if (!string.IsNullOrEmpty(dueDateStr) && dueDateStr.Length >= 18)
                {
                    // Basic fallback to prevent crash, you might need a proper ParseSIPDate method
                    try { resp.DueDate = DateTime.ParseExact(dueDateStr.Substring(0, 8), "yyyyMMdd", null); } catch { }
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Item Info Error: {ex.Message}");
                Console.ResetColor();
                return false;
            }
        }
        // ── SIP2 Helper Methods ───────────────────────────────────────────────────

        private string FormatDateTime(DateTime dt)
        {
            // SIP2 Date Format: YYYYMMDDZZZZHHMMSS 
            // ZZZZ is typically 4 spaces for local time.
            return dt.ToString("yyyyMMdd    HHmmss");
        }

        private string ExtractVariableField(string message, string fieldIdentifier)
        {
            if (string.IsNullOrEmpty(message)) return null;

            // Find the field identifier (e.g., "AB" or "AJ")
            int startIndex = message.IndexOf(fieldIdentifier);
            if (startIndex == -1) return null; // Field not found

            startIndex += 2; // Skip past the 2-character identifier itself

            // SIP2 variable fields end with a pipe "|" or a carriage return "\r"
            int endIndex = message.IndexOf("|", startIndex);
            if (endIndex == -1)
            {
                endIndex = message.IndexOf("\r", startIndex);
                if (endIndex == -1) endIndex = message.Length;
            }

            return message.Substring(startIndex, endIndex - startIndex);
        }
    }
}