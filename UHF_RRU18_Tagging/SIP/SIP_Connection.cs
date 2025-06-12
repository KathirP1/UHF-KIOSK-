
using EKCMS.Server.Helpers;
using Microsoft.VisualBasic;
using SIP2Message;
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Helpers;
using static UHF_RRU18_Tagging.Globals;
using System.Windows.Forms;
using static SIP2Message.SIPtype;


namespace SIP2Message
{

    public class SIP_Socket
    {
        private bool mvarOnLine;
        private int mvarNetworkProtocol;   // =sckTCPProtocol
        private string mvarNetworkAddress;     // =127.0.0.1
        private int mvarNetworkPort;       // = 23
        private string mvarProtocolVersion = "2.00";    // = 2.00
        private string mvarLoginUserID;        // =
        private string mvarLoginPassword;      // =
        private string mvarTerminalPassword;   // =
        private int mvarLogMode;           // =vbLogToFile OR vbLogOverwrite
        private string mvarLogFile;            // =
        private int mvarSTTimeOut;         // = 10
        private int mvarRetries;           // = 3
        private string mvarFieldDelimiter = "|";     // = FieldDelimiter
        private bool mvarfRecvSequenceNumber;
        private bool mvarfRecvChecksum;
        private bool mvarfSendSequenceNumber;
        private bool mvarfSendChecksum;
        private bool Operating;
        private bool bConnected;

        private const int ERRORHostNotFound = 9014;
        private const int ERRORConnectionRefused = 9015;
        private const int ERRORConnectionShutdown = 9016;
        private const int ERRORNetworkUnreachable = 9017;
        private const int ERRORConnectionNotReady = 9018;
        private const int ERRORInvalidArgument = 9019;  // wrong input argument
        private const int ERRORResponseTimeout = 9020;
        private const int ERRORRetryFailed = 9021;
        private const int ERRORInvalidSIPMessage = 9022;    // wrong incoming message
        private const int ERRORBadState = 9023;

        private Collection mvarErrorStrings;
        private int mvarnErrorCode;

        public event EventHandler<string> DataReceived;
        private TcpClient client;
          
        private NetworkStream stream;

        //public event ConnectedHandler Connected;
        //public event DisconnectedHandler Disconnected;
        //public event MessageReceivedHandler MessageReceived;

        private string mvarstrLastCommand;   // Last Command Message
        private string mvarstrLastResponse;
        private int mvarnSequenceNumber;
        private int mvarnOldSequenceNumber;
       private byte[] bytesReceived = new byte[1024 * 1024];
        CancellationTokenSource token = new CancellationTokenSource();

        //using var client = new TcpClient(AddressFamily.InterNetwork);
      



        // public delegate void MessageReceivedHandler(string message);


        public string ProtocolVersion
        {
            get
            {
                string ProtocolVersionRet = default;
                ProtocolVersionRet = mvarProtocolVersion;
                return ProtocolVersionRet;
            }
            set
            {
                mvarProtocolVersion = value;
            }
        }


        public Boolean sip_connect(string vip,string vport,string vlogin,string vloginpas)
        {

            string server = vip.Trim(); //"127.0.0.1"; // Server IP or hostname
            Int32 port = Convert.ToInt32(vport);            // Port number to connect to
            

            try
            {
                //TcpClient client = new TcpClient(server, port);
                //var client = new TcpClient(AddressFamily.InterNetwork);
                LogHelper.Info($"IP: {vip},{vport},  CON_RQ: {"SIP2 Connection Request"}");

                client = new TcpClient(server, port);
                // client.Close();
                // client.Connect(server, port);
                // Console.WriteLine("Connected to server.");

                // Start listening for incoming data
                ////Task.Run(() => ListenForData());
                 LogHelper.Info($"IP: {vip},{vport}, CON_RQ: {"SIP2 Connection Established"}");
                return true;
            }
            catch (Exception ex)
            {
                LogHelper.Info($"IP: {vip},{vport},  CON_RQ: {ex.Message}");
                Console.WriteLine($"Connection error: {ex.Message}");
                return false;
            }


        }

        public Boolean sip_disconnect()
        {

            // Trigger Disconnected event

            try
            {
               // cts?.Cancel();
                stream?.Close();
                stream?.Dispose();
                client?.Close();               
                client.Dispose();
                LogHelper.Info($"IP: {"vip"},{"vport"}, CON_RQ: {"Disconnected from server."}");
                Console.WriteLine("Disconnected from server.");
                return true;

                // Trigger Disconnected event
                //Disconnected?.Invoke();
            }
            catch (Exception ex)
            {
                return false;
                Console.WriteLine($"Error during disconnection: {ex.Message}");
            }

           // Disconnected?.Invoke();


        }

        private  bool SendCommandMessage(string cmd, bool fSave)
        {
            
            if (fSave)
                mvarstrLastCommand = cmd;
            if (client.Connected == true)
            //if (client.CtlState == client.StateConstants.sckConnected)
            {

                client.SendBufferSize = 1024;
                client.SendTimeout = 1000;
               // client.MessageReceived += OnMessageReceived;
                
                // String str = "Hello world";

                //Get the network stream
               // NetworkStream stream = client.GetStream();
                //Converting string to byte array
                byte[] bytesToSend = System.Text.Encoding.UTF8.GetBytes(cmd);

                LogHelper.Info($" Send: {cmd}");

                client.Client.Send(bytesToSend);
                // client.SendData(cmd);
                // LogMessage(cmd, "SEND");
                // SendCommandMessage = true;
                // Task.Run(() => ListenForData());

                token = new CancellationTokenSource();
                mvarstrLastResponse = string.Empty;
                Array.Clear(bytesToSend, 0, bytesToSend.Length);
                Thread.Sleep(2);
                Task task = Task.Run(() => ListenForData());

                return true;
            }
            else
            {
                mvarnErrorCode = ERRORBadState;
                //SendCommandMessage = false;
                return false;
            }

          //  return;
        ErrHandler:
            ;
           // SendCommandMessage = false;
            return false;
        }


        public  void  ListenForData()
        {
            try
            {
                Socket socket = client.Client;
                //byte[] bytesReceived = new byte[1024 * 1024];
                string response = string.Empty;

                //while (client.Connected)
                if (client.Connected == true) 
                {

                    string line;
                    //using (StreamReader sr = new StreamReader(client.GetStream()))

                    //    while ((line = sr.ReadLine()) != null)
                    //{


                    while (!token.IsCancellationRequested)

                    {


                        int lengthrd = socket.Receive(bytesReceived);
                        string receivedMsg = Encoding.UTF8.GetString(bytesReceived, 0, lengthrd);
                        // string receivedMessage = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        LogHelper.Info($" Received: {receivedMsg}");
                        if (string.IsNullOrEmpty(receivedMsg) || receivedMsg.Length <= 1)
                        { }
                        else
                            mvarstrLastResponse = receivedMsg.Trim();
                        // DataReceived?.Invoke(this, receivedMsg);
                        // Console.WriteLine(line);
                         token.Cancel();
                        token.Dispose();
                        // Debug.Log("line");
                        //}


                    }


                    //int bytesRead = stream.Read(buffer, 0, buffer.Length);
                    //if (bytesRead == 0)
                    //{
                    //    Console.WriteLine("Server disconnected.");
                    //    break;
                    //}

                    //string receivedMessage = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                    //// Trigger the DataReceived event
                    //mvarstrLastResponse= receivedMessage.Trim();                   
                    //DataReceived?.Invoke(this, receivedMessage);
                   
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error receiving data: {ex.Message}");
              
            }
            finally
            {
                // Disconnect();
                
            }
        }

      

        public bool SC_Status(SIPtype.T_SC_SCStatus cmd, ref SIPtype.T_ACS_ACSStatus rsp, bool Async = false)

        {
            bool SC_StatusRet = default;

            SIPtype.T_SC_SCStatus cmdVar;
            var rspVar = default(SIPtype.T_ACS_ACSStatus);

            cmdVar = cmd;
            
            SC_StatusRet = (bool)RequestServiceACSSTATUS(SIPtype.EnumMessageID.miSCStatus, cmdVar,ref rspVar, Async);

            if (SC_StatusRet)
                rsp = rspVar;
            return SC_StatusRet;
        }





        public bool SC_ItemInformation(SIPtype.T_SC_ItemInformation cmd, ref SIPtype.T_ACS_ItemInformation rsp, bool Async = false)



        {
            bool ItemInformationRet = default;

            SIPtype.T_SC_ItemInformation cmdVar;
            var rspVar = default(SIPtype.T_ACS_ItemInformation);
            bool fService;

            cmdVar = cmd;
            fService = RequestServiceACSITEMINFO(SIPtype.EnumMessageID.miItemInformation, cmdVar,ref rspVar, Async);



            if (fService)
                rsp = rspVar;

            ItemInformationRet = fService;
            return ItemInformationRet;
        }

        public bool SC_Checkin(SIPtype.T_SC_Checkin cmd, ref SIPtype.T_ACS_Checkin rsp, bool Async = false)

        {
            bool CheckinRet = default;

            SIPtype.T_SC_Checkin cmdVar;
            var rspVar = default(SIPtype.T_ACS_Checkin);
            bool fService;

            cmdVar = cmd;
            fService = RequestServiceACSCheckin(SIPtype.EnumMessageID.miCheckin, cmdVar, ref rspVar, Async);

            if (fService)
                rsp = rspVar;

            CheckinRet = fService;
            return CheckinRet;

        }

        public bool SC_Checkout(SIPtype.T_SC_Checkout cmd, ref SIPtype.T_ACS_Checkout rsp, bool Async = false)

        {
            bool CheckoutRet = default;

            SIPtype.T_SC_Checkout cmdVar;
            var rspVar = default(SIPtype.T_ACS_Checkout);
            bool fService;

            cmdVar = cmd;
            fService = RequestServiceACSCheckout(SIPtype.EnumMessageID.miCheckout, cmdVar, ref rspVar, Async);

            if (fService)
                rsp = rspVar;

            CheckoutRet = fService;
            return CheckoutRet;

        }

        public bool SC_PatronStatus(SIPtype.T_SC_PatronStatus cmd, ref SIPtype.T_ACS_PatronStatus rsp, bool Async = false)

        {
            bool PatronStatusRet = default;

            SIPtype.T_SC_PatronStatus cmdVar;
            var rspVar = default(SIPtype.T_ACS_PatronStatus);
            bool fService;

            cmdVar = cmd;
            fService = RequestServiceACSPatronStatus(SIPtype.EnumMessageID.miCheckout, cmdVar, ref rspVar, Async);

            if (fService)
                rsp = rspVar;

            PatronStatusRet = fService;
            return PatronStatusRet;

        }


        public bool Login(SIPtype.T_SC_Login cmd, ref SIPtype.T_ACS_Login rsp, bool Async = false)



        {
            bool LoginRet = default;

            SIPtype.T_SC_Login cmdVar;
            var rspVar = default(SIPtype.T_ACS_Login);
            bool fService;

            cmdVar = cmd;
            fService = RequestServiceACSLOGIN(SIPtype.EnumMessageID.miLogin, cmdVar, ref rspVar, Async);



            if (fService)
                rsp = rspVar;

            LoginRet = fService;
            return LoginRet;
        }



        private bool RequestServiceACSSTATUS(SIPtype.EnumMessageID miSCStatus, SIPtype.T_SC_SCStatus cmdVar, ref SIPtype.T_ACS_ACSStatus rspVar, bool async)

        {
            bool RequestServiceRet = default;

            bool fCommand;
            var fResponse = default(bool);

            string strCmd = Constants.vbNullString;
            string strResp;

            string fd = mvarFieldDelimiter;

            int nTimeout = mvarRetries;
            int nResend;
            int i;

            nResend = mvarRetries;  // Retry counter for Resend

            SIPtype.T_SC_ItemInformation cmdItemInformation;
            SIPtype.T_SC_Login cmdLogin;
            SIPtype.T_SC_SCStatus cmdSCStatus;

            var rspItemInformation = default(SIPtype.T_ACS_ItemInformation);
            var rspLogin = default(SIPtype.T_ACS_Login);
            var rspACSStatus = default(SIPtype.T_ACS_ACSStatus);




            cmdSCStatus = (SIPtype.T_SC_SCStatus)cmdVar;
            if (modSIP.CheckSCSCStatus(ref cmdSCStatus))
            {
                strCmd = modSIP.FormatSCSCStatus(ref cmdSCStatus, ref fd);
            }



            if (string.IsNullOrEmpty(strCmd))
            {
                // Debug.Print("Wrong Command")
                mvarnErrorCode = ERRORInvalidArgument;
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            if (mvarfSendSequenceNumber)
            {
                strCmd = strCmd + "AY" + PickSequenceNumber().ToString();
            }

            if (mvarfSendChecksum)
            {
                strCmd = strCmd + "AZ";
                strCmd = strCmd + CalculCheckSum(strCmd);
            }

            strCmd = strCmd + "\r";

            if ((SendCommandMessage(strCmd, true)) == false)
            {
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            nTimeout = nTimeout - 1;

            if (async)
            {
                RequestServiceRet = true;
                return RequestServiceRet;
            }


        WaitHandler:
            ;

            if (WaitIncomingMessage() == modSIP.WAIT_TIMEOUT)
            {
                if (nTimeout > 0)
                {
                    SendLastCommand();
                    nTimeout = nTimeout - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Time out
                    // Debug.Print("Timeout for incoming message")
                    mvarnErrorCode = ERRORResponseTimeout;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (!VerifyCheckSum(mvarstrLastResponse))
            {
                // Resend until counter expires
                if (nResend > 0)
                {
                    Request_ACSResend_Async();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))

            {
                if (nResend > 0)
                {
                    SendLastCommand();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (mvarfSendSequenceNumber & mvarfRecvSequenceNumber)
            {
                if (modSIP.ExtractSequenceNumber(ref mvarstrLastResponse, ref mvarfRecvChecksum) != mvarnOldSequenceNumber)


                {
                    // Wait for next message
                    // Debug.Print("SequenceNumber mismatch. Continue waiting ...")
                    goto WaitHandler;
                }
            }

            strResp = modSIP.ExtractBareMessage(mvarstrLastResponse, mvarfRecvSequenceNumber, mvarfRecvChecksum);



            fResponse = modSIP.ParseResponseACSStatus(strResp, ref rspACSStatus, fd);


            if (fResponse)
                rspVar = rspACSStatus;


            if (!fResponse)
            {
                mvarnErrorCode = ERRORInvalidSIPMessage;
                // Debug.Print("Incorrect field in the message")
                // Incorrect field in the message
            }

            RequestServiceRet = fResponse;
            return RequestServiceRet;


            // throw new NotImplementedException();
        }

        //private bool RequestServiceForAll(SIPtype.EnumMessageID serviceType, object cmd, ref SIPtype.T_ACS_Checkin resp, bool isAsync = false)

        //{
        //    resp = null;
        //    bool fResponse = false;

        //    // Build strings and counters
        //    string strCmd = string.Empty;
        //    string strResp;
        //    string fd = mvarFieldDelimiter;

        //    int nTimeout = mvarRetries;
        //    int nResend = mvarRetries;
        //    int i; // if you need it elsewhere


        //    SIPtype.T_SC_Checkin cmdCheckin;
        //    SIPtype.T_SC_Checkout cmdCheckout;
        //    SIPtype.T_SC_ItemInformation cmdItemInformation;
        //    SIPtype.T_SC_Login cmdLogin;
        //    SIPtype.T_SC_SCStatus cmdSCStatus;
        //    SIPtype.T_ACS_Checkin rspCheckin;
        //    SIPtype.T_ACS_Checkout rspCheckout;
        //    SIPtype.T_ACS_ItemInformation rspItemInformation;
        //    SIPtype.T_ACS_PatronStatus rspPatronStatus;
        //    SIPtype.T_ACS_Login rspLogin;
        //    SIPtype.T_ACS_ACSStatus rspACSStatus;
        //    // === 1) Format the outgoing command ===
        //    switch (serviceType)
        //    {

        //        case SIPtype.EnumMessageID.miCheckin:
        //            cmdCheckin = (SIPtype.T_SC_Checkin)cmd;
        //            if (modSIP.CheckSCCheckin(ref cmdCheckin))
        //                strCmd = modSIP.FormatSCCheckin(ref cmdCheckin, ref fd);
        //            break;

        //        //case SIPtype.EnumMessageID.miCheckout:
        //        //    cmdCheckout = (SIPtype.T_SC_Checkout)cmd;
        //        //    if (modSIP.CheckSCCheckout(cmdCheckout))
        //        //        strCmd = modSIP.FormatSCCheckout(cmdCheckout, fd);
        //        //    break;


        //        default:
        //            // Unsupported service
        //            // Debug.Assert(false);
        //            break;
        //    }

        //    // If nothing formatted, bail out
        //    if (string.IsNullOrEmpty(strCmd))
        //    {
        //        mvarnErrorCode = ERRORInvalidArgument;
        //        return false;
        //    }

        //    // Sequence number?
        //    if (mvarfSendSequenceNumber)
        //        strCmd += "AY" + PickSequenceNumber().ToString();

        //    // Checksum?
        //    if (mvarfSendChecksum)
        //        strCmd += "AZ" + CalculCheckSum(strCmd);

        //    // Terminate with CR
        //    strCmd += "\r";

        //    // Send the command
        //    if (!SendCommandMessage(strCmd, true))
        //        return false;

        //    nTimeout--;

        //    // Fire-and-forget?
        //    if (isAsync)
        //        return true;

        //    // === 2) Wait for, verify, possibly resend ===
        //    WaitHandler:
        //    if (WaitIncomingMessage() == modSIP.WAIT_TIMEOUT)
        //    {
        //        if (nTimeout > 0)
        //        {
        //            SendLastCommand();
        //            nTimeout--;
        //            goto WaitHandler;
        //        }
        //        else
        //        {
        //            mvarnErrorCode = ERRORResponseTimeout;
        //            return false;
        //        }
        //    }

        //    if (!VerifyCheckSum(mvarstrLastResponse))
        //    {
        //        if (nResend-- > 0)
        //        {
        //            Request_ACSResend_Async();
        //            goto WaitHandler;
        //        }
        //        else
        //        {
        //            mvarnErrorCode = ERRORRetryFailed;
        //            return false;
        //        }
        //    }

        //    if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))
        //    {
        //        if (nResend-- > 0)
        //        {
        //            SendLastCommand();
        //            goto WaitHandler;
        //        }
        //        else
        //        {
        //            mvarnErrorCode = ERRORRetryFailed;
        //            return false;
        //        }
        //    }

        //    if (mvarfSendSequenceNumber && mvarfRecvSequenceNumber)
        //    {
        //        if (modSIP.ExtractSequenceNumber(ref mvarstrLastResponse, ref mvarfRecvChecksum)
        //            != mvarnOldSequenceNumber)
        //        {
        //            goto WaitHandler;
        //        }
        //    }

        //    // Strip framing
        //    strResp = modSIP.ExtractBareMessage(
        //        mvarstrLastResponse,
        //        mvarfRecvSequenceNumber,
        //        mvarfRecvChecksum);

        //    // === 3) Parse the response ===
        //    switch (serviceType)
        //    {
        //        //case SIPtype.EnumMessageID.miBlockPatron:
        //        //    fResponse = modSIP.ParseResponsePatronStatus(strResp, ref rspPatronStatus, fd);
        //        //    if (fResponse) resp = rspPatronStatus;
        //        //    break;

        //        case SIPtype.EnumMessageID.miCheckin:
        //            fResponse = modSIP.ParseResponseCheckin(strResp, out rspCheckin, fd);
        //            if (fResponse) resp = rspCheckin;
        //            break;

        //        case SIPtype.EnumMessageID.miCheckout:
        //            fResponse = modSIP.ParseResponseCheckout(strResp, out rspCheckout, fd);
        //            if (fResponse) resp = rspCheckout;
        //            break;

        //        //case SIPtype.EnumMessageID.miHold:
        //        //    fResponse = ParseResponseHold(strResp, ref rspHold, fd);
        //        //    if (fResponse) resp = rspHold;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miItemInformation:
        //        //    fResponse = ParseResponseItemInformation(strResp, ref rspItemInformation, fd);
        //        //    if (fResponse) resp = rspItemInformation;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miItemStatusUpdate:
        //        //    fResponse = ParseResponseItemStatusUpdate(strResp, ref rspItemStatusUpdate, fd);
        //        //    if (fResponse) resp = rspItemStatusUpdate;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miPatronStatus:
        //        //    fResponse = ParseResponsePatronStatus(strResp, ref rspPatronStatus, fd);
        //        //    if (fResponse) resp = rspPatronStatus;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miPatronEnable:
        //        //    fResponse = ParseResponsePatronEnable(strResp, ref rspPatronEnable, fd);
        //        //    if (fResponse) resp = rspPatronEnable;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miRenew:
        //        //    fResponse = ParseResponseRenew(strResp, ref rspRenew, fd);
        //        //    if (fResponse) resp = rspRenew;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miEndPatronSession:
        //        //    fResponse = ParseResponseEndPatronSession(strResp, ref rspEndPatronSession, fd);
        //        //    if (fResponse) resp = rspEndPatronSession;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miFeePaid:
        //        //    fResponse = ParseResponseFeePaid(strResp, ref rspFeePaid, fd);
        //        //    if (fResponse) resp = rspFeePaid;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miPatronInformation:
        //        //    fResponse = ParseResponsePatronInformation(strResp, ref rspPatronInformation, fd);
        //        //    if (fResponse) resp = rspPatronInformation;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miRenewAll:
        //        //    fResponse = ParseResponseRenewAll(strResp, ref rspRenewAll, fd);
        //        //    if (fResponse) resp = rspRenewAll;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miLogin:
        //        //    fResponse = ParseResponseLogin(strResp, ref rspLogin, fd);
        //        //    if (fResponse) resp = rspLogin;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miSCStatus:
        //        //    fResponse = ParseResponseACSStatus(strResp, ref rspACSStatus, fd);
        //        //    if (fResponse) resp = rspACSStatus;
        //        //    break;

        //        default:
        //            //Debug.Assert(false);
        //            break;
        //    }

        //    if (!fResponse)
        //        mvarnErrorCode = ERRORInvalidSIPMessage;

        //    return fResponse;
        //}

        //private bool RequestServiceForAll(SIPtype.EnumMessageID serviceType, object cmd, ref SIPtype.T_ACS_Checkin resp, bool isAsync = false)

        //{
        //    resp = null;
        //    bool fResponse = false;

        //    // Build strings and counters
        //    string strCmd = string.Empty;
        //    string strResp;
        //    string fd = mvarFieldDelimiter;

        //    int nTimeout = mvarRetries;
        //    int nResend = mvarRetries;
        //    int i; // if you need it elsewhere

        //    // Declare all possible command/response structs
        //    //SIPtype.T_SC_BlockPatron cmdBlockPatron;
        //    SIPtype.T_SC_Checkin cmdCheckin;
        //    SIPtype.T_SC_Checkout cmdCheckout;
        //    //SIPtype.T_SC_Hold cmdHold;
        //    SIPtype.T_SC_ItemInformation cmdItemInformation;
        //    //SIPtype.T_SC_TaggingInformation cmdTaggingInformation;
        //    //SIPtype.T_SC_ItemStatusUpdate cmdItemStatusUpdate;
        //    //SIPtype.T_SC_PatronStatus cmdPatronStatus;
        //    //SIPtype.T_SC_PatronEnable cmdPatronEnable;
        //    //SIPtype.T_SC_Renew cmdRenew;
        //    //SIPtype.T_SC_EndPatronSession cmdEndPatronSession;
        //    //SIPtype.T_SC_FeePaid cmdFeePaid;
        //    //SIPtype.T_SC_PatronInformation cmdPatronInformation;
        //    //SIPtype.T_SC_RenewAll cmdRenewAll;
        //    SIPtype.T_SC_Login cmdLogin;
        //    SIPtype.T_SC_SCStatus cmdSCStatus;

        //    SIPtype.T_ACS_Checkin rspCheckin;
        //    SIPtype.T_ACS_Checkout rspCheckout;
        //    //SIPtype.T_ACS_Hold rspHold;
        //    SIPtype.T_ACS_ItemInformation rspItemInformation;
        //    //SIPtype.T_ACS_ItemStatusUpdate rspItemStatusUpdate;
        //    SIPtype.T_ACS_PatronStatus rspPatronStatus;
        //    //SIPtype.T_ACS_PatronEnable rspPatronEnable;
        //    //SIPtype.T_ACS_Renew rspRenew;
        //    //SIPtype.T_ACS_EndPatronSession rspEndPatronSession;
        //    //SIPtype.T_ACS_FeePaid rspFeePaid;
        //    //SIPtype.T_ACS_PatronInformation rspPatronInformation;
        //    //SIPtype.T_ACS_RenewAll rspRenewAll;
        //    SIPtype.T_ACS_Login rspLogin;
        //    SIPtype.T_ACS_ACSStatus rspACSStatus;

        //    // === 1) Format the outgoing command ===
        //    switch (serviceType)
        //    {
        //        //case SIPtype.EnumMessageID.miBlockPatron:
        //        //    cmdBlockPatron = (SIPtype.T_SC_BlockPatron)cmd;
        //        //    if (CheckSCBlockPatron(cmdBlockPatron))
        //        //        strCmd = FormatSCBlockPatron(cmdBlockPatron, fd);
        //        //    break;

        //        case SIPtype.EnumMessageID.miCheckin:
        //            cmdCheckin = (SIPtype.T_SC_Checkin)cmd;
        //            if (modSIP.CheckSCCheckin(ref cmdCheckin))
        //                strCmd =modSIP.FormatSCCheckin(ref cmdCheckin, ref fd);
        //            break;

        //        //case SIPtype.EnumMessageID.miCheckout:
        //        //    cmdCheckout = (SIPtype.T_SC_Checkout)cmd;
        //        //    if (modSIP.CheckSCCheckout(cmdCheckout))
        //        //        strCmd = modSIP.FormatSCCheckout(cmdCheckout, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miHold:
        //        //    cmdHold = (SIPtype.T_SC_Hold)cmd;
        //        //    if (CheckSCHold(cmdHold))
        //        //        strCmd = FormatSCHold(cmdHold, fd);
        //        //    break;

        //        case SIPtype.EnumMessageID.miItemInformation:
        //            cmdItemInformation = (SIPtype.T_SC_ItemInformation)cmd;
        //            if (modSIP.CheckSCItemInformation(ref cmdItemInformation))
        //                strCmd = modSIP.FormatSCItemInformation(ref cmdItemInformation, ref fd);
        //            break;

        //        //case SIPtype.EnumMessageID.miTaggingInformation:
        //        //    cmdTaggingInformation = (SIPtype.T_SC_TaggingInformation)cmd;
        //        //    if (modSIP.Check(cmdTaggingInformation))
        //        //        strCmd = FormatSCTaggingInformation(cmdTaggingInformation, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miItemStatusUpdate:
        //        //    cmdItemStatusUpdate = (SIPtype.T_SC_ItemStatusUpdate)cmd;
        //        //    if (CheckSCItemStatusUpdate(cmdItemStatusUpdate))
        //        //        strCmd = FormatSCItemStatusUpdate(cmdItemStatusUpdate, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miPatronStatus:
        //        //    cmdPatronStatus = (SIPtype.T_SC_PatronStatus)cmd;
        //        //    resp = rspPatronStatus;  // prepare out-param
        //        //    if (CheckSCPatronStatus(cmdPatronStatus))
        //        //        strCmd = FormatSCPatronStatus(cmdPatronStatus, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miPatronEnable:
        //        //    cmdPatronEnable = (SIPtype.T_SC_PatronEnable)cmd;
        //        //    if (CheckSCPatronEnable(cmdPatronEnable))
        //        //        strCmd = FormatSCPatronEnable(cmdPatronEnable, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miRenew:
        //        //    cmdRenew = (SIPtype.T_SC_Renew)cmd;
        //        //    if (CheckSCRenew(cmdRenew))
        //        //        strCmd = FormatSCRenew(cmdRenew, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miEndPatronSession:
        //        //    cmdEndPatronSession = (SIPtype.T_SC_EndPatronSession)cmd;
        //        //    if (CheckSCEndPatronSession(cmdEndPatronSession))
        //        //        strCmd = FormatSCEndPatronSession(cmdEndPatronSession, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miFeePaid:
        //        //    cmdFeePaid = (SIPtype.T_SC_FeePaid)cmd;
        //        //    if (CheckSCFeePaid(cmdFeePaid))
        //        //        strCmd = FormatSCFeePaid(cmdFeePaid, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miPatronInformation:
        //        //    cmdPatronInformation = (SIPtype.T_SC_PatronInformation)cmd;
        //        //    if (CheckSCPatronInformation(cmdPatronInformation))
        //        //        strCmd = FormatSCPatronInformation(cmdPatronInformation, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miRenewAll:
        //        //    cmdRenewAll = (SIPtype.T_SC_RenewAll)cmd;
        //        //    if (CheckSCRenewAll(cmdRenewAll))
        //        //        strCmd = FormatSCRenewAll(cmdRenewAll, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miLogin:
        //        //    cmdLogin = (SIPtype.T_SC_Login)cmd;
        //        //    if (CheckSCLogin(cmdLogin))
        //        //        strCmd = FormatSCLogin(cmdLogin, fd);
        //        //    break;

        //        //case SIPtype.EnumMessageID.miSCStatus:
        //        //    cmdSCStatus = (SIPtype.T_SC_SCStatus)cmd;
        //        //    if (CheckSCSCStatus(cmdSCStatus))
        //        //        strCmd = FormatSCSCStatus(cmdSCStatus, fd);
        //        //    break;

        //        default:
        //            // Unsupported service
        //            // Debug.Assert(false);
        //            break;
        //    }

        //    // If nothing formatted, bail out
        //    if (string.IsNullOrEmpty(strCmd))
        //    {
        //        mvarnErrorCode = ERRORInvalidArgument;
        //        return false;
        //    }

        //    // Sequence number?
        //    if (mvarfSendSequenceNumber)
        //        strCmd += "AY" + PickSequenceNumber().ToString();

        //    // Checksum?
        //    if (mvarfSendChecksum)
        //        strCmd += "AZ" + CalculCheckSum(strCmd);

        //    // Terminate with CR
        //    strCmd += "\r";

        //    // Send the command
        //    if (!SendCommandMessage(strCmd, true))
        //        return false;

        //    nTimeout--;

        //    // Fire-and-forget?
        //    if (isAsync)
        //        return true;

        //    // === 2) Wait for, verify, possibly resend ===
        //    WaitHandler:
        //    if (WaitIncomingMessage() == modSIP.WAIT_TIMEOUT)
        //    {
        //        if (nTimeout > 0)
        //        {
        //            SendLastCommand();
        //            nTimeout--;
        //            goto WaitHandler;
        //        }
        //        else
        //        {
        //            mvarnErrorCode = ERRORResponseTimeout;
        //            return false;
        //        }
        //    }

        //    if (!VerifyCheckSum(mvarstrLastResponse))
        //    {
        //        if (nResend-- > 0)
        //        {
        //            Request_ACSResend_Async();
        //            goto WaitHandler;
        //        }
        //        else
        //        {
        //            mvarnErrorCode = ERRORRetryFailed;
        //            return false;
        //        }
        //    }

        //    if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))
        //    {
        //        if (nResend-- > 0)
        //        {
        //            SendLastCommand();
        //            goto WaitHandler;
        //        }
        //        else
        //        {
        //            mvarnErrorCode = ERRORRetryFailed;
        //            return false;
        //        }
        //    }

        //    if (mvarfSendSequenceNumber && mvarfRecvSequenceNumber)
        //    {
        //        if (modSIP.ExtractSequenceNumber(ref mvarstrLastResponse, ref mvarfRecvChecksum)
        //            != mvarnOldSequenceNumber)
        //        {
        //            goto WaitHandler;
        //        }
        //    }

        //    // Strip framing
        //    strResp = modSIP.ExtractBareMessage(
        //        mvarstrLastResponse,
        //        mvarfRecvSequenceNumber,
        //        mvarfRecvChecksum);

        //    // === 3) Parse the response ===
        //    switch (serviceType)
        //    {
        //        //case SIPtype.EnumMessageID.miBlockPatron:
        //        //    fResponse = modSIP.ParseResponsePatronStatus(strResp, ref rspPatronStatus, fd);
        //        //    if (fResponse) resp = rspPatronStatus;
        //        //    break;

        //        case SIPtype.EnumMessageID.miCheckin:
        //            fResponse = modSIP.ParseResponseCheckin(strResp, out rspCheckin, fd);
        //            if (fResponse) resp = rspCheckin;
        //            break;

        //        case SIPtype.EnumMessageID.miCheckout:
        //            fResponse = modSIP.ParseResponseCheckout(strResp, out rspCheckout, fd);
        //            if (fResponse) resp = rspCheckout;
        //            break;

        //        //case SIPtype.EnumMessageID.miHold:
        //        //    fResponse = ParseResponseHold(strResp, ref rspHold, fd);
        //        //    if (fResponse) resp = rspHold;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miItemInformation:
        //        //    fResponse = ParseResponseItemInformation(strResp, ref rspItemInformation, fd);
        //        //    if (fResponse) resp = rspItemInformation;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miItemStatusUpdate:
        //        //    fResponse = ParseResponseItemStatusUpdate(strResp, ref rspItemStatusUpdate, fd);
        //        //    if (fResponse) resp = rspItemStatusUpdate;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miPatronStatus:
        //        //    fResponse = ParseResponsePatronStatus(strResp, ref rspPatronStatus, fd);
        //        //    if (fResponse) resp = rspPatronStatus;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miPatronEnable:
        //        //    fResponse = ParseResponsePatronEnable(strResp, ref rspPatronEnable, fd);
        //        //    if (fResponse) resp = rspPatronEnable;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miRenew:
        //        //    fResponse = ParseResponseRenew(strResp, ref rspRenew, fd);
        //        //    if (fResponse) resp = rspRenew;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miEndPatronSession:
        //        //    fResponse = ParseResponseEndPatronSession(strResp, ref rspEndPatronSession, fd);
        //        //    if (fResponse) resp = rspEndPatronSession;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miFeePaid:
        //        //    fResponse = ParseResponseFeePaid(strResp, ref rspFeePaid, fd);
        //        //    if (fResponse) resp = rspFeePaid;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miPatronInformation:
        //        //    fResponse = ParseResponsePatronInformation(strResp, ref rspPatronInformation, fd);
        //        //    if (fResponse) resp = rspPatronInformation;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miRenewAll:
        //        //    fResponse = ParseResponseRenewAll(strResp, ref rspRenewAll, fd);
        //        //    if (fResponse) resp = rspRenewAll;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miLogin:
        //        //    fResponse = ParseResponseLogin(strResp, ref rspLogin, fd);
        //        //    if (fResponse) resp = rspLogin;
        //        //    break;

        //        //case SIPtype.EnumMessageID.miSCStatus:
        //        //    fResponse = ParseResponseACSStatus(strResp, ref rspACSStatus, fd);
        //        //    if (fResponse) resp = rspACSStatus;
        //        //    break;

        //        default:
        //            //Debug.Assert(false);
        //            break;
        //    }

        //    if (!fResponse)
        //        mvarnErrorCode = ERRORInvalidSIPMessage;

        //    return fResponse;
        //}

        //private bool RequestServiceForAl(SIPtype.EnumMessageID ServiceType, object cmd, ref object resp, bool Async = false)
        //{
        //    bool fCommand;
        //    bool fResponse;

        //    string strCmd = Constants.vbNullString;
        //    string strResp;

        //    string fd = mvarFieldDelimiter;

        //    int nTimeout = mvarRetries;
        //    int nResend;
        //    int i;

        //    nResend = mvarRetries;  // Retry counter for Resend

        //    //SIPtype.T_SC_BlockPatron cmdBlockPatron;
        //    SIPtype.T_SC_Checkin cmdCheckin;
        //    SIPtype.T_SC_Checkout cmdCheckout;
        //    //SIPtype.T_SC_Hold cmdHold;
        //    SIPtype.T_SC_ItemInformation cmdItemInformation;
        //    //SIPtype.T_SC_TaggingInformation cmdTaggingInformation;
        //    //SIPtype.T_SC_ItemStatusUpdate cmdItemStatusUpdate;
        //    //SIPtype.T_SC_PatronStatus cmdPatronStatus;
        //    //SIPtype.T_SC_PatronEnable cmdPatronEnable;
        //    //SIPtype.T_SC_Renew cmdRenew;
        //    //SIPtype.T_SC_EndPatronSession cmdEndPatronSession;
        //    //SIPtype.T_SC_FeePaid cmdFeePaid;
        //    //SIPtype.T_SC_PatronInformation cmdPatronInformation;
        //    //SIPtype.T_SC_RenewAll cmdRenewAll;
        //    SIPtype.T_SC_Login cmdLogin;
        //    SIPtype.T_SC_SCStatus cmdSCStatus;

        //    SIPtype.T_ACS_Checkin rspCheckin;
        //    SIPtype.T_ACS_Checkout rspCheckout;
        //    //SIPtype.T_ACS_Hold rspHold;
        //    SIPtype.T_ACS_ItemInformation rspItemInformation;
        //    //SIPtype.T_ACS_ItemStatusUpdate rspItemStatusUpdate;
        //    //SIPtype.T_ACS_PatronStatus rspPatronStatus;
        //    //SIPtype.T_ACS_PatronEnable rspPatronEnable;
        //    //SIPtype.T_ACS_Renew rspRenew;
        //    //SIPtype.T_ACS_EndPatronSession rspEndPatronSession;
        //    //SIPtype.T_ACS_FeePaid rspFeePaid;
        //    //SIPtype.T_ACS_PatronInformation rspPatronInformation;
        //    //SIPtype.T_ACS_RenewAll rspRenewAll;
        //    SIPtype.T_ACS_Login rspLogin;
        //    SIPtype.T_ACS_ACSStatus rspACSStatus;

        //    switch (ServiceType)
        //    {
        //        //case object _ when SIPtype.EnumMessageID.miBlockPatron:
        //        //    {
        //        //        cmdBlockPatron = cmd;
        //        //        if (CheckSCBlockPatron(cmdBlockPatron))
        //        //            strCmd = FormatSCBlockPatron(cmdBlockPatron, fd);
        //        //        break;
        //        //    }

        //        case SIPtype.EnumMessageID.miCheckin:
        //            {
        //                cmdCheckin = (SIPtype.T_SC_Checkin)cmd;
        //                if (modSIP.CheckSCCheckin(ref cmdCheckin))
        //                    strCmd = modSIP.FormatSCCheckin(ref cmdCheckin, ref fd);
        //                break;
        //            }

        //        //case SIPtype.EnumMessageID.miCheckout:
        //        //    {
        //        //        cmdCheckout = (SIPtype.T_SC_Checkout)cmd;
        //        //        if (modSIP.CheckSCCheckout(cmdCheckout))
        //        //            strCmd = FormatSCCheckout(cmdCheckout, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miHold:
        //        //    {
        //        //        cmdHold = cmd;
        //        //        if (CheckSCHold(cmdHold))
        //        //            strCmd = FormatSCHold(cmdHold, fd);
        //        //        break;
        //        //    }

        //        //case  SIPtype.EnumMessageID.miItemInformation:
        //        //    {
        //        //        cmdItemInformation = cmd;
        //        //        if (CheckSCItemInformation(cmdItemInformation))
        //        //            strCmd = FormatSCItemInformation(cmdItemInformation, fd);
        //        //        break;
        //        //    }

        //        //case  SIPtype.EnumMessageID.miTaggingInformation:
        //        //    {
        //        //        cmdTaggingInformation = cmd;
        //        //        if (CheckSCTaggingInformation(cmdTaggingInformation))
        //        //            strCmd = FormatSCTaggingInformation(cmdTaggingInformation, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miItemStatusUpdate:
        //        //    {
        //        //        cmdItemStatusUpdate = cmd;
        //        //        if (CheckSCItemStatusUpdate(cmdItemStatusUpdate))
        //        //            strCmd = FormatSCItemStatusUpdate(cmdItemStatusUpdate, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miPatronStatus:
        //        //    {
        //        //        cmdPatronStatus = cmd;
        //        //        resp = rspPatronStatus;
        //        //        if (CheckSCPatronStatus(cmdPatronStatus))
        //        //            strCmd = FormatSCPatronStatus(cmdPatronStatus, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miPatronEnable:
        //        //    {
        //        //        cmdPatronEnable = cmd;
        //        //        if (CheckSCPatronEnable(cmdPatronEnable))
        //        //            strCmd = FormatSCPatronEnable(cmdPatronEnable, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miRenew:
        //        //    {
        //        //        cmdRenew = cmd;
        //        //        if (CheckSCRenew(cmdRenew))
        //        //            strCmd = FormatSCRenew(cmdRenew, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miEndPatronSession:
        //        //    {
        //        //        cmdEndPatronSession = cmd;
        //        //        if (CheckSCEndPatronSession(cmdEndPatronSession))
        //        //            strCmd = FormatSCEndPatronSession(cmdEndPatronSession, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miFeePaid:
        //            //{
        //            //    cmdFeePaid = cmd;
        //            //    if (CheckSCFeePaid(cmdFeePaid))
        //            //        strCmd = FormatSCFeePaid(cmdFeePaid, fd);
        //            //    break;
        //            //}

        //        //case object _ when SIPtype.EnumMessageID.miPatronInformation:
        //        //    {
        //        //        cmdPatronInformation = cmd;
        //        //        if (CheckSCPatronInformation(cmdPatronInformation))
        //        //            strCmd = FormatSCPatronInformation(cmdPatronInformation, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miRenewAll:
        //        //    {
        //        //        cmdRenewAll = cmd;
        //        //        if (CheckSCRenewAll(cmdRenewAll))
        //        //            strCmd = FormatSCRenewAll(cmdRenewAll, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miLogin:
        //        //    {
        //        //        cmdLogin = cmd;
        //        //        if (CheckSCLogin(cmdLogin))
        //        //            strCmd = FormatSCLogin(cmdLogin, fd);
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miSCStatus:
        //        //    {
        //        //        cmdSCStatus = cmd;
        //        //        if (CheckSCSCStatus(cmdSCStatus))
        //        //            strCmd = FormatSCSCStatus(cmdSCStatus, fd);
        //        //        break;
        //        //    }

        //        default:
        //            {
        //                break;
        //            }
        //    }

        //    if (strCmd == Constants.vbNullString)
        //    {
        //        // Debug.Print("Wrong Command")
        //        mvarnErrorCode = ERRORInvalidArgument;
        //        RequestServiceForAll = false;
        //        return;
        //    }

        //    if (mvarfSendSequenceNumber)
        //        strCmd = strCmd + "AY" + System.Convert.ToHexString(PickSequenceNumber());

        //    if (mvarfSendChecksum)
        //    {
        //        strCmd = strCmd + "AZ";
        //        strCmd = strCmd + CalculCheckSum(strCmd);
        //    }

        //    strCmd = strCmd + Strings.Chr(13);

        //    if (!SendCommandMessage(strCmd, true))
        //    {
        //        RequestService = false;
        //        return;
        //    }

        //    nTimeout = nTimeout - 1;

        //    if (Async)
        //    {
        //        RequestService = true;
        //        return;
        //    }

        //WaitHandler:
        //    ;
        //    if (WaitIncomingMessage() == WAIT_TIMEOUT)
        //    {
        //        if (nTimeout > 0)
        //        {
        //            SendLastCommand();
        //            nTimeout = nTimeout - 1;
        //            goto WaitHandler;
        //        }
        //        else
        //        {
        //            // Time out
        //            // Debug.Print("Timeout for incoming message")
        //            mvarnErrorCode = ERRORResponseTimeout;
        //            RequestService = false;
        //            return;
        //        }
        //    }

        //    if (!VerifyCheckSum(mvarstrLastResponse))
        //    {
        //        // Resend until counter expires
        //        if (nResend > 0)
        //        {
        //            Request_ACSResend_Async();
        //            nResend = nResend - 1;
        //            goto WaitHandler;
        //        }
        //        else
        //        {
        //            // Resend Retry failed
        //            // Debug.Print("Resend counter expires")
        //            mvarnErrorCode = ERRORRetryFailed;
        //            RequestService = false;
        //            return;
        //        }
        //    }

        //    if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))
        //    {
        //        if (nResend > 0)
        //        {
        //            SendLastCommand();
        //            nResend = nResend - 1;
        //            goto WaitHandler;
        //        }
        //        else
        //        {
        //            // Resend Retry failed
        //            // Debug.Print("Resend counter expires")
        //            mvarnErrorCode = ERRORRetryFailed;
        //            RequestService = false;
        //            return;
        //        }
        //    }

        //    if (mvarfSendSequenceNumber & mvarfRecvSequenceNumber)
        //    {
        //        if (ExtractSequenceNumber(mvarstrLastResponse, mvarfRecvChecksum) != mvarnOldSequenceNumber)
        //            // Wait for next message
        //            // Debug.Print("SequenceNumber mismatch. Continue waiting ...")
        //            goto WaitHandler;
        //    }

        //    strResp = ExtractBareMessage(mvarstrLastResponse, mvarfRecvSequenceNumber, mvarfRecvChecksum);

        //    switch (ServiceType)
        //    {
        //        //case object _ when SIPtype.EnumMessageID.miBlockPatron:
        //        //    {
        //        //        fResponse = ParseResponsePatronStatus(strResp, rspPatronStatus, fd);
        //        //        if (fResponse)
        //        //            resp = rspPatronStatus;
        //        //        break;
        //        //    }

        //        case object _ when SIPtype.EnumMessageID.miCheckin:
        //            {
        //                fResponse = ParseResponseCheckin(strResp, rspCheckin, fd);
        //                if (fResponse)
        //                    resp = rspCheckin;
        //                break;
        //            }

        //        case object _ when SIPtype.EnumMessageID.miCheckout:
        //            {
        //                fResponse = ParseResponseCheckout(strResp, rspCheckout, fd);
        //                if (fResponse)
        //                    resp = rspCheckout;
        //                break;
        //            }

        //        //case object _ when SIPtype.EnumMessageID.miHold:
        //        //    {
        //        //        fResponse = ParseResponseHold(strResp, rspHold, fd);
        //        //        if (fResponse)
        //        //            resp = rspHold;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miItemInformation:
        //        //    {
        //        //        fResponse = ParseResponseItemInformation(strResp, rspItemInformation, fd);
        //        //        if (fResponse)
        //        //            resp = rspItemInformation;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miItemStatusUpdate:
        //        //    {
        //        //        fResponse = ParseResponseItemStatusUpdate(strResp, rspItemStatusUpdate, fd);
        //        //        if (fResponse)
        //        //            resp = rspItemStatusUpdate;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miPatronStatus:
        //        //    {
        //        //        fResponse = ParseResponsePatronStatus(strResp, rspPatronStatus, fd);
        //        //        if (fResponse)
        //        //            resp = rspPatronStatus;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miPatronEnable:
        //        //    {
        //        //        fResponse = ParseResponsePatronEnable(strResp, rspPatronEnable, fd);
        //        //        if (fResponse)
        //        //            resp = rspPatronEnable;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miRenew:
        //        //    {
        //        //        fResponse = ParseResponseRenew(strResp, rspRenew, fd);
        //        //        if (fResponse)
        //        //            resp = rspRenew;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miEndPatronSession:
        //        //    {
        //        //        fResponse = ParseResponseEndPatronSession(strResp, rspEndPatronSession, fd);
        //        //        if (fResponse)
        //        //            resp = rspEndPatronSession;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miFeePaid:
        //        //    {
        //        //        fResponse = ParseResponseFeePaid(strResp, rspFeePaid, fd);
        //        //        if (fResponse)
        //        //            resp = rspFeePaid;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miPatronInformation:
        //        //    {
        //        //        fResponse = ParseResponsePatronInformation(strResp, rspPatronInformation, fd);
        //        //        if (fResponse)
        //        //            resp = rspPatronInformation;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miRenewAll:
        //        //    {
        //        //        fResponse = ParseResponseRenewAll(strResp, rspRenewAll, fd);
        //        //        if (fResponse)
        //        //            resp = rspRenewAll;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miLogin:
        //        //    {
        //        //        fResponse = ParseResponseLogin(strResp, rspLogin, fd);
        //        //        if (fResponse)
        //        //            resp = rspLogin;
        //        //        break;
        //        //    }

        //        //case object _ when SIPtype.EnumMessageID.miSCStatus:
        //        //    {
        //        //        fResponse = ParseResponseACSStatus(strResp, rspACSStatus, fd);
        //        //        if (fResponse)
        //        //            resp = rspACSStatus;
        //        //        break;
        //        //    }

        //        default:
        //            {
        //                break;
        //            }
        //    }

        //    if (!fResponse)
        //        mvarnErrorCode = ERRORInvalidSIPMessage;

        //    RequestService = fResponse;

        //}

        private bool RequestServiceACSCheckin(SIPtype.EnumMessageID miSCCheckin, SIPtype.T_SC_Checkin cmdVar, ref SIPtype.T_ACS_Checkin rspVar, bool async)

        {
            bool RequestServiceRet = default;

            bool fCommand;
            var fResponse = default(bool);

            string strCmd = Constants.vbNullString;
            string strResp;

            string fd = mvarFieldDelimiter;

            int nTimeout = mvarRetries;
            int nResend;
            int i;

            nResend = mvarRetries;  // Retry counter for Resend

            SIPtype.T_SC_ItemInformation cmdItemInformation;
            SIPtype.T_SC_Login cmdLogin;
            SIPtype.T_SC_SCStatus cmdSCStatus;
            SIPtype.T_SC_Checkin cmdSCCheckin;
            SIPtype.T_ACS_Checkin cmdACSCheckin;


            var rspItemInformation = default(SIPtype.T_ACS_ItemInformation);
            var rspLogin = default(SIPtype.T_ACS_Login);
            var rspACSStatus = default(SIPtype.T_ACS_ACSStatus);
            var rspACSCheckin = default(SIPtype.T_ACS_Checkin);




            cmdSCCheckin = (SIPtype.T_SC_Checkin)cmdVar;
            if (modSIP.CheckSCCheckin(ref cmdSCCheckin))
            {
                strCmd = modSIP.FormatSCCheckin(ref cmdSCCheckin, ref fd);
            }



            if (string.IsNullOrEmpty(strCmd))
            {
                // Debug.Print("Wrong Command")
                mvarnErrorCode = ERRORInvalidArgument;
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            //if (mvarfSendSequenceNumber)
            //{
            strCmd = strCmd + "AY" + PickSequenceNumber().ToString();
            //}

            //if (mvarfSendChecksum)
            //{
            strCmd = strCmd + "AZ";
            strCmd = strCmd + CalculCheckSum(strCmd);
            //}

            strCmd = strCmd + "\r";

            if ((SendCommandMessage(strCmd, true)) == false)
            {
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            nTimeout = nTimeout - 1;

            if (async)
            {
                RequestServiceRet = true;
                return RequestServiceRet;
            }


        WaitHandler:
            ;

            if (WaitIncomingMessage() == modSIP.WAIT_TIMEOUT)
            {
                if (nTimeout > 0)
                {
                    SendLastCommand();
                    nTimeout = nTimeout - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Time out
                    // Debug.Print("Timeout for incoming message")
                    mvarnErrorCode = ERRORResponseTimeout;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (!VerifyCheckSum(mvarstrLastResponse))
            {
                // Resend until counter expires
                if (nResend > 0)
                {
                    Request_ACSResend_Async();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))

            {
                if (nResend > 0)
                {
                    SendLastCommand();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (mvarfSendSequenceNumber & mvarfRecvSequenceNumber)
            {
                if (modSIP.ExtractSequenceNumber(ref mvarstrLastResponse, ref mvarfRecvChecksum) != mvarnOldSequenceNumber)


                {
                    // Wait for next message
                    // Debug.Print("SequenceNumber mismatch. Continue waiting ...")
                    goto WaitHandler;
                }
            }

            strResp = modSIP.ExtractBareMessage(mvarstrLastResponse, mvarfRecvSequenceNumber, mvarfRecvChecksum);



            fResponse = modSIP.ParseResponseCheckin(strResp, out rspACSCheckin, fd);


            if (fResponse)
                rspVar = rspACSCheckin;


            if (!fResponse)
            {
                mvarnErrorCode = ERRORInvalidSIPMessage;
                // Debug.Print("Incorrect field in the message")
                // Incorrect field in the message
            }

            RequestServiceRet = fResponse;
            return RequestServiceRet;


            // throw new NotImplementedException();
        }

        private bool RequestServiceACSCheckout(SIPtype.EnumMessageID miSCCheckout, SIPtype.T_SC_Checkout cmdVar, ref SIPtype.T_ACS_Checkout rspVar, bool async)

        {
            bool RequestServiceRet = default;

            bool fCommand;
            var fResponse = default(bool);

            string strCmd = Constants.vbNullString;
            string strResp;

            string fd = mvarFieldDelimiter;

            int nTimeout = mvarRetries;
            int nResend;
            int i;

            nResend = mvarRetries;  // Retry counter for Resend

            SIPtype.T_SC_ItemInformation cmdItemInformation;
            SIPtype.T_SC_Login cmdLogin;
            SIPtype.T_SC_SCStatus cmdSCStatus;
            SIPtype.T_SC_Checkin cmdSCCheckin;
            SIPtype.T_ACS_Checkin cmdACSCheckin;
            SIPtype.T_SC_Checkout cmdSCCheckout;
            SIPtype.T_ACS_Checkout cmdACSCheckout;


            var rspItemInformation = default(SIPtype.T_ACS_ItemInformation);
            var rspLogin = default(SIPtype.T_ACS_Login);
            var rspACSStatus = default(SIPtype.T_ACS_ACSStatus);
            var rspACSCheckin = default(SIPtype.T_ACS_Checkin);
            var rspSCCheckout = default(SIPtype.T_SC_Checkout);
            var rspACSCheckout = default(SIPtype.T_ACS_Checkout);




            cmdSCCheckout = (SIPtype.T_SC_Checkout)cmdVar;
            if (modSIP.CheckSCCheckout(ref cmdSCCheckout))
            {
                strCmd = modSIP.FormatSCCheckout(ref cmdSCCheckout, ref fd);
            }



            if (string.IsNullOrEmpty(strCmd))
            {
                // Debug.Print("Wrong Command")
                mvarnErrorCode = ERRORInvalidArgument;
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            //if (mvarfSendSequenceNumber)
            //{
            strCmd = strCmd + "AY" + PickSequenceNumber().ToString();
            //}

            //if (mvarfSendChecksum)
            //{
            strCmd = strCmd + "AZ";
            strCmd = strCmd + CalculCheckSum(strCmd);
            //}

            strCmd = strCmd + "\r";

            if ((SendCommandMessage(strCmd, true)) == false)
            {
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            nTimeout = nTimeout - 1;

            if (async)
            {
                RequestServiceRet = true;
                return RequestServiceRet;
            }


        WaitHandler:
            ;

            if (WaitIncomingMessage() == modSIP.WAIT_TIMEOUT)
            {
                if (nTimeout > 0)
                {
                    SendLastCommand();
                    nTimeout = nTimeout - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Time out
                    // Debug.Print("Timeout for incoming message")
                    mvarnErrorCode = ERRORResponseTimeout;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (!VerifyCheckSum(mvarstrLastResponse))
            {
                // Resend until counter expires
                if (nResend > 0)
                {
                    Request_ACSResend_Async();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))

            {
                if (nResend > 0)
                {
                    SendLastCommand();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (mvarfSendSequenceNumber & mvarfRecvSequenceNumber)
            {
                if (modSIP.ExtractSequenceNumber(ref mvarstrLastResponse, ref mvarfRecvChecksum) != mvarnOldSequenceNumber)


                {
                    // Wait for next message
                    // Debug.Print("SequenceNumber mismatch. Continue waiting ...")
                    goto WaitHandler;
                }
            }

            strResp = modSIP.ExtractBareMessage(mvarstrLastResponse, mvarfRecvSequenceNumber, mvarfRecvChecksum);



            fResponse = modSIP.ParseResponseCheckout(strResp, out rspACSCheckout, fd);


            if (fResponse)
                rspVar = rspACSCheckout;


            if (!fResponse)
            {
                mvarnErrorCode = ERRORInvalidSIPMessage;
                // Debug.Print("Incorrect field in the message")
                // Incorrect field in the message
            }

            RequestServiceRet = fResponse;
            return RequestServiceRet;


            // throw new NotImplementedException();
        }


        private bool RequestServiceACSITEMINFO(SIPtype.EnumMessageID miSCStatus, SIPtype.T_SC_ItemInformation cmdVar, ref SIPtype.T_ACS_ItemInformation rspVar, bool async)

        {
            bool RequestServiceRet = default;   

            bool fCommand;
            var fResponse = default(bool);

            string strCmd = Constants.vbNullString;
            string strResp;

            string fd = mvarFieldDelimiter;

            int nTimeout = mvarRetries;
            int nResend;
            int i;

            nResend = mvarRetries;  // Retry counter for Resend

            SIPtype.T_SC_ItemInformation cmdItemInformation;
            SIPtype.T_SC_Login cmdLogin;
            SIPtype.T_SC_SCStatus cmdSCStatus;
            SIPtype.T_SC_Checkin cmdSCCheckin;
            SIPtype.T_ACS_Checkin cmdACSCheckin;


            var rspItemInformation = default(SIPtype.T_ACS_ItemInformation);
            var rspLogin = default(SIPtype.T_ACS_Login);
            var rspACSStatus = default(SIPtype.T_ACS_ACSStatus);
            var rspACSCheckin = default(SIPtype.T_ACS_Checkin);




            cmdItemInformation = (SIPtype.T_SC_ItemInformation)cmdVar;
            if (modSIP.CheckSCItemInformation(ref cmdItemInformation))
            {
                strCmd = modSIP.FormatSCItemInformation(ref cmdItemInformation, ref fd);
            }



            if (string.IsNullOrEmpty(strCmd))
            {
                // Debug.Print("Wrong Command")
                mvarnErrorCode = ERRORInvalidArgument;
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            //if (mvarfSendSequenceNumber)
            //{
                strCmd = strCmd + "AY" + PickSequenceNumber().ToString();
            //}

            //if (mvarfSendChecksum)
            //{
                strCmd = strCmd + "AZ";
                strCmd = strCmd + CalculCheckSum(strCmd);
            //}

            strCmd = strCmd + "\r";

            if ((SendCommandMessage(strCmd, true)) == false)
            {
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            nTimeout = nTimeout - 1;

            if (async)
            {
                RequestServiceRet = true;
                return RequestServiceRet;
            }


        WaitHandler:
            ;

            if (WaitIncomingMessage() == modSIP.WAIT_TIMEOUT)
            {
                if (nTimeout > 0)
                {
                    SendLastCommand();
                    nTimeout = nTimeout - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Time out
                    // Debug.Print("Timeout for incoming message")
                    mvarnErrorCode = ERRORResponseTimeout;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (!VerifyCheckSum(mvarstrLastResponse))
            {
                // Resend until counter expires
                if (nResend > 0)
                {
                    Request_ACSResend_Async();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))

            {
                if (nResend > 0)
                {
                    SendLastCommand();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (mvarfSendSequenceNumber & mvarfRecvSequenceNumber)
            {
                if (modSIP.ExtractSequenceNumber(ref mvarstrLastResponse, ref mvarfRecvChecksum) != mvarnOldSequenceNumber)


                {
                    // Wait for next message
                    // Debug.Print("SequenceNumber mismatch. Continue waiting ...")
                    goto WaitHandler;
                }
            }

            strResp = modSIP.ExtractBareMessage(mvarstrLastResponse, mvarfRecvSequenceNumber, mvarfRecvChecksum);



            fResponse = modSIP.ParseResponseItemInformation(strResp, ref rspItemInformation, fd);


            if (fResponse)
                rspVar = rspItemInformation;


            if (!fResponse)
            {
                mvarnErrorCode = ERRORInvalidSIPMessage;
                // Debug.Print("Incorrect field in the message")
                // Incorrect field in the message
            }

            RequestServiceRet = fResponse;
            return RequestServiceRet;


            // throw new NotImplementedException();
        }


        private bool RequestServiceACSPatronStatus(SIPtype.EnumMessageID miPatronStatus, SIPtype.T_SC_PatronStatus cmdVar, ref SIPtype.T_ACS_PatronStatus respVar,bool async)
        {
            bool RequestServiceRet = default;
            bool fResponse = default;

            string strCmd = Constants.vbNullString;
            string strResp;
            string fd = mvarFieldDelimiter;

            int nTimeout = mvarRetries;
            int nResend = mvarRetries;  // Retry counter for Resend

            // Prepare command struct
            SIPtype.T_SC_PatronStatus cmdPatronStatus = cmdVar;
            if (modSIP.CheckSCPatronStatus(ref cmdPatronStatus))
            {
                strCmd = modSIP.FormatSCPatronStatus(ref cmdPatronStatus, ref fd);
            }

            // Validate command
            if (string.IsNullOrEmpty(strCmd))
            {
                mvarnErrorCode = ERRORInvalidArgument;
                return false;
            }

            // Sequence & checksum
            strCmd += "AY" + PickSequenceNumber().ToString();
            strCmd += "AZ" + CalculCheckSum(strCmd);
            strCmd += "\r";

            // Send
            if (!SendCommandMessage(strCmd, true))
                return false;

            nTimeout--;

            if (async)
            {
                return true;
            }

        WaitHandler:
            if (WaitIncomingMessage() == modSIP.WAIT_TIMEOUT)
            {
                if (nTimeout > 0)
                {
                    SendLastCommand();
                    nTimeout--;
                    goto WaitHandler;
                }
                else
                {
                    mvarnErrorCode = ERRORResponseTimeout;
                    return false;
                }
            }

            // Verify checksum on response
            if (!VerifyCheckSum(mvarstrLastResponse))
            {
                if (nResend > 0)
                {
                    Request_ACSResend_Async();
                    nResend--;
                    goto WaitHandler;
                }
                else
                {
                    mvarnErrorCode = ERRORRetryFailed;
                    return false;
                }
            }

            // Check for ACS-resend request
            if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))
            {
                if (nResend > 0)
                {
                    SendLastCommand();
                    nResend--;
                    goto WaitHandler;
                }
                else
                {
                    mvarnErrorCode = ERRORRetryFailed;
                    return false;
                }
            }

            // Sequence-number verification (if enabled)
            if (mvarfSendSequenceNumber & mvarfRecvSequenceNumber)
            {
                if (modSIP.ExtractSequenceNumber(ref mvarstrLastResponse, ref mvarfRecvChecksum)
                    != mvarnOldSequenceNumber)
                {
                    goto WaitHandler;
                }
            }

            // Strip framing
            strResp = modSIP.ExtractBareMessage(
                mvarstrLastResponse,
                mvarfRecvSequenceNumber,
                mvarfRecvChecksum);

            // Parse
            SIPtype.T_ACS_PatronStatus rspPatronStatus = default;
            fResponse = modSIP.ParseResponsePatronStatus(
                strResp,
                ref rspPatronStatus,
                fd);

            if (fResponse)
            {
                respVar = rspPatronStatus;
            }
            else
            {
                mvarnErrorCode = ERRORInvalidSIPMessage;
            }

            RequestServiceRet = fResponse;
            return RequestServiceRet;
        }











        private bool RequestServiceACSLOGIN(SIPtype.EnumMessageID miSCStatus, SIPtype.T_SC_Login cmdVar, ref SIPtype.T_ACS_Login rspVar, bool async)

        {
            bool RequestServiceRet = default;

            bool fCommand;
            var fResponse = default(bool);

            string strCmd = Constants.vbNullString;
            string strResp;

            string fd = mvarFieldDelimiter;

            int nTimeout = mvarRetries;
            int nResend;
            int i;

            nResend = mvarRetries;  // Retry counter for Resend

            SIPtype.T_SC_ItemInformation cmdItemInformation;
            SIPtype.T_SC_Login cmdLogin;
            SIPtype.T_SC_SCStatus cmdSCStatus;

            var rspItemInformation = default(SIPtype.T_ACS_ItemInformation);
            var rspLogin = default(SIPtype.T_ACS_Login);
            var rspACSStatus = default(SIPtype.T_ACS_ACSStatus);




            cmdLogin = (SIPtype.T_SC_Login)cmdVar;
            if (modSIP.CheckSCLogin(ref cmdLogin))
            {
                strCmd = modSIP.FormatSCLogin(ref cmdLogin, ref fd);
            }



            if (string.IsNullOrEmpty(strCmd))
            {
                // Debug.Print("Wrong Command")
                mvarnErrorCode = ERRORInvalidArgument;
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            //if (mvarfSendSequenceNumber)
            //{
                strCmd = strCmd + "AY" + PickSequenceNumber().ToString();
            //}

            //if (mvarfSendChecksum)
            //{
                strCmd = strCmd + "AZ";
                strCmd = strCmd + CalculCheckSum(strCmd);
            //}

            strCmd = strCmd + "\r"; //(char)13;

            if ((SendCommandMessage(strCmd, true)) == false)
            {
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            nTimeout = nTimeout - 1;

            if (async)
            {
                RequestServiceRet = true;
                return RequestServiceRet;
            }


        WaitHandler:
            ;

            if (WaitIncomingMessage() == modSIP.WAIT_TIMEOUT)
            {
                if (nTimeout > 0)
                {
                    SendLastCommand();
                    nTimeout = nTimeout - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Time out
                    // Debug.Print("Timeout for incoming message")
                    mvarnErrorCode = ERRORResponseTimeout;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (!VerifyCheckSum(mvarstrLastResponse))
            {
                // Resend until counter expires
                if (nResend > 0)
                {
                    Request_ACSResend_Async();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))

            {
                if (nResend > 0)
                {
                    SendLastCommand();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (mvarfSendSequenceNumber & mvarfRecvSequenceNumber)
            {
                if (modSIP.ExtractSequenceNumber(ref mvarstrLastResponse, ref mvarfRecvChecksum) != mvarnOldSequenceNumber)


                {
                    // Wait for next message
                    // Debug.Print("SequenceNumber mismatch. Continue waiting ...")
                    goto WaitHandler;
                }
            }

            strResp = modSIP.ExtractBareMessage(mvarstrLastResponse, mvarfRecvSequenceNumber, mvarfRecvChecksum);

            fResponse = modSIP.ParseResponseLogin(strResp, ref rspLogin, fd);


            if (fResponse)
                rspVar = rspLogin;


            if (!fResponse)
            {
                mvarnErrorCode = ERRORInvalidSIPMessage;
                // Debug.Print("Incorrect field in the message")
                // Incorrect field in the message
            }

            RequestServiceRet = fResponse;
            return RequestServiceRet;


            // throw new NotImplementedException();
        }
















        private bool RequestServiceALL(SIPtype.EnumMessageID ServiceType, object cmd , ref object resp , bool Async = false)



        {
            bool RequestServiceRet = default;

            bool fCommand;
            var fResponse = default(bool);

            string strCmd = Constants.vbNullString;
            string strResp;

            string fd = mvarFieldDelimiter;

            int nTimeout = mvarRetries;
            int nResend;
            int i;

            nResend = mvarRetries;  // Retry counter for Resend

            //SIPtype.T_SC_BlockPatron cmdBlockPatron;
            //SIPtype.T_SC_Checkin cmdCheckin;
            //SIPtype.T_SC_Checkout cmdCheckout;
            //SIPtype.T_SC_Hold cmdHold;        
            //SIPtype.T_SC_TaggingInformation cmdTaggingInformation;
            //SIPtype.T_SC_ItemStatusUpdate cmdItemStatusUpdate;
            //SIPtype.T_SC_PatronStatus cmdPatronStatus;
            //SIPtype.T_SC_PatronEnable cmdPatronEnable;
            //SIPtype.T_SC_Renew cmdRenew;
            //SIPtype.T_SC_EndPatronSession cmdEndPatronSession;
            //SIPtype.T_SC_FeePaid cmdFeePaid;
            //SIPtype.T_SC_PatronInformation cmdPatronInformation;
            //SIPtype.T_SC_RenewAll cmdRenewAll;
            SIPtype.T_SC_ItemInformation cmdItemInformation;
            SIPtype.T_SC_Login cmdLogin;
            SIPtype.T_SC_SCStatus cmdSCStatus;

            //var rspCheckin = default(SIPtype.T_ACS_Checkin);
            //var rspCheckout = default(SIPtype.T_ACS_Checkout);
            //var rspHold = default(SIPtype.T_ACS_Hold);          
            //var rspItemStatusUpdate = default(SIPtype.T_ACS_ItemStatusUpdate);
            //var rspPatronStatus = default(SIPtype.T_ACS_PatronStatus);
            //var rspPatronEnable = default(SIPtype.T_ACS_PatronEnable);
            //var rspRenew = default(SIPtype.T_ACS_Renew);
            //var rspEndPatronSession = default(SIPtype.T_ACS_EndPatronSession);
            //var rspFeePaid = default(SIPtype.T_ACS_FeePaid);
            //var rspPatronInformation = default(SIPtype.T_ACS_PatronInformation);
            //var rspRenewAll = default(SIPtype.T_ACS_RenewAll);
            var rspItemInformation = default(SIPtype.T_ACS_ItemInformation);
            var rspLogin = default(SIPtype.T_ACS_Login);
            var rspACSStatus = default(SIPtype.T_ACS_ACSStatus);

            switch (ServiceType)
            {
                case var @case when @case == SIPtype.EnumMessageID.miBlockPatron:
                    {
                        //cmdBlockPatron = cmd;
                        //if (CheckSCBlockPatron(cmdBlockPatron))
                        //{
                        //    strCmd = FormatSCBlockPatron(cmdBlockPatron, fd);
                        //}

                        break;
                    }
                case var case1 when case1 == SIPtype.EnumMessageID.miCheckin:
                    {
                        //cmdCheckin = cmd;
                        //if (CheckSCCheckin(cmdCheckin))
                        //{
                        //    strCmd = FormatSCCheckin(cmdCheckin, fd);
                        //}

                        break;
                    }
                case var case2 when case2 == SIPtype.EnumMessageID.miCheckout:
                    {
                        //cmdCheckout = cmd;
                        //if (CheckSCCheckout(cmdCheckout))
                        //{
                        //    strCmd = FormatSCCheckout(cmdCheckout, fd);
                        //}

                        break;
                    }
                case var case3 when case3 == SIPtype.EnumMessageID.miHold:
                    {
                        //cmdHold = cmd;
                        //if (CheckSCHold(cmdHold))
                        //{
                        //    strCmd = FormatSCHold(cmdHold, fd);
                        //}

                        break;
                    }
                case var case4 when case4 == SIPtype.EnumMessageID.miItemInformation:
                    {
                        cmdItemInformation = (SIPtype.T_SC_ItemInformation)cmd;
                        if (modSIP.CheckSCItemInformation(ref cmdItemInformation))
                        {
                            strCmd = modSIP.FormatSCItemInformation(ref cmdItemInformation, ref fd);
                        }

                        break;
                    }
                case var case5 when case5 == SIPtype.EnumMessageID.miTaggingInformation:
                    {
                        //cmdTaggingInformation = cmd;
                        //if (CheckSCTaggingInformation(cmdTaggingInformation))
                        //{
                        //    strCmd = FormatSCTaggingInformation(cmdTaggingInformation, fd);
                        //}

                        break;
                    }
                case var case6 when case6 == SIPtype.EnumMessageID.miItemStatusUpdate:
                    {
                        //cmdItemStatusUpdate = cmd;
                        //if (CheckSCItemStatusUpdate(cmdItemStatusUpdate))
                        //{
                        //    strCmd = FormatSCItemStatusUpdate(cmdItemStatusUpdate, fd);
                        //}

                        break;
                    }
                case var case7 when case7 == SIPtype.EnumMessageID.miPatronStatus:
                    {
                        //cmdPatronStatus = cmd;
                        //resp = rspPatronStatus;
                        //if (CheckSCPatronStatus(cmdPatronStatus))
                        //{
                        //    strCmd = FormatSCPatronStatus(cmdPatronStatus, fd);
                        //}

                        break;
                    }
                case var case8 when case8 == SIPtype.EnumMessageID.miPatronEnable:
                    {
                        //cmdPatronEnable = cmd;
                        //if (CheckSCPatronEnable(cmdPatronEnable))
                        //{
                        //    strCmd = FormatSCPatronEnable(cmdPatronEnable, fd);
                        //}

                        break;
                    }
                case var case9 when case9 == SIPtype.EnumMessageID.miRenew:
                    {
                        //cmdRenew = cmd;
                        //if (CheckSCRenew(cmdRenew))
                        //{
                        //    strCmd = FormatSCRenew(cmdRenew, fd);
                        //}

                        break;
                    }
                case var case10 when case10 == SIPtype.EnumMessageID.miEndPatronSession:
                    {
                        //cmdEndPatronSession = cmd;
                        //if (CheckSCEndPatronSession(cmdEndPatronSession))
                        //{
                        //    strCmd = FormatSCEndPatronSession(cmdEndPatronSession, fd);
                        //}

                        break;
                    }
                case var case11 when case11 == SIPtype.EnumMessageID.miFeePaid:
                    {
                        //cmdFeePaid = cmd;
                        //if (CheckSCFeePaid(cmdFeePaid))
                        //{
                        //    strCmd = FormatSCFeePaid(cmdFeePaid, fd);
                        //}

                        break;
                    }
                case var case12 when case12 == SIPtype.EnumMessageID.miPatronInformation:
                    {
                        //cmdPatronInformation = cmd;
                        //if (CheckSCPatronInformation(cmdPatronInformation))
                        //{
                        //    strCmd = FormatSCPatronInformation(cmdPatronInformation, fd);
                        //}

                        break;
                    }
                case var case13 when case13 == SIPtype.EnumMessageID.miRenewAll:
                    {
                        //cmdRenewAll = cmd;
                        //if (CheckSCRenewAll(cmdRenewAll))
                        //{
                        //    strCmd = FormatSCRenewAll(cmdRenewAll, fd);
                        //}

                        break;
                    }
                case var case14 when case14 == SIPtype.EnumMessageID.miLogin:
                    {
                        cmdLogin = (SIPtype.T_SC_Login)cmd;
                        if (modSIP.CheckSCLogin(ref cmdLogin))
                        {
                            strCmd = modSIP.FormatSCLogin(ref cmdLogin, ref fd);
                        }

                        break;
                    }
                case var case15 when case15 == SIPtype.EnumMessageID.miSCStatus:
                    {
                        cmdSCStatus = (SIPtype.T_SC_SCStatus)cmd;
                        if (modSIP.CheckSCSCStatus(ref cmdSCStatus))
                        {
                            strCmd = modSIP.FormatSCSCStatus(ref cmdSCStatus, ref fd);
                        }

                        break;
                    }

                default:
                    {
                        break;
                    }
                    // Debug.Print("Service Not supported")
                    // Debug.Assert(0)
            }

            if (string.IsNullOrEmpty(strCmd))
            {
                // Debug.Print("Wrong Command")
                mvarnErrorCode = ERRORInvalidArgument;
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            if (mvarfSendSequenceNumber)
            {
                strCmd = strCmd + "AY" + PickSequenceNumber().ToString();
            }

            if (mvarfSendChecksum)
            {
                strCmd = strCmd + "AZ";
                strCmd = strCmd + CalculCheckSum(strCmd);
            }

            strCmd = strCmd + "\r";

            if ((SendCommandMessage( strCmd, true))==false)
            {
                RequestServiceRet = false;
                return RequestServiceRet;
            }

            nTimeout = nTimeout - 1;

            if (Async)
            {
                RequestServiceRet = true;
                return RequestServiceRet;
            }

        WaitHandler:
            ;

            if (WaitIncomingMessage() == modSIP.WAIT_TIMEOUT)
            {
                if (nTimeout > 0)
                {
                    SendLastCommand();
                    nTimeout = nTimeout - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Time out
                    // Debug.Print("Timeout for incoming message")
                    mvarnErrorCode = ERRORResponseTimeout;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (!VerifyCheckSum(mvarstrLastResponse))
            {
                // Resend until counter expires
                if (nResend > 0)
                {
                    Request_ACSResend_Async();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (CheckResponseSCResend(mvarstrLastResponse, mvarFieldDelimiter))

            {
                if (nResend > 0)
                {
                    SendLastCommand();
                    nResend = nResend - 1;
                    goto WaitHandler;
                }
                else
                {
                    // Resend Retry failed
                    // Debug.Print("Resend counter expires")
                    mvarnErrorCode = ERRORRetryFailed;
                    RequestServiceRet = false;
                    return RequestServiceRet;
                }
            }

            if (mvarfSendSequenceNumber & mvarfRecvSequenceNumber)
            {
                if (modSIP.ExtractSequenceNumber(ref mvarstrLastResponse,ref  mvarfRecvChecksum) != mvarnOldSequenceNumber)


                {
                    // Wait for next message
                    // Debug.Print("SequenceNumber mismatch. Continue waiting ...")
                    goto WaitHandler;
                }
            }

            strResp = modSIP.ExtractBareMessage(mvarstrLastResponse, mvarfRecvSequenceNumber, mvarfRecvChecksum);



            switch (ServiceType)
            {
                //case var case16 when case16 == SIPtype.EnumMessageID.miBlockPatron:
                //    {
                //        //fResponse = ParseResponsePatronStatus(strResp, rspPatronStatus, fd);


                //        //if (fResponse)
                //        //    resp = rspPatronStatus;
                //        //break;
                //    }
                //case var case17 when case17 == SIPtype.EnumMessageID.miCheckin:
                //    {
                //        //fResponse = ParseResponseChekin(strResp, rspCheckin, fd);


                //        //if (fResponse)
                //        //    resp = rspCheckin;
                //        //break;
                //    }
                //case var case18 when case18 == SIPtype.EnumMessageID.miCheckout:
                //    {
                //        fResponse = ParseResponseCheckout(strResp, rspCheckout, fd);


                //        if (fResponse)
                //            resp = rspCheckout;
                //        break;
                //    }
                //case var case19 when case19 == SIPtype.EnumMessageID.miHold:
                //    {
                //        fResponse = ParseResponseHold(strResp, rspHold, fd);


                //        if (fResponse)
                //            resp = rspHold;
                //        break;
                //    }
                case var case20 when case20 == SIPtype.EnumMessageID.miItemInformation:
                    {
                        fResponse = modSIP.ParseResponseItemInformation(strResp, ref rspItemInformation, fd);


                        if (fResponse)
                            resp = rspItemInformation;
                        break;
                    }
                //case var case21 when case21 == SIPtype.EnumMessageID.miItemStatusUpdate:
                //    {
                //        fResponse = ParseResponseItemStatusUpdate(strResp, rspItemStatusUpdate, fd);


                //        if (fResponse)
                //            resp = rspItemStatusUpdate;
                //        break;
                //    }
                //case var case22 when case22 == SIPtype.EnumMessageID.miPatronStatus:
                //    {
                //        fResponse = ParseResponsePatronStatus(strResp, rspPatronStatus, fd);


                //        if (fResponse)
                //            resp = rspPatronStatus;
                //        break;
                //    }
                //case var case23 when case23 == SIPtype.EnumMessageID.miPatronEnable:
                //    {
                //        fResponse = ParseResponsePatronEnable(strResp, rspPatronEnable, fd);


                //        if (fResponse)
                //            resp = rspPatronEnable;
                //        break;
                //    }
                //case var case24 when case24 == SIPtype.EnumMessageID.miRenew:
                //    {
                //        fResponse = ParseResponseRenew(strResp, rspRenew, fd);


                //        if (fResponse)
                //            resp = rspRenew;
                //        break;
                //    }
                //case var case25 when case25 == SIPtype.EnumMessageID.miEndPatronSession:
                //    {
                //        fResponse = ParseResponseEndPatronSession(strResp, rspEndPatronSession, fd);


                //        if (fResponse)
                //            resp = rspEndPatronSession;
                //        break;
                //    }
                //case var case26 when case26 == SIPtype.EnumMessageID.miFeePaid:
                //    {
                //        fResponse = ParseResponseFeePaid(strResp, rspFeePaid, fd);


                //        if (fResponse)
                //            resp = rspFeePaid;
                //        break;
                //    }
                //case var case27 when case27 == SIPtype.EnumMessageID.miPatronInformation:
                //    {
                //        fResponse = ParseResponsePatronInformation(strResp, rspPatronInformation, fd);


                //        if (fResponse)
                //            resp = rspPatronInformation;
                //        break;
                //    }
                //case var case28 when case28 == SIPtype.EnumMessageID.miRenewAll:
                //    {
                //        fResponse = ParseResponseRenewAll(strResp, rspRenewAll, fd);


                //        if (fResponse)
                //            resp = rspRenewAll;
                //        break;
                //    }
                case var case29 when case29 == SIPtype.EnumMessageID.miLogin:
                    {
                        fResponse = modSIP.ParseResponseLogin( strResp, ref rspLogin, fd);


                        if (fResponse)
                            resp = rspLogin;
                        break;
                    }
                case var case30 when case30 == SIPtype.EnumMessageID.miSCStatus:
                    {
                        fResponse = modSIP.ParseResponseACSStatus(strResp, ref rspACSStatus, fd);


                        if (fResponse)
                            resp = rspACSStatus;
                        break;
                    }

                default:
                    {
                        break;
                    }
                    // Debug.Assert(0)
            }

            if (!fResponse)
            {
                mvarnErrorCode = ERRORInvalidSIPMessage;
                // Debug.Print("Incorrect field in the message")
                // Incorrect field in the message
            }

            RequestServiceRet = fResponse;
            return RequestServiceRet;
        }




        private static void OnConnected()
        {
            Console.WriteLine("[Event] Successfully connected to the server.");
        }

        private static void OnDisconnected()
        {
            Console.WriteLine("[Event] Disconnected from the server.");
        }

        private static void OnMessageReceived(string message)
        {
            Console.WriteLine($"[Event] Message from server: {message}");
        }

        private  int PickSequenceNumber()
        {
            int PickSequenceNumberRet = default;
            PickSequenceNumberRet = mvarnSequenceNumber;

            mvarnOldSequenceNumber = mvarnSequenceNumber;

            // Increment by 1 in [0,9]
            if (mvarnSequenceNumber < 9)
            {
                mvarnSequenceNumber = mvarnSequenceNumber + 1;
            }
            else
            {
                mvarnSequenceNumber = 0;
            }

            return PickSequenceNumberRet;
        }

        private static string CalculCheckSum(string sMsg)
        {
            string CalculCheckSumRet = default;
            short iSum;
            short c;
            short i;

            iSum = 0;
            var loopTo = (short)Strings.Len(sMsg);
            for (i = 1; i <= loopTo; i++)
            {
                c = (short)Strings.Asc(Strings.Mid(sMsg, i, 1));
                iSum = (short)(iSum + c);
            }
            short a;
            a = (short)((int)~iSum + 1);

            // CalculCheckSum = Hex((Not iSum) + 1)
            CalculCheckSumRet = Conversion.Hex(a);
            return CalculCheckSumRet;
        }

        private  long WaitIncomingMessage()
        {
            long WaitIncomingMessageRet = default;
            long hEvent;
            int i;
            int j;
            var lWait = default(long);

           



                for (i = 0; i <= 10; i++)
            {
                for (j = 0; j <= 10; j++)
                    // System.Windows.Forms.Application.DoEvents();
                    System.Threading.Thread.Sleep(100); 
                    // lWait = WaitForSingleObject(mvarhEvent, (int)(mvarSTTimeOut / 1000));
                    //if (lWait == WAIT_OBJECT_0)
                    //{
                    //    break;
                    //}

                    if (mvarstrLastResponse != null && mvarstrLastResponse.ToString().Trim().Length > 3)
                    {
                        WaitIncomingMessageRet = lWait;
                        return WaitIncomingMessageRet;
                      //  break;
                    }


            }


            WaitIncomingMessageRet = lWait;
            return WaitIncomingMessageRet;
        }

        private  bool SendLastCommand()
        {
            bool SendLastCommandRet = default;
            SendLastCommandRet = SendCommandMessage(mvarstrLastCommand, false);
            return SendLastCommandRet;
        }


        private bool VerifyCheckSum(string str)
        {
            bool VerifyCheckSumRet = default;
            // Dim iSum As Integer
            // Dim sMsg As String
            // Dim sCheckString As String
            // Dim a As String
            // Dim c As Short
            // Dim i As Integer

            // If Not mvarfRecvChecksum Then
            // VerifyCheckSum = True
            // Exit Function
            // End If

            // If Len(str) < 6 Then
            // VerifyCheckSum = False
            // Exit Function
            // End If

            // sMsg = Mid(str, 1, Len(str) - 5)
            // sCheckString = Mid(str, Len(str) - 5 + 1, 4)

            // iSum = 0
            // For i = 1 To Len(sMsg)
            // c = Asc(Mid(sMsg, i, 1))
            // iSum = iSum + c
            // Next

            // iSum = 0 - iSum
            // a = Hex(iSum).ToString
            // 'c = CInt("&H" & sCheckString)
            // If Right(a, 4) = sCheckString Then
            // VerifyCheckSum = True
            // Else
            // VerifyCheckSum = False
            // End If

            short iSum;
            string sMsg;
            string sCheckString;
            short c;
            int i;

            if (!mvarfRecvChecksum)
            {
                VerifyCheckSumRet = true;
                return VerifyCheckSumRet;
            }

            if (Strings.Len(str) < 6)
            {
                VerifyCheckSumRet = false;
                return VerifyCheckSumRet;
            }

            sMsg = Strings.Mid(str, 1, Strings.Len(str) - 5);
            sCheckString = Strings.Mid(str, Strings.Len(str) - 5 + 1, 4);
            iSum = 0;
            var loopTo = Strings.Len(sMsg);
            for (i = 1; i <= loopTo; i++)
            {
                c = (short)Strings.Asc(Strings.Mid(sMsg, i, 1));
                iSum = (short)(iSum + c);
            }
            try
            {

                c = (short)Math.Round(Conversion.Val("&H" + sCheckString));
                if (iSum + c == 0)
                {
                    VerifyCheckSumRet = true;
                }
                else
                {
                    VerifyCheckSumRet = false;
                }
            }

            catch (Exception ex)
            {
                Interaction.MsgBox(ex.Message);
                VerifyCheckSumRet = false;
            }

            return VerifyCheckSumRet;
        }

        public void Request_ACSResend_Async()
        {
            string strCmd;
            var cmd = default(SIPtype.T_SC_ACSResend);

            strCmd = modSIP.FormatSCACSResend(ref cmd, ref mvarFieldDelimiter);
            strCmd = strCmd + "AY" + mvarnOldSequenceNumber.ToString() + "AZ";
            strCmd = strCmd + CalculCheckSum(strCmd) + '\r';

            SendCommandMessage( strCmd, false);
        }

        public bool CheckResponseSCResend(string msg, string fd)
        {
            bool CheckResponseSCResendRet = default;

            short iCount;

            iCount = 2;
            if (Strings.Len(msg) < iCount)
            {
                CheckResponseSCResendRet = false;
                return CheckResponseSCResendRet;
            }

            CheckResponseSCResendRet = modSIP.CheckField_ACS(Strings.Mid(msg, 1, 2), "Integer", true, 2, default, 96, 96);
            return CheckResponseSCResendRet;
        }


        //public bool Connect(bool Async = false)
        //{
        //    bool ConnectRet = default;
        //    bool ConnectClose = default;
        //    //   TraceTelnet = true;
        //    //if (!Operating) // if clause added for telnet
        //    //{
        //    //    Operating = true;

        //    ConnectClose=Disconnect();
        //      //  LogMessage("Connecting ...", "SOCK");
        //       // mvarSocket.Connect();
        //        bool sipcon=false;
        //        sipcon= sip_connect();

        //        if (Async)
        //        {
        //            ConnectRet = true;
        //            return sipcon;
        //        }

        //        //while (mvarSocket.CtlState == MSWinsockLib.StateConstants.sckConnecting | mvarSocket.CtlState == MSWinsockLib.StateConstants.sckResolvingHost)
        //        //    System.Windows.Forms.Application.DoEvents();
        //        //ConnectRet = mvarSocket.CtlState == MSWinsockLib.StateConstants.sckConnected;
        //    //}

        //    return sipcon;
        //    // Call Disconnect()

        //    // Call LogMessage("Connecting ...", "SOCK")
        //    // mvarSocket.Connect()

        //    // If Async Then
        //    // Connect = True
        //    // Exit Function
        //    // End If
        //    // While mvarSocket.CtlState = MSWinsockLib.StateConstants.sckConnecting Or _
        //    // mvarSocket.CtlState = MSWinsockLib.StateConstants.sckResolvingHost
        //    // System.Windows.Forms.Application.DoEvents()
        //    // End While
        //    // Connect = (mvarSocket.CtlState = MSWinsockLib.StateConstants.sckConnected)
        //}


        public bool Disconnect()
        {
            bool fAction;

            fAction = false;
            Operating = false;

           if (client.Connected==true)

                // if (client.CtlState != MSWinsockLib.StateConstants.sckClosed)
                //{
                //    fAction = true;
                //   // LogMessage("Disconnecting ...", "SOCK");
                //}

                //while (mvarSocket.CtlState != MSWinsockLib.StateConstants.sckClosed)
                //{
                //    mvarSocket.Close();
                //    System.Windows.Forms.Application.DoEvents();
                //}

                //if (fAction)
                //    LogMessage("Disconnected", "SOCK");

                try
                {
                    // cts?.Cancel();
                    stream?.Close();
                    client?.Close();
                    Console.WriteLine("Disconnected from server.");
                    fAction= true;
                    return fAction;

                    // Trigger Disconnected event
                    // Disconnected?.Invoke();
                }
                catch (Exception ex)
                {
                     fAction= false;
                    return fAction;
                    Console.WriteLine($"Error during disconnection: {ex.Message}");
                }
            return fAction;

        }


    }
}