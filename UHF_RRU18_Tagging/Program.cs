


//using Newtonsoft.Json;
//using NLog;
//using System;
//using System.Collections.Concurrent;
//using System.Collections.Generic;
//using System.Configuration;
//using System.IO;
//using System.Linq;
//using System.Net;
//using System.Net.NetworkInformation; // Added for Internet Ping check
//using System.Drawing.Printing;       // Added for Printer check
//using System.Diagnostics;            // Added for Uptime check
//using System.Runtime.InteropServices;
//using System.Text;
//using System.Threading;
//using System.Threading.Tasks;

//namespace UHF_RRU18_Tagging
//{
//    // ── Non-blocking console logger ──────────────────────────────────────────
//    internal static class Log
//    {
//        private static readonly ConcurrentQueue<(string text, ConsoleColor color)> _q = new ConcurrentQueue<(string, ConsoleColor)>();

//        static Log()
//        {
//            var t = new Thread(() =>
//            {
//                while (true)
//                {
//                    while (_q.TryDequeue(out var e))
//                    {
//                        Console.ForegroundColor = e.color;
//                        Console.WriteLine(e.text);
//                        Console.ResetColor();
//                    }
//                    Thread.Sleep(5);
//                }
//            })
//            {
//                IsBackground = true,
//                Name = "ConsoleWriter"
//            };
//            t.Start();
//        }

//        static void Enqueue(string msg, ConsoleColor c) => _q.Enqueue(($"[{DateTime.Now:HH:mm:ss}] {msg}", c));

//        public static void Info(string msg) => Enqueue(msg, ConsoleColor.Cyan);
//        public static void Success(string msg) => Enqueue(msg, ConsoleColor.Green);
//        public static void Warn(string msg) => Enqueue(msg, ConsoleColor.Yellow);
//        public static void Error(string msg) => Enqueue(msg, ConsoleColor.Red);
//        public static void Dim(string msg) => Enqueue(msg, ConsoleColor.DarkGray);
//        public static void Data(string label, string value) => _q.Enqueue(($"    {label,-20}{value}", ConsoleColor.White));
//        public static void Divider(char c = '─', int len = 55) => _q.Enqueue((new string(c, len), ConsoleColor.DarkGray));
//        public static void Section(string title) => _q.Enqueue(($"── {title} {new string('─', Math.Max(0, 52 - title.Length))}", ConsoleColor.White));
//    }

//    internal class RequestWorkItem { public HttpListenerContext Context; }

//    // ── Main program ─────────────────────────────────────────────────────────
//    internal static class Program
//    {

//        // --- ADD THESE WINDOWS API METHODS ---
//        [DllImport("kernel32.dll", SetLastError = true)]
//        static extern IntPtr GetStdHandle(int nStdHandle);

//        [DllImport("kernel32.dll")]
//        static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

//        [DllImport("kernel32.dll")]
//        static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

//        const int STD_INPUT_HANDLE = -10;
//        const uint ENABLE_QUICK_EDIT = 0x0040;
//        const uint ENABLE_MOUSE_INPUT = 0x0010;

//        static void DisableConsoleQuickEdit()
//        {
//            try
//            {
//                IntPtr consoleHandle = GetStdHandle(STD_INPUT_HANDLE);
//                if (GetConsoleMode(consoleHandle, out uint consoleMode))
//                {
//                    // Disable QuickEdit and Mouse input to prevent freezing
//                    consoleMode &= ~ENABLE_QUICK_EDIT;
//                    consoleMode &= ~ENABLE_MOUSE_INPUT;
//                    SetConsoleMode(consoleHandle, consoleMode);
//                }
//            }
//            catch { /* Ignore if not running in a standard Windows Console */ }
//        }
//        // -------------------------------------

//        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");
//        private static readonly Logger hwLogger = LogManager.GetLogger("hwLogger");
//        private static readonly Logger checkinLogger = LogManager.GetLogger("checkinLogger");
//        private static readonly Logger checkoutLogger = LogManager.GetLogger("checkoutLogger");
//        private static readonly Logger renewLogger = LogManager.GetLogger("renewLogger");

//        static readonly HttpListener listener = new HttpListener();
//        static readonly Queue<RequestWorkItem> requestQueue = new Queue<RequestWorkItem>();
//        static readonly object requestQLock = new object();
//        static SIP_Socket sipClient = new SIP_Socket();

//        static bool _sipConnected = false;
//        static readonly object _sipLock = new object();
//        static volatile bool _scanRunning = false;
//        static readonly SemaphoreSlim _sipSemaphore = new SemaphoreSlim(1, 1);

//        public static readonly ConcurrentDictionary<string, (DateTime DueDate, List<InvoiceItem> Items, string PatronName)> PendingInvoices =
//            new ConcurrentDictionary<string, (DateTime, List<InvoiceItem>, string)>(StringComparer.OrdinalIgnoreCase);

//        // ─────────────────────────────────────────────────────────────────────
//        static Dictionary<string, string> BuildEpcLookup1(List<dynamic> tags)
//        {
//            var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
//            foreach (var t in tags)
//            {
//                string bc = t?.Barcode?.ToString();
//                string epc = t?.EpcHex?.ToString();
//                if (!string.IsNullOrWhiteSpace(bc))
//                    lookup[bc] = epc ?? "";
//            }
//            return lookup;
//        }

//        static Dictionary<string, string> BuildEpcLookup(List<dynamic> tags)
//        {
//            var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
//            foreach (var t in tags)
//            {
//                // Safely check for PascalCase (Postman) or camelCase (Kiosk UI)
//                string bc = (t["Barcode"] ?? t["barcode"])?.ToString();
//                string epc = (t["EpcHex"] ?? t["epcHex"] ?? t["epc"])?.ToString();

//                if (!string.IsNullOrWhiteSpace(bc))
//                    lookup[bc] = epc ?? "";
//            }
//            return lookup;
//        }

//        static string ResolveEpc(string barcode, Dictionary<string, string> requestLookup)
//        {
//            if (string.IsNullOrWhiteSpace(barcode)) return "";

//            // 1. Incoming request value
//            if (requestLookup.TryGetValue(barcode, out string reqEpc) && !string.IsNullOrWhiteSpace(reqEpc))
//                return reqEpc;

//            // 2. KioskSession (populated by /readtags)
//            if (KioskSessionManager.SessionBooks.TryGetValue(barcode, out var state) && !string.IsNullOrWhiteSpace(state?.EpcHex))
//                return state.EpcHex;

//            // 3. Nothing found
//            return "";
//        }

//        // ─────────────────────────────────────────────────────────────────────

//        static void Main()
//        {
//            // FIX: Disable console pausing on click!
//            DisableConsoleQuickEdit();
//            Console.Title = "RFID + SIP2 Backend Console";
//            Console.OutputEncoding = Encoding.UTF8;

//            Log.Divider('═');
//            Log.Info("  RFID & SIP2 Service  |  Production Mode");
//            Log.Divider('═');

//            Log.Section("HARDWARE INIT");
//            if (RfidController.OpenCOMPort())
//            {
//                Log.Success("COM port opened successfully.");
//                hwLogger.Info("System Startup: COM Port Opened Successfully.");
//            }
//            else
//            {
//                Log.Error("COM port failed to open. Check connections.");
//                hwLogger.Error("System Startup: COM Port Failed to Open.");
//            }

//            StartApiServer();

//            Log.Section("SIP2 INIT");
//            if (EnsureSipConnection())
//                Log.Success("SIP2 ready.");
//            else
//                Log.Warn("SIP2 not connected at startup — will retry on first request.");

//            Log.Divider();
//            Log.Success("API server listening on  http://localhost:7010/");
//            Log.Dim("Endpoints active and ready for requests.");
//            Log.Divider('═');

//            Thread.Sleep(Timeout.Infinite);
//        }

//        static bool EnsureSipConnection()
//        {
//            lock (_sipLock)
//            {
//                if (_sipConnected)
//                {
//                    Log.Dim("  SIP2 already connected — reusing socket.");
//                    return true;
//                }
//                return ConnectSip();
//            }
//        }

//        static bool ConnectSip()
//        {
//            string server = ConfigurationManager.AppSettings["SIPserver"] ?? "192.168.1.12";
//            string port = ConfigurationManager.AppSettings["SIPserver_Port"] ?? "6001";
//            string user = ConfigurationManager.AppSettings["SIPUserName"] ?? "term1";
//            string pass = ConfigurationManager.AppSettings["SIPpassword"] ?? "Term1234";

//            Log.Dim($"  SIP2 connecting → {server}:{port}  user={user}");
//            try
//            {
//                sipClient = new SIP_Socket();
//                if (!sipClient.sip_connect(server, port, user, pass))
//                {
//                    Log.Error($"  SIP2 CONNECT FAILED  ({server}:{port})");
//                    errorLogger.Error($"ConnectSip: Could not connect to {server}:{port}");
//                    _sipConnected = false;
//                    return false;
//                }

//                SIPtype.T_ACS_Login loginResp = default;
//                bool ok = sipClient.Login(
//                    new SIPtype.T_SC_Login { Header = "93", LoginUserID = user, LoginPassword = pass },
//                    ref loginResp);

//                if (ok)
//                {
//                    Log.Success($"  SIP2 connected & logged in ({server}:{port})");
//                    _sipConnected = true;
//                    return true;
//                }

//                Log.Error("  SIP2 LOGIN FAILED: Credentials rejected or timeout.");
//                errorLogger.Error("ConnectSip: Login rejected by SIP2 Server.");
//                _sipConnected = false;
//                return false;
//            }
//            catch (Exception ex)
//            {
//                Log.Error($"  SIP2 EXCEPTION: {ex.Message}");
//                errorLogger.Error(ex, "ConnectSip fatal exception.");
//                _sipConnected = false;
//                return false;
//            }
//        }

//        static void MarkSipDisconnected()
//        {
//            lock (_sipLock) { _sipConnected = false; }
//        }

//        static void StartRequestWorker()
//        {
//            var ctx = listener.GetContext();
//            Log.Info($"{ctx.Request.HttpMethod,-8} {ctx.Request.Url.AbsolutePath}");

//            new Thread(() =>
//            {
//                try { HandleRequest(ctx); }
//                catch (Exception ex) { errorLogger.Error(ex, "Fatal error handling request."); }
//            })
//            { IsBackground = true }.Start();
//        }

//        static void StartApiServer()
//        {
//            try
//            {
//                listener.Prefixes.Add("http://localhost:7010/");
//                listener.Start();
//                new Thread(() =>
//                {
//                    while (true)
//                    {
//                        try
//                        {
//                            var ctx = listener.GetContext();
//                            Log.Info($"{ctx.Request.HttpMethod,-8} {ctx.Request.Url.AbsolutePath}");
//                            Task.Run(() =>
//                            {
//                                try { HandleRequest(ctx); }
//                                catch (Exception ex) { errorLogger.Error(ex, "Fatal error handling request."); }
//                            });
//                        }
//                        catch (HttpListenerException) { break; }
//                        catch (Exception ex) { errorLogger.Error(ex, "Error accepting HTTP context."); }
//                    }
//                })
//                { IsBackground = true }.Start();
//            }
//            catch (Exception ex)
//            {
//                Log.Error($"Failed to start API Server: {ex.Message}");
//                errorLogger.Fatal(ex, "Failed to start HttpListener.");
//            }
//        }

//        static void HandleRequest(HttpListenerContext context)
//        {
//            var req = context.Request;
//            var resp = context.Response;

//            resp.AddHeader("Access-Control-Allow-Origin", "*");
//            resp.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
//            resp.AddHeader("Access-Control-Allow-Headers", "Content-Type, Accept");

//            if (req.HttpMethod == "OPTIONS")
//            {
//                resp.StatusCode = 200;
//                resp.Close();
//                return;
//            }

//            string path = req.Url.AbsolutePath.ToLower();
//            var sw = System.Diagnostics.Stopwatch.StartNew();

//            try
//            {
//                // ── GET /readtags (SSE + inline SIP2) ───────────────────────
//                if (path == "/readtags")
//                {
//                    if (_scanRunning)
//                    {
//                        Log.Warn("  /readtags rejected — scan already in progress.");
//                        resp.StatusCode = 409;
//                        resp.ContentType = "application/json";
//                        byte[] busyBuf = Encoding.UTF8.GetBytes("{\"Error\":\"Scan already in progress\"}");
//                        resp.ContentLength64 = busyBuf.Length;
//                        resp.OutputStream.Write(busyBuf, 0, busyBuf.Length);
//                        resp.OutputStream.Close();
//                        return;
//                    }
//                    _scanRunning = true;
//                    try
//                    {
//                        resp.ContentType = "text/event-stream";
//                        resp.AddHeader("Cache-Control", "no-cache");
//                        resp.AddHeader("Connection", "keep-alive");

//                        Log.Section("SSE TAG STREAM + INLINE ITEM INFO");
//                        RfidController.StopScan();
//                        Thread.Sleep(300);

//                        EnsureSipConnection();

//                        var tagMap = new ConcurrentDictionary<string, object>();
//                        var sipQueue = new BlockingCollection<(string Barcode, string EpcHex)>();

//                        var sipThread = new Thread(() =>
//                        {
//                            foreach (var item in sipQueue.GetConsumingEnumerable())
//                            {
//                                try
//                                {
//                                    dynamic fakeTag = new Newtonsoft.Json.Linq.JObject();
//                                    fakeTag.Barcode = item.Barcode;
//                                    fakeTag.EpcHex = item.EpcHex;

//                                    ItemInfoItemResult result = ItemInfoService.ProcessSingleTag(fakeTag, sipClient);
//                                    int flag = result.Success ? 0 : 2;
//                                    KioskSessionManager.AddOrUpdateBook(item.Barcode, item.EpcHex, flag);

//                                    tagMap[item.Barcode] = new
//                                    {
//                                        Barcode = item.Barcode,
//                                        EpcHex = item.EpcHex,
//                                        Flag = flag,
//                                        SipReady = true,
//                                        Success = result.Success,
//                                        Title = result.Title ?? "",
//                                        Author = result.Owner ?? "",
//                                        PatronName = result.PatronName ?? "",
//                                        PatronEmail = result.PatronEmail ?? "",
//                                        CirculationStatus = result.CirculationStatus ?? "",
//                                        DueDate = result.DueDate,
//                                        CurrentLocation = result.CurrentLocation ?? "",
//                                        FeeAmount = result.FeeAmount ?? "0.00",
//                                        Error = result.Error ?? ""
//                                    };

//                                    Log.Success($"  [INLINE SIP2] [{item.Barcode}] → {result.Title}");
//                                    if (!result.Success) MarkSipDisconnected();
//                                }
//                                catch (Exception ex)
//                                {
//                                    Log.Error($"  [INLINE SIP2] Failed for {item.Barcode}: {ex.Message}");
//                                    MarkSipDisconnected();
//                                }
//                            }
//                        })
//                        { IsBackground = true, Name = "InlineSipThread" };
//                        sipThread.Start();

//                        var start = DateTime.Now;
//                        int durationSeconds = 10;

//                        while ((DateTime.Now - start).TotalSeconds < durationSeconds)
//                        {
//                            foreach (var epc in RfidController.ReadAllEPCsOnPad(10))
//                            {
//                                string bc = RfidController.ExtractBarcodeFromEpcAscii(RfidController.HexToASCIIClean(epc));
//                                if (string.IsNullOrWhiteSpace(bc)) continue;

//                                if (!KioskSessionManager.SessionBooks.ContainsKey(bc))
//                                {
//                                    Log.Info($"  [SCAN] New tag: {bc} — queuing SIP2 lookup");
//                                    KioskSessionManager.AddOrUpdateBook(bc, epc, 0);

//                                    tagMap[bc] = new
//                                    {
//                                        Barcode = bc,
//                                        EpcHex = epc,
//                                        Flag = 0,
//                                        SipReady = false,
//                                        Success = false,
//                                        Title = "",
//                                        Author = "",
//                                        CirculationStatus = "",
//                                        DueDate = DateTime.MinValue,
//                                        CurrentLocation = "",
//                                        FeeAmount = "0.00",
//                                        Error = ""
//                                    };

//                                    sipQueue.Add((bc, epc));
//                                }
//                            }

//                            int remaining = durationSeconds - (int)(DateTime.Now - start).TotalSeconds;
//                            string payload = JsonConvert.SerializeObject(new
//                            {
//                                Success = true,
//                                Count = tagMap.Count,
//                                Tags = tagMap.Values,
//                                Remaining = Math.Max(0, remaining)
//                            });

//                            byte[] chunk = Encoding.UTF8.GetBytes($"data: {payload}\n\n");
//                            try { resp.OutputStream.Write(chunk, 0, chunk.Length); resp.OutputStream.Flush(); }
//                            catch { break; }

//                            if (remaining <= 0) break;
//                            Thread.Sleep(1000);
//                        }

//                        sipQueue.CompleteAdding();
//                        sipThread.Join(5000);

//                        try
//                        {
//                            string finalPayload = JsonConvert.SerializeObject(new
//                            {
//                                Success = true,
//                                Count = tagMap.Count,
//                                Tags = tagMap.Values,
//                                Remaining = 0
//                            });
//                            byte[] finalChunk = Encoding.UTF8.GetBytes($"data: {finalPayload}\n\n");
//                            resp.OutputStream.Write(finalChunk, 0, finalChunk.Length);
//                            resp.OutputStream.Flush();
//                        }
//                        catch { }

//                        Log.Info($"SSE closed. Unique tags: {tagMap.Count}");
//                        RfidController.StopScan();
//                        resp.Close();
//                    }
//                    finally { _scanRunning = false; }
//                }

//                // ── POST /iteminfo ───────────────────────────────────────────
//                else if (path == "/iteminfo" && req.HttpMethod == "POST")
//                {
//                    Log.Section("ITEM INFO");
//                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());

//                    var tags = new List<dynamic>();
//                    if (json?.tags != null) foreach (var t in json.tags) tags.Add(t);

//                    Log.Info($"  Tags received: {tags.Count}");
//                    RfidController.StopScan();
//                    Thread.Sleep(300);

//                    if (!EnsureSipConnection())
//                    {
//                        Log.Error("  Aborting — SIP2 unavailable.");
//                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
//                        return;
//                    }

//                    var epcLookup = BuildEpcLookup(tags);

//                    var results = new List<ItemInfoItemResult>();
//                    foreach (var tag in tags)
//                    {
//                        ItemInfoItemResult r;
//                        try
//                        {
//                            r = CallSipSafe(() => ItemInfoService.ProcessSingleTag(tag, sipClient));
//                        }
//                        catch (Exception ex)
//                        {
//                            MarkSipDisconnected();
//                            r = new ItemInfoItemResult
//                            {
//                                Barcode = tag?.Barcode?.ToString() ?? "?",
//                                Success = false,
//                                Error = "SIP2 socket error: " + ex.Message
//                            };
//                        }
//                        results.Add(r);
//                    }

//                    sw.Stop();
//                    Log.Dim($"  Elapsed: {sw.ElapsedMilliseconds} ms  ({tags.Count} tag(s))");

//                    var finalResult = new ItemInfoBatchResult
//                    {
//                        TotalProcessed = tags.Count,
//                        Results = results
//                    };

//                    LogSipResults(finalResult, "ITEM INFO");

//                    var kioskResults = finalResult.Results.Select((ItemInfoItemResult r) =>
//                    {
//                        string epc = ResolveEpc(r.Barcode, epcLookup);
//                        int flag = r.Success ? 0 : 2;
//                        KioskSessionManager.AddOrUpdateBook(r.Barcode, epc, flag);

//                        return new
//                        {
//                            Barcode = r.Barcode,
//                            EpcHex = epc,
//                            Flag = flag,
//                            Status = r.Status,
//                            Success = r.Success,
//                            Error = r.Error,
//                            MessageType = r.MessageType,
//                            Title = r.Title,
//                            Owner = r.Owner,
//                            PatronName = r.PatronName,
//                            PatronEmail = r.PatronEmail,
//                            CirculationStatus = r.CirculationStatus,
//                            DueDate = r.DueDate,
//                            RecallDate = r.RecallDate,
//                            HoldPickupDate = r.HoldPickupDate,
//                            PermanentLocation = r.PermanentLocation,
//                            CurrentLocation = r.CurrentLocation,
//                            MediaType = r.MediaType,
//                            FeeType = r.FeeType,
//                            FeeAmount = r.FeeAmount,
//                            CurrencyType = r.CurrencyType,
//                            HoldQueueLength = r.HoldQueueLength,
//                            ScreenMessage = r.ScreenMessage
//                        };
//                    }).ToList();

//                    WriteJson(resp, new { TotalProcessed = finalResult.TotalProcessed, Results = kioskResults });
//                    RfidController.StopScan();
//                }

//                // ── POST /checkin ────────────────────────────────────────────
//                else if (path == "/checkin" && req.HttpMethod == "POST")
//                {
//                    Log.Section("CHECKIN");
//                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());

//                    string pid = (string)json?.patronId ?? "";
//                    string patronName = (string)json?.patronName ?? "";
//                    List<dynamic> tags = DeduplicateTags(json);

//                    Log.Info($"  Unique tags: {tags.Count}");
//                    RfidController.StopScan();
//                    Thread.Sleep(300);

//                    if (!EnsureSipConnection())
//                    {
//                        Log.Error("  Aborting — SIP2 unavailable.");
//                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
//                    }
//                    else
//                    {
//                        var epcLookup = BuildEpcLookup(tags);

//                        CheckInBatchResult result = CallSipSafe(() => CheckInService.ProcessCheckIn(pid, patronName, tags, sipClient));

//                        LogSipResults(result, "CHECKIN");
//                        checkinLogger.Info($"Checkin complete. Processed: {result.TotalProcessed}, Success: {result.TotalSuccess}");

//                        var kioskResults = result.Results.Select((CheckInItemResult r) =>
//                        {
//                            string epc = ResolveEpc(r.Barcode, epcLookup);
//                            int flag = r.Success ? 1 : 2;
//                            KioskSessionManager.AddOrUpdateBook(r.Barcode, epc, flag);

//                            return new
//                            {
//                                Barcode = r.Barcode,
//                                EpcHex = epc,
//                                Flag = flag,
//                                Success = r.Success,
//                                RfidRewriteSuccess = r.RfidRewriteSuccess,
//                                Title = r.Title,
//                                ScreenMessage = r.ScreenMessage
//                            };
//                        }).ToList();

//                        WriteJson(resp, new
//                        {
//                            TotalProcessed = result.TotalProcessed,
//                            TotalSuccess = result.TotalSuccess,
//                            TotalFailed = result.TotalFailed,
//                            PatronEmail = result.PatronEmail,
//                            Results = kioskResults,
//                            ReceiptText = result.ReceiptText
//                        });
//                    }
//                    RfidController.StopScan();
//                }

//                // ── POST /checkout ───────────────────────────────────────────
//                else if (path == "/checkout" && req.HttpMethod == "POST")
//                {
//                    Log.Section("CHECKOUT");
//                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());

//                    string pid = (string)json?.patronId;
//                    string patronName = (string)json?.patronName ?? "";
//                    List<dynamic> tags = DeduplicateTags(json);

//                    Log.Info($"  Patron: {pid ?? "(none)"}  Unique tags: {tags.Count}");
//                    RfidController.StopScan();
//                    Thread.Sleep(300);

//                    if (!EnsureSipConnection())
//                    {
//                        Log.Error("  Aborting — SIP2 unavailable.");
//                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
//                    }
//                    else
//                    {
//                        var epcLookup = BuildEpcLookup(tags);
//                        CheckOutBatchResult result = CallSipSafe(() => CheckOutService.ProcessCheckOut(pid, patronName, tags, sipClient));

//                        LogSipResults(result, "CHECKOUT");
//                        checkoutLogger.Info($"Checkout complete. Patron: {pid}. Processed: {result.TotalProcessed}, Success: {result.TotalSuccess}");

//                        var kioskResults = result.Results.Select((CheckOutItemResult r) =>
//                        {
//                            string epc = ResolveEpc(r.Barcode, epcLookup);
//                            int flag = (r.Success || r.SipApproved) ? 1 : 2;
//                            KioskSessionManager.AddOrUpdateBook(r.Barcode, epc, flag);

//                            return new
//                            {
//                                Barcode = r.Barcode,
//                                EpcHex = epc,
//                                Flag = flag,
//                                Success = r.Success,
//                                SipApproved = r.SipApproved,
//                                RfidRewriteSuccess = r.RfidRewriteSuccess,
//                                Title = r.Title,
//                                ScreenMessage = r.ScreenMessage,
//                                ErrorCode = r.ErrorCode,
//                                TechnicalDetail = r.TechnicalDetail,
//                                DueDate = r.DueDate
//                            };
//                        }).ToList();

//                        WriteJson(resp, new
//                        {
//                            TotalProcessed = result.TotalProcessed,
//                            TotalSuccess = result.TotalSuccess,
//                            TotalFailed = result.TotalFailed,
//                            Results = kioskResults,
//                            ReceiptText = result.ReceiptText
//                        });
//                    }
//                    RfidController.StopScan();
//                }

//                // ── POST /renew ──────────────────────────────────────────────
//                else if (path == "/renew" && req.HttpMethod == "POST")
//                {
//                    Log.Section("RENEW");
//                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());

//                    string pid = (string)json?.patronId;
//                    string patronName = (string)json?.patronName ?? "";
//                    List<dynamic> tags = DeduplicateTags(json);

//                    Log.Info($"  Patron: {pid ?? "(none)"}  Unique tags: {tags.Count}");
//                    RfidController.StopScan();
//                    Thread.Sleep(300);

//                    if (!EnsureSipConnection())
//                    {
//                        Log.Error("  Aborting — SIP2 unavailable.");
//                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
//                    }
//                    else
//                    {
//                        var epcLookup = BuildEpcLookup(tags);

//                        RenewBatchResult result = CallSipSafe(() => RenewService.ProcessRenew(pid, patronName, tags, sipClient));
//                        LogSipResults(result, "RENEW");
//                        renewLogger.Info($"Renew complete. Patron: {pid}. Processed: {result.TotalProcessed}, Success: {result.TotalSuccess}");

//                        var kioskResults = result.Results.Select((RenewItemResult r) =>
//                        {
//                            string epc = ResolveEpc(r.Barcode, epcLookup);
//                            int flag = r.Success ? 1 : 2;
//                            KioskSessionManager.AddOrUpdateBook(r.Barcode, epc, flag);

//                            return new
//                            {
//                                Barcode = r.Barcode,
//                                EpcHex = epc,
//                                Flag = flag,
//                                Success = r.Success,
//                                Title = r.Title,
//                                ScreenMessage = r.ScreenMessage,
//                                DueDate = r.DueDate
//                            };
//                        }).ToList();

//                        WriteJson(resp, new
//                        {
//                            TotalProcessed = result.TotalProcessed,
//                            TotalSuccess = result.TotalSuccess,
//                            TotalFailed = result.TotalFailed,
//                            Results = kioskResults,
//                            ReceiptText = result.ReceiptText
//                        });
//                    }
//                    sw.Stop();
//                    Log.Dim($"  Elapsed: {sw.ElapsedMilliseconds} ms");
//                    RfidController.StopScan();
//                }

//                // ── POST /patroninfo ─────────────────────────────────────────
//                else if (path == "/patroninfo" && req.HttpMethod == "POST")
//                {
//                    Log.Section("PATRON INFO");
//                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());
//                    string pid = (string)json?.patronId;
//                    Log.Info($"  Patron ID : {pid ?? "(none)"}");

//                    if (!EnsureSipConnection())
//                    {
//                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
//                    }
//                    else
//                    {
//                        object result = CallSipSafe(() => PatronInfoService.ProcessPatronInfo(pid, sipClient));

//                        dynamic dynResult = result;
//                        if (dynResult.Success == true && dynResult.Valid == true)
//                        {
//                            KioskSessionManager.ClearSession();
//                            KioskSessionManager.SetPatron(pid);
//                            Log.Success("  [KIOSK] Session initialized for patron.");
//                        }

//                        WriteJson(resp, result);
//                    }
//                }
//                else if (path == "/health" && req.HttpMethod == "GET")
//                {
//                    // 1. Check RFID Reader
//                    bool readerOk = RfidController.ComOpen;

//                    // 2. Check SIP2 Connection
//                    bool sipOk = false;
//                    lock (_sipLock) { sipOk = _sipConnected; }

//                    // 3. Check Internet Connectivity (for emails)
//                    bool internetOk = false;
//                    try
//                    {
//                        using (var ping = new System.Net.NetworkInformation.Ping())
//                        {
//                            var reply = ping.Send("8.8.8.8", 1000); // Google DNS, 1 sec timeout
//                            internetOk = reply != null && reply.Status == System.Net.NetworkInformation.IPStatus.Success;
//                        }
//                    }
//                    catch { }

//                    // 4. Check Printer Status
//                    bool printerOk = false;
//                    string defaultPrinter = "None";
//                    try
//                    {
//                        var printerSettings = new System.Drawing.Printing.PrinterSettings();
//                        printerOk = printerSettings.IsValid; // Checks if default printer exists and is accessible
//                        defaultPrinter = printerSettings.PrinterName;
//                    }
//                    catch { }

//                    // 5. Check Webcam Status
//                    bool webcamOk = false;
//                    string cameraName = "None";
//                    try
//                    {
//                        // Requires reference to System.Management
//                        using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE PNPClass = 'Image' OR PNPClass = 'Camera'"))
//                        {
//                            foreach (var device in searcher.Get())
//                            {
//                                webcamOk = true;
//                                cameraName = device["Caption"]?.ToString() ?? "Unknown Camera";
//                                break; // We just need to confirm at least one camera is connected
//                            }
//                        }
//                    }
//                    catch { }

//                    // 6. System Resources (Disk Space for Photos)
//                    long freeSpaceMB = 0;
//                    try
//                    {
//                        string photoPath = ConfigurationManager.AppSettings["PhotoStoragePath"] ?? AppDomain.CurrentDomain.BaseDirectory;
//                        string driveLetter = Path.GetPathRoot(photoPath);
//                        if (!string.IsNullOrEmpty(driveLetter))
//                        {
//                            DriveInfo dInfo = new DriveInfo(driveLetter);
//                            if (dInfo.IsReady) freeSpaceMB = dInfo.AvailableFreeSpace / (1024 * 1024);
//                        }
//                    }
//                    catch { }

//                    // Determine overall system health (now includes webcamOk)
//                    bool isHealthy = readerOk && sipOk && internetOk && printerOk && webcamOk;

//                    var healthData = new
//                    {
//                        Status = isHealthy ? "Healthy" : "Degraded",
//                        RFID_Reader = new
//                        {
//                            Connected = readerOk,
//                            Port = ConfigurationManager.AppSettings["Reader_COM_Port"] ?? "Unknown"
//                        },
//                        SIP_Connection = new
//                        {
//                            Connected = sipOk,
//                            Server = ConfigurationManager.AppSettings["SIPserver"] ?? "Unknown",
//                            Port = ConfigurationManager.AppSettings["SIPserver_Port"] ?? "Unknown"
//                        },
//                        Internet = new
//                        {
//                            Connected = internetOk,
//                            Description = internetOk ? "Online (Email functionality ready)" : "Offline (Emails will fail)"
//                        },
//                        Printer = new
//                        {
//                            Ready = printerOk,
//                            DefaultPrinter = defaultPrinter
//                        },
//                        Webcam = new
//                        {
//                            Connected = webcamOk,
//                            DeviceName = cameraName
//                        },
//                        System = new
//                        {
//                            Uptime = (DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).ToString(@"dd\.hh\:mm\:ss"),
//                            StorageFreeMB = freeSpaceMB
//                        },
//                        Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
//                    };

//                    try
//                    {
//                        byte[] buf = Encoding.UTF8.GetBytes(Newtonsoft.Json.JsonConvert.SerializeObject(healthData, Newtonsoft.Json.Formatting.Indented));
//                        resp.StatusCode = isHealthy ? 200 : 503;
//                        resp.ContentType = "application/json";
//                        resp.ContentLength64 = buf.Length;
//                        resp.OutputStream.Write(buf, 0, buf.Length);
//                    }
//                    catch (Exception ex)
//                    {
//                        errorLogger.Error(ex, "Failed to write health check response.");
//                    }
//                    finally
//                    {
//                        try { resp.OutputStream.Close(); } catch { }
//                    }
//                }
//                // ── POST /email ──────────────────────────────────────────────
//                else if (path == "/email" && req.HttpMethod == "POST")
//                {
//                    Log.Section("EMAIL RECEIPT");
//                    try
//                    {
//                        dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());
//                        string emailAddress = (string)json?.email;
//                        string text = (string)json?.text;
//                        string transactionType = (string)json?.type ?? "Transaction";

//                        if (string.IsNullOrWhiteSpace(emailAddress))
//                        {
//                            WriteJson(resp, new { Success = false, Error = "No email address found." });
//                            return;
//                        }
//                        try { var addr = new System.Net.Mail.MailAddress(emailAddress); }
//                        catch { WriteJson(resp, new { Success = false, Error = "Invalid email format." }); return; }

//                        EmailService.SendReceiptEmail(emailAddress, $"Your Library {transactionType} Receipt", text);
//                        Log.Success($"  Email sent → {emailAddress}");
//                        WriteJson(resp, new { Success = true, Message = "Email sent successfully!" });
//                    }
//                    catch (Exception ex)
//                    {
//                        Log.Error($"  Email failed: {ex.Message}");
//                        errorLogger.Error(ex, "API /email failed.");
//                        WriteJson(resp, new { Success = false, Error = "Failed to send email: " + ex.Message });
//                    }
//                }

//                // ── POST /sendinvoice ────────────────────────────────────────
//                else if (path == "/sendinvoice" && req.HttpMethod == "POST")
//                {
//                    Log.Section("SEND EMAIL INVOICE (AUTOMATIC)");
//                    try
//                    {
//                        string patronId = KioskSessionManager.CurrentPatronId;

//                        if (string.IsNullOrWhiteSpace(patronId))
//                        {
//                            WriteJson(resp, new { Success = true, Message = "Skipped Email: No active session." });
//                            return;
//                        }

//                        // 🚨 HOW WE HANDLE "NOTHING ISSUED":
//                        // If the buffer is empty because all items failed, safely skip!
//                        if (!PendingInvoices.TryGetValue(patronId, out var savedData) || savedData.Items == null || savedData.Items.Count == 0)
//                        {
//                            WriteJson(resp, new { Success = true, Message = "Skipped Email: No successful items to send." });
//                            return;
//                        }

//                        string patronEmail = "";
//                        decimal totalPatronFines = 0;

//                        dynamic pInfo = CallSipSafe(() => PatronInfoService.ProcessPatronInfo(patronId, sipClient));
//                        if (pInfo != null && pInfo.Success == true)
//                        {
//                            patronEmail = pInfo.Email?.ToString() ?? "";
//                            decimal.TryParse(pInfo.FineAmount?.ToString(), out totalPatronFines);
//                        }

//                        if (string.IsNullOrWhiteSpace(patronEmail))
//                        {
//                            WriteJson(resp, new { Success = false, Error = "No email address found on file." });
//                            return;
//                        }

//                        var invoiceReq = new InvoiceEmailRequest
//                        {
//                            Action = "SEND_EMAIL_INVOICE",
//                            TransactionId = "TXN-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
//                            PatronId = patronId,
//                            PatronName = savedData.PatronName,
//                            PatronEmail = patronEmail,
//                            TotalItems = savedData.Items.Count,
//                            TotalValue = totalPatronFines,
//                            DueDate = savedData.DueDate,
//                            Items = savedData.Items
//                        };

//                        EmailService.SendInvoiceEmail(invoiceReq);
//                        Log.Success($"  Invoice sent automatically to → {patronEmail}");

//                        WriteJson(resp, new { Success = true, Message = "Invoice sent automatically!" });
//                    }
//                    catch (Exception ex)
//                    {
//                        Log.Error($"  /sendinvoice failed: {ex.Message}");
//                        WriteJson(resp, new { Success = false, Error = ex.Message });
//                    }
//                }

//                // ── POST /qrcode ─────────────────────────────────────────────
//                else if (path == "/qrcode" && req.HttpMethod == "POST")
//                {
//                    Log.Section("GENERATE QR CODE (AUTOMATIC)");
//                    try
//                    {
//                        string patronId = KioskSessionManager.CurrentPatronId;

//                        if (string.IsNullOrWhiteSpace(patronId))
//                        {
//                            WriteJson(resp, new { Success = true, Message = "Skipped QR: No active session." });
//                            return;
//                        }

//                        // 🚨 HOW WE HANDLE "NOTHING ISSUED":
//                        // If the buffer is empty because all items failed, safely skip!
//                        if (!PendingInvoices.TryGetValue(patronId, out var savedData) || savedData.Items == null || savedData.Items.Count == 0)
//                        {
//                            WriteJson(resp, new { Success = true, Message = "Skipped QR: No successful items to generate." });
//                            return;
//                        }

//                        decimal totalPatronFines = 0;
//                        try
//                        {
//                            dynamic pInfo = CallSipSafe(() => PatronInfoService.ProcessPatronInfo(patronId, sipClient));
//                            if (pInfo != null && pInfo.Success == true && pInfo.FineAmount != null)
//                                decimal.TryParse(pInfo.FineAmount.ToString(), out totalPatronFines);
//                        }
//                        catch { }

//                        string txnType = "Transaction";
//                        string firstStatus = savedData.Items[0].Status?.ToUpper() ?? "";
//                        if (firstStatus == "VALID") txnType = "Check Out";
//                        else if (firstStatus == "RETURNED") txnType = "Check In";
//                        else if (firstStatus == "RENEWED") txnType = "Renew";

//                        var sb = new System.Text.StringBuilder();
//                        sb.AppendLine($"{txnType} Receipt");
//                        sb.AppendLine("City Library");
//                        sb.AppendLine();
//                        sb.AppendLine(DateTime.Now.ToString("dddd, MMMM dd, yyyy"));
//                        sb.AppendLine(DateTime.Now.ToString("h:mm:ss tt"));
//                        sb.AppendLine();
//                        sb.AppendLine($"Patron: {savedData.PatronName}");
//                        sb.AppendLine($"Fines Balance: ₹{totalPatronFines:N2}");
//                        sb.AppendLine();

//                        foreach (var item in savedData.Items)
//                        {
//                            sb.AppendLine($"Item: {item.Epc}");
//                            sb.AppendLine($"Title: {item.Title}");
//                            if (firstStatus == "RETURNED")
//                            {
//                                sb.AppendLine($"Processed: {item.DueDate}");
//                            }
//                            else
//                            {
//                                sb.AppendLine($"Issued: {item.IssueDate}");
//                                sb.AppendLine($"Due: {item.DueDate}");
//                            }
//                            sb.AppendLine();
//                        }
//                        sb.AppendLine($"Total items: {savedData.Items.Count}");

//                        string base64Image = HardwareServices.GenerateQrBase64(sb.ToString());
//                        Log.Success("  QR generated automatically from session data.");
//                        WriteJson(resp, new { Success = true, QrBase64 = base64Image });
//                    }
//                    catch (Exception ex)
//                    {
//                        Log.Error($"  QR failed: {ex.Message}");
//                        errorLogger.Error(ex, "API /qrcode failed.");
//                        WriteJson(resp, new { Success = false, Error = ex.Message });
//                    }
//                }

//                // ── POST /print ──────────────────────────────────────────────
//                else if (path == "/print" && req.HttpMethod == "POST")
//                {
//                    Log.Section("PHYSICAL PRINT (AUTOMATIC)");
//                    try
//                    {
//                        string patronId = KioskSessionManager.CurrentPatronId;

//                        if (string.IsNullOrWhiteSpace(patronId))
//                        {
//                            WriteJson(resp, new { Success = true, Message = "Skipped Print: No active session." });
//                            return;
//                        }

//                        // 🚨 HOW WE HANDLE "NOTHING ISSUED":
//                        // If the buffer is empty because all items failed, safely skip!
//                        if (!PendingInvoices.TryGetValue(patronId, out var savedData) || savedData.Items == null || savedData.Items.Count == 0)
//                        {
//                            WriteJson(resp, new { Success = true, Message = "Skipped Print: No successful items to print." });
//                            return;
//                        }

//                        decimal totalPatronFines = 0;
//                        try
//                        {
//                            dynamic pInfo = CallSipSafe(() => PatronInfoService.ProcessPatronInfo(patronId, sipClient));
//                            if (pInfo != null && pInfo.Success == true && pInfo.FineAmount != null)
//                                decimal.TryParse(pInfo.FineAmount.ToString(), out totalPatronFines);
//                        }
//                        catch { }

//                        string txnType = "Transaction";
//                        string firstStatus = savedData.Items[0].Status?.ToUpper() ?? "";
//                        if (firstStatus == "VALID") txnType = "Check Out";
//                        else if (firstStatus == "RETURNED") txnType = "Check In";
//                        else if (firstStatus == "RENEWED") txnType = "Renew";

//                        var sb = new System.Text.StringBuilder();
//                        sb.AppendLine($"{txnType} Receipt");
//                        sb.AppendLine("City Library");
//                        sb.AppendLine();
//                        sb.AppendLine(DateTime.Now.ToString("dddd, MMMM dd, yyyy"));
//                        sb.AppendLine(DateTime.Now.ToString("h:mm:ss tt"));
//                        sb.AppendLine();
//                        sb.AppendLine($"Patron: {savedData.PatronName}");
//                        sb.AppendLine($"Fines Balance: ₹{totalPatronFines:N2}");
//                        sb.AppendLine();

//                        foreach (var item in savedData.Items)
//                        {
//                            sb.AppendLine($"Item: {item.Epc}");
//                            sb.AppendLine($"Title: {item.Title}");
//                            if (firstStatus == "RETURNED")
//                            {
//                                sb.AppendLine($"Processed: {item.DueDate}");
//                            }
//                            else
//                            {
//                                sb.AppendLine($"Issued: {item.IssueDate}");
//                                sb.AppendLine($"Due: {item.DueDate}");
//                            }
//                            sb.AppendLine();
//                        }
//                        sb.AppendLine($"Total items: {savedData.Items.Count}");

//                        HardwareServices.PrintReceipt(sb.ToString());
//                        Log.Success("  Receipt built and sent to printer automatically.");
//                        WriteJson(resp, new { Success = true, Message = "Printed successfully" });
//                    }
//                    catch (Exception ex)
//                    {
//                        Log.Error($"  Print failed: {ex.Message}");
//                        errorLogger.Error(ex, "API /print failed.");
//                        WriteJson(resp, new { Success = false, Error = "Ensure printer is connected. " + ex.Message });
//                    }
//                }


//                // ── POST /savephoto ──────────────────────────────────────────
//                else if (path == "/savephoto" && req.HttpMethod == "POST")
//                {
//                    Log.Section("SAVE PATRON PHOTO");
//                    try
//                    {
//                        dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());
//                        string photoData = (string)json?.photoData;

//                        if (string.IsNullOrWhiteSpace(photoData))
//                        {
//                            WriteJson(resp, new { Success = false, Error = "Missing photo data from frontend." });
//                            return;
//                        }

//                        // 1. Grab the active Patron ID from the backend's memory
//                        string patronId = KioskSessionManager.CurrentPatronId;

//                        // Fallback to recent invoice if session just cleared
//                        if (string.IsNullOrWhiteSpace(patronId) && PendingInvoices.Count > 0)
//                        {
//                            patronId = PendingInvoices.Keys.First();
//                        }

//                        // Fallback to anonymous if completely unknown
//                        if (string.IsNullOrWhiteSpace(patronId) || patronId == "ANONYMOUS_PATRON")
//                        {
//                            patronId = "ANONYMOUS_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
//                        }

//                        // 2. Automatically determine the transaction type AND grab the barcodes
//                        string txnType = "Session";
//                        string filePrefix = patronId; // Default to just the Patron ID

//                        if (PendingInvoices.TryGetValue(patronId, out var savedData) && savedData.Items != null && savedData.Items.Count > 0)
//                        {
//                            // Get the transaction type
//                            string firstStatus = savedData.Items[0].Status?.ToUpper() ?? "";
//                            if (firstStatus == "VALID") txnType = "Checkout";
//                            else if (firstStatus == "RETURNED") txnType = "Checkin";
//                            else if (firstStatus == "RENEWED") txnType = "Renew";

//                            // Extract all successful barcodes and join them with underscores
//                            var barcodes = savedData.Items
//                                .Select(i => i.Epc)
//                                .Where(b => !string.IsNullOrWhiteSpace(b))
//                                .ToList();

//                            if (barcodes.Count > 0)
//                            {
//                                string joinedBarcodes = string.Join("_", barcodes);
//                                // Format: dk006_9040_9050
//                                filePrefix = $"{patronId}_{joinedBarcodes}";
//                            }
//                        }

//                        // Prevent Windows file path length crashes if a patron checks out 50 books at once
//                        if (filePrefix.Length > 150)
//                        {
//                            filePrefix = filePrefix.Substring(0, 150);
//                        }

//                        // 3. Save the photo using the dynamic folder structure and the new barcode filename
//                        string savedPath = ImageService.SavePatronPhoto(filePrefix, txnType, photoData);

//                        Log.Success($"  Photo saved → {savedPath}");
//                        WriteJson(resp, new { Success = true, Message = "Photo saved.", FilePath = savedPath });
//                    }
//                    catch (Exception ex)
//                    {
//                        Log.Error($"  /savephoto failed: {ex.Message}");
//                        errorLogger.Error(ex, "API /savephoto failed.");
//                        WriteJson(resp, new { Success = false, Error = "File System Error: " + ex.Message });
//                    }
//                }


//                // ── POST /clear ──────────────────────────────────────────────
//                else if (path == "/clear" && req.HttpMethod == "POST")
//                {
//                    Log.Section("CLEAR / BUFFER RESET");
//                    try
//                    {
//                        RfidController.StopScan();
//                        Thread.Sleep(500);

//                        KioskSessionManager.ClearSession();
//                        PendingInvoices.Clear();
//                        Log.Info("  [KIOSK] Session and Books fully cleared.");

//                        try { sipClient = new SIP_Socket(); _sipConnected = false; Log.Success("  SIP2 reset."); }
//                        catch (Exception e) { Log.Warn($"  SIP2 reset warn: {e.Message}"); }

//                        try
//                        {
//                            RfidController.CloseCOMPort();
//                            Thread.Sleep(300);
//                            RfidController.OpenCOMPort();
//                            Log.Success("  COM port recycled.");
//                        }
//                        catch (Exception e) { Log.Warn($"  COM port warn: {e.Message}"); }

//                        Thread.Sleep(200);
//                        RfidController.StopScan();
//                        Log.Success("  System reset complete.");
//                        WriteJson(resp, new { Status = 1, Success = true, Message = "Buffer and Session cleared. RFID + SIP2 reset." });
//                    }
//                    catch (Exception ex)
//                    {
//                        Log.Error($"  CLEAR FAILED: {ex.Message}");
//                        errorLogger.Error(ex, "API /clear failed.");
//                        WriteJson(resp, new { Status = 0, Success = false, Error = "CLEAR ERROR: " + ex.Message });
//                    }
//                }

//                // ── POST /stop ───────────────────────────────────────────────
//                else if (path == "/stop" && req.HttpMethod == "POST")
//                {
//                    Log.Section("STOP RFID SCAN");
//                    try
//                    {
//                        RfidController.StopScan();
//                        Log.Success("  RFID scanning stopped.");
//                        WriteJson(resp, new { Status = 1, Success = true, Message = "RFID Scanning Stopped" });
//                    }
//                    catch (Exception ex)
//                    {
//                        Log.Error($"  Stop failed: {ex.Message}");
//                        errorLogger.Error(ex, "API /stop failed.");
//                        WriteJson(resp, new { Status = 0, Success = false, Error = "STOP ERROR: " + ex.Message });
//                    }
//                }

//                // ── Unknown ──────────────────────────────────────────────────
//                else
//                {
//                    Log.Warn($"  Unknown endpoint: {req.HttpMethod} {path}");
//                    WriteJson(resp, new { Success = false, Error = "Unknown API endpoint" });
//                }
//            }
//            catch (Exception ex)
//            {
//                Log.Error($"  UNHANDLED EXCEPTION: {ex.Message}");
//                errorLogger.Fatal(ex, $"Unhandled exception in HandleRequest: {path}");
//                WriteJson(resp, new { Success = false, Error = "Internal Server Error", Details = ex.Message });
//            }
//        }

//        // ── Helpers ──────────────────────────────────────────────────────────

//        static T CallSipSafe<T>(Func<T> sipCall)
//        {
//            _sipSemaphore.Wait();
//            try { return sipCall(); }
//            finally { _sipSemaphore.Release(); }
//        }

//        static List<dynamic> DeduplicateTags1(dynamic json)
//        {
//            var tags = new List<dynamic>();
//            var seen = new HashSet<string>();
//            if (json?.tags == null) return tags;
//            foreach (var t in json.tags)
//            {
//                string bc = t.Barcode?.ToString();
//                if (!string.IsNullOrWhiteSpace(bc) && seen.Add(bc)) tags.Add(t);
//            }
//            return tags;
//        }

//        static List<dynamic> DeduplicateTags(dynamic json)
//        {
//            var tags = new List<dynamic>();
//            var seen = new HashSet<string>();
//            if (json?.tags == null) return tags;

//            foreach (var t in json.tags)
//            {
//                // Safely check for PascalCase (Postman) or camelCase (Kiosk UI)
//                string bc = (t["Barcode"] ?? t["barcode"])?.ToString();
//                if (!string.IsNullOrWhiteSpace(bc) && seen.Add(bc))
//                    tags.Add(t);
//            }
//            return tags;
//        }

//        static void LogSipResults(dynamic result, string label)
//        {
//            try
//            {
//                var raw = JsonConvert.SerializeObject(result);
//                dynamic p = JsonConvert.DeserializeObject(raw);
//                if (p?.Results == null) { Log.Warn($"  [{label}] No Results array."); return; }

//                int ok = 0, fail = 0;
//                foreach (var r in p.Results)
//                {
//                    bool success = (bool)(r.Success ?? false);
//                    string bc = (string)(r.Barcode ?? "?");
//                    string title = (string)(r.Title ?? r.ItemTitle ?? "Unknown");
//                    string msg = (string)(r.ScreenMessage ?? r.Reason ?? "");

//                    if (success) { ok++; Log.Success($"  ✓  [{bc}]  {title}"); }
//                    else
//                    {
//                        fail++; Log.Error($"  ✕  [{bc}]  {title}");
//                        if (!string.IsNullOrWhiteSpace(msg)) Log.Error($"     REASON: {msg}");
//                    }
//                }
//                if (ok > 0) Log.Success($"  [{label}] {ok} succeeded.");
//                if (fail > 0) Log.Error($"  [{label}] {fail} failed.");
//            }
//            catch (Exception ex) { Log.Warn($"  Could not parse SIP results: {ex.Message}"); }
//        }

//        static void WriteJson(HttpListenerResponse resp, object obj)
//        {
//            try
//            {
//                byte[] buf = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(obj, Formatting.Indented));
//                resp.StatusCode = 200;
//                resp.ContentType = "application/json";
//                resp.ContentLength64 = buf.Length;
//                resp.OutputStream.Write(buf, 0, buf.Length);
//            }
//            catch (Exception ex) { errorLogger.Error(ex, "Failed to write JSON response."); }
//            finally { try { resp.OutputStream.Close(); } catch { } }
//        }
//    }
//}


using Newtonsoft.Json;
using NLog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Drawing.Printing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace UHF_RRU18_Tagging
{
    // ── Non-blocking console logger ──────────────────────────────────────────
    internal static class Log
    {
        private static readonly ConcurrentQueue<(string text, ConsoleColor color)> _q = new ConcurrentQueue<(string, ConsoleColor)>();

        static Log()
        {
            var t = new Thread(() =>
            {
                while (true)
                {
                    while (_q.TryDequeue(out var e))
                    {
                        Console.ForegroundColor = e.color;
                        Console.WriteLine(e.text);
                        Console.ResetColor();
                    }
                    Thread.Sleep(5);
                }
            })
            {
                IsBackground = true,
                Name = "ConsoleWriter"
            };
            t.Start();
        }

        static void Enqueue(string msg, ConsoleColor c) => _q.Enqueue(($"[{DateTime.Now:HH:mm:ss}] {msg}", c));

        public static void Info(string msg) => Enqueue(msg, ConsoleColor.Cyan);
        public static void Success(string msg) => Enqueue(msg, ConsoleColor.Green);
        public static void Warn(string msg) => Enqueue(msg, ConsoleColor.Yellow);
        public static void Error(string msg) => Enqueue(msg, ConsoleColor.Red);
        public static void Dim(string msg) => Enqueue(msg, ConsoleColor.DarkGray);
        public static void Data(string label, string value) => _q.Enqueue(($"    {label,-20}{value}", ConsoleColor.White));
        public static void Divider(char c = '─', int len = 55) => _q.Enqueue((new string(c, len), ConsoleColor.DarkGray));
        public static void Section(string title) => _q.Enqueue(($"── {title} {new string('─', Math.Max(0, 52 - title.Length))}", ConsoleColor.White));
    }

    internal class RequestWorkItem { public HttpListenerContext Context; }

    // ── Main program ─────────────────────────────────────────────────────────
    internal static class Program
    {

        // --- ADD THESE WINDOWS API METHODS ---
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll")]
        static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

        [DllImport("kernel32.dll")]
        static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

        const int STD_INPUT_HANDLE = -10;
        const uint ENABLE_QUICK_EDIT = 0x0040;
        const uint ENABLE_MOUSE_INPUT = 0x0010;

        static void DisableConsoleQuickEdit()
        {
            try
            {
                IntPtr consoleHandle = GetStdHandle(STD_INPUT_HANDLE);
                if (GetConsoleMode(consoleHandle, out uint consoleMode))
                {
                    // Disable QuickEdit and Mouse input to prevent freezing
                    consoleMode &= ~ENABLE_QUICK_EDIT;
                    consoleMode &= ~ENABLE_MOUSE_INPUT;
                    SetConsoleMode(consoleHandle, consoleMode);
                }
            }
            catch { /* Ignore if not running in a standard Windows Console */ }
        }
        // -------------------------------------

        private static readonly Logger errorLogger = LogManager.GetLogger("errorLogger");
        private static readonly Logger hwLogger = LogManager.GetLogger("hwLogger");
        private static readonly Logger checkinLogger = LogManager.GetLogger("checkinLogger");
        private static readonly Logger checkoutLogger = LogManager.GetLogger("checkoutLogger");
        private static readonly Logger renewLogger = LogManager.GetLogger("renewLogger");

        static readonly HttpListener listener = new HttpListener();
        static readonly Queue<RequestWorkItem> requestQueue = new Queue<RequestWorkItem>();
        static readonly object requestQLock = new object();
        static SIP_Socket sipClient = new SIP_Socket();

        static bool _sipConnected = false;
        static readonly object _sipLock = new object();
        static volatile bool _scanRunning = false;
        static readonly SemaphoreSlim _sipSemaphore = new SemaphoreSlim(1, 1);

        public static readonly ConcurrentDictionary<string, (DateTime DueDate, List<InvoiceItem> Items, string PatronName)> PendingInvoices =
            new ConcurrentDictionary<string, (DateTime, List<InvoiceItem>, string)>(StringComparer.OrdinalIgnoreCase);

        // ── CACHED HEALTH DATA ───────────────────────────────────────────────
        private static object _healthDataLock = new object();
        private static object _latestHealthData = null;
        private static bool _isHealthyOverall = false;

        // ── HEALTH GATE FLAGS ────────────────────────────────────────────────
        static volatile bool _transactionInProgress = false;
        static volatile bool _healthPushOverride = false;

        // ─────────────────────────────────────────────────────────────────────
        static Dictionary<string, string> BuildEpcLookup1(List<dynamic> tags)
        {
            var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in tags)
            {
                string bc = t?.Barcode?.ToString();
                string epc = t?.EpcHex?.ToString();
                if (!string.IsNullOrWhiteSpace(bc))
                    lookup[bc] = epc ?? "";
            }
            return lookup;
        }

        static Dictionary<string, string> BuildEpcLookup(List<dynamic> tags)
        {
            var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in tags)
            {
                // Safely check for PascalCase (Postman) or camelCase (Kiosk UI)
                string bc = (t["Barcode"] ?? t["barcode"])?.ToString();
                string epc = (t["EpcHex"] ?? t["epcHex"] ?? t["epc"])?.ToString();

                if (!string.IsNullOrWhiteSpace(bc))
                    lookup[bc] = epc ?? "";
            }
            return lookup;
        }

        static string ResolveEpc(string barcode, Dictionary<string, string> requestLookup)
        {
            if (string.IsNullOrWhiteSpace(barcode)) return "";

            // 1. Incoming request value
            if (requestLookup.TryGetValue(barcode, out string reqEpc) && !string.IsNullOrWhiteSpace(reqEpc))
                return reqEpc;

            // 2. KioskSession (populated by /readtags)
            if (KioskSessionManager.SessionBooks.TryGetValue(barcode, out var state) && !string.IsNullOrWhiteSpace(state?.EpcHex))
                return state.EpcHex;

            // 3. Nothing found
            return "";
        }

        // ─────────────────────────────────────────────────────────────────────

        static void Main()
        {
            DisableConsoleQuickEdit();
            Console.Title = "RFID + SIP2 Backend Console";
            Console.OutputEncoding = Encoding.UTF8;

            Log.Divider('═');
            Log.Info("  RFID & SIP2 Service  |  Production Mode");
            Log.Divider('═');

            Log.Section("HARDWARE INIT");
            if (RfidController.OpenCOMPort())
            {
                Log.Success("COM port opened successfully.");
                hwLogger.Info("System Startup: COM Port Opened Successfully.");
            }
            else
            {
                Log.Error("COM port failed to open. Check connections.");
                hwLogger.Error("System Startup: COM Port Failed to Open.");
            }

            StartApiServer();
            StartHardwareMonitor();

            // ── SIP2 FIRST ───────────────────────────────────────────────────────
            Log.Section("SIP2 INIT");
            if (EnsureSipConnection())
            {
                Log.Success("SIP2 ready.");
                StartHealthMonitor();
            }
            else
                Log.Warn("SIP2 not connected at startup — will retry on first request.");

            // ── HEALTH MONITOR AFTER SIP ─────────────────────────────────────────
            // StartHealthMonitor() calls PerformHealthCheck() immediately,
            // so _latestHealthData is populated before any request hits /health
            StartHealthMonitor();
            // ─────────────────────────────────────────────────────────────────────

            Log.Divider();
            Log.Success("API server listening on  http://localhost:7010/");
            Log.Dim("Endpoints active and ready for requests.");
            Log.Divider('═');

            Thread.Sleep(Timeout.Infinite);
        }
        // ── 🚨 NEW: HARDWARE WATCHDOG THREAD 🚨 ──────────────────────────────
        static void StartHardwareMonitor()
        {
            new Thread(() =>
            {
                bool wasConnected = RfidController.ComOpen;
                while (true)
                {
                    Thread.Sleep(3000); // Check hardware health every 3 seconds
                    try
                    {
                        bool isConnected = RfidController.ComOpen;

                        // State Change: Connected -> Disconnected
                        if (wasConnected && !isConnected)
                        {
                            Log.Error("  [HARDWARE WATCHDOG] RFID Reader disconnected! Attempting to recover...");
                            hwLogger.Warn("Hardware Monitor: RFID Reader dropped/unplugged.");
                            wasConnected = false;
                        }

                        // If it is currently disconnected, constantly try to revive it
                        if (!isConnected)
                        {
                            try { RfidController.CloseCOMPort(); } catch { } // Ensure it's fully closed before reopening

                            if (RfidController.OpenCOMPort())
                            {
                                Log.Success("  [HARDWARE WATCHDOG] RFID Reader reconnected successfully.");
                                hwLogger.Info("Hardware Monitor: RFID Reader recovered.");
                                wasConnected = true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        hwLogger.Error(ex, "Hardware Monitor encountered an error.");
                    }
                }
            })
            { IsBackground = true, Name = "HardwareMonitorThread" }.Start();
        }
        // ─────────────────────────────────────────────────────────────────────

        static bool EnsureSipConnection()
        {
            lock (_sipLock)
            {
                if (_sipConnected)
                {
                    Log.Dim("  SIP2 already connected — reusing socket.");
                    return true;
                }
                return ConnectSip();
            }
        }

        static bool ConnectSip()
        {
            string server = ConfigurationManager.AppSettings["SIPserver"] ?? "192.168.1.12";
            string port = ConfigurationManager.AppSettings["SIPserver_Port"] ?? "6001";
            string user = ConfigurationManager.AppSettings["SIPUserName"] ?? "term1";
            string pass = ConfigurationManager.AppSettings["SIPpassword"] ?? "Term1234";

            Log.Dim($"  SIP2 connecting → {server}:{port}  user={user}");
            try
            {
                sipClient = new SIP_Socket();
                if (!sipClient.sip_connect(server, port, user, pass))
                {
                    Log.Error($"  SIP2 CONNECT FAILED  ({server}:{port})");
                    errorLogger.Error($"ConnectSip: Could not connect to {server}:{port}");
                    _sipConnected = false;
                    return false;
                }

                SIPtype.T_ACS_Login loginResp = default;
                bool ok = sipClient.Login(
                    new SIPtype.T_SC_Login { Header = "93", LoginUserID = user, LoginPassword = pass },
                    ref loginResp);

                if (ok)
                {
                    Log.Success($"  SIP2 connected & logged in ({server}:{port})");
                    _sipConnected = true;
                    return true;
                }

                Log.Error("  SIP2 LOGIN FAILED: Credentials rejected or timeout.");
                errorLogger.Error("ConnectSip: Login rejected by SIP2 Server.");
                _sipConnected = false;
                return false;
            }
            catch (Exception ex)
            {
                Log.Error($"  SIP2 EXCEPTION: {ex.Message}");
                errorLogger.Error(ex, "ConnectSip fatal exception.");
                _sipConnected = false;
                return false;
            }
        }

        static void MarkSipDisconnected()
        {
            lock (_sipLock) { _sipConnected = false; }
        }

        static void StartRequestWorker()
        {
            var ctx = listener.GetContext();
            Log.Info($"{ctx.Request.HttpMethod,-8} {ctx.Request.Url.AbsolutePath}");

            new Thread(() =>
            {
                try { HandleRequest(ctx); }
                catch (Exception ex) { errorLogger.Error(ex, "Fatal error handling request."); }
            })
            { IsBackground = true }.Start();
        }

        static void StartApiServer()
        {
            try
            {
                listener.Prefixes.Add("http://localhost:7010/");
                listener.Start();
                new Thread(() =>
                {
                    while (true)
                    {
                        try
                        {
                            var ctx = listener.GetContext();
                            Log.Info($"{ctx.Request.HttpMethod,-8} {ctx.Request.Url.AbsolutePath}");
                            Task.Run(() =>
                            {
                                try { HandleRequest(ctx); }
                                catch (Exception ex) { errorLogger.Error(ex, "Fatal error handling request."); }
                            });
                        }
                        catch (HttpListenerException) { break; }
                        catch (Exception ex) { errorLogger.Error(ex, "Error accepting HTTP context."); }
                    }
                })
                { IsBackground = true }.Start();
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to start API Server: {ex.Message}");
                errorLogger.Fatal(ex, "Failed to start HttpListener.");
            }
        }

        static void HandleRequest(HttpListenerContext context)
        {
            var req = context.Request;
            var resp = context.Response;

            resp.AddHeader("Access-Control-Allow-Origin", "*");
            resp.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            resp.AddHeader("Access-Control-Allow-Headers", "Content-Type, Accept");

            if (req.HttpMethod == "OPTIONS")
            {
                resp.StatusCode = 200;
                resp.Close();
                return;
            }

            string path = req.Url.AbsolutePath.ToLower();
            var sw = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                // ── GET /readtags (SSE + inline SIP2) ───────────────────────
                if (path == "/readtags")
                {
                    if (_scanRunning)
                    {
                        Log.Warn("  /readtags rejected — scan already in progress.");
                        resp.StatusCode = 409;
                        resp.ContentType = "application/json";
                        byte[] busyBuf = Encoding.UTF8.GetBytes("{\"Error\":\"Scan already in progress\"}");
                        resp.ContentLength64 = busyBuf.Length;
                        resp.OutputStream.Write(busyBuf, 0, busyBuf.Length);
                        resp.OutputStream.Close();
                        return;
                    }

                    // Fail fast if hardware watchdog says reader is down
                    if (!RfidController.ComOpen)
                    {
                        Log.Warn("  /readtags rejected — RFID reader is disconnected.");
                        resp.StatusCode = 503;
                        resp.ContentType = "application/json";
                        byte[] hwBuf = Encoding.UTF8.GetBytes("{\"Error\":\"RFID Reader is disconnected. Please check USB connection.\"}");
                        resp.ContentLength64 = hwBuf.Length;
                        resp.OutputStream.Write(hwBuf, 0, hwBuf.Length);
                        resp.OutputStream.Close();
                        return;
                    }

                    _scanRunning = true;
                    try
                    {
                        resp.ContentType = "text/event-stream";
                        resp.AddHeader("Cache-Control", "no-cache");
                        resp.AddHeader("Connection", "keep-alive");

                        Log.Section("SSE TAG STREAM + INLINE ITEM INFO");
                        RfidController.StopScan();
                        Thread.Sleep(300);

                        EnsureSipConnection();

                        var tagMap = new ConcurrentDictionary<string, object>();
                        var sipQueue = new BlockingCollection<(string Barcode, string EpcHex)>();

                        var sipThread = new Thread(() =>
                        {
                            foreach (var item in sipQueue.GetConsumingEnumerable())
                            {
                                try
                                {
                                    dynamic fakeTag = new Newtonsoft.Json.Linq.JObject();
                                    fakeTag.Barcode = item.Barcode;
                                    fakeTag.EpcHex = item.EpcHex;

                                    ItemInfoItemResult result = ItemInfoService.ProcessSingleTag(fakeTag, sipClient);
                                    int flag = result.Success ? 0 : 2;
                                    KioskSessionManager.AddOrUpdateBook(item.Barcode, item.EpcHex, flag);

                                    tagMap[item.Barcode] = new
                                    {
                                        Barcode = item.Barcode,
                                        EpcHex = item.EpcHex,
                                        Flag = flag,
                                        SipReady = true,
                                        Success = result.Success,
                                        Title = result.Title ?? "",
                                        Author = result.Owner ?? "",
                                        PatronName = result.PatronName ?? "",
                                        PatronEmail = result.PatronEmail ?? "",
                                        CirculationStatus = result.CirculationStatus ?? "",
                                        DueDate = result.DueDate,
                                        CurrentLocation = result.CurrentLocation ?? "",
                                        FeeAmount = result.FeeAmount ?? "0.00",
                                        Error = result.Error ?? ""
                                    };

                                    Log.Success($"  [INLINE SIP2] [{item.Barcode}] → {result.Title}");
                                    if (!result.Success) MarkSipDisconnected();
                                }
                                catch (Exception ex)
                                {
                                    Log.Error($"  [INLINE SIP2] Failed for {item.Barcode}: {ex.Message}");
                                    MarkSipDisconnected();
                                }
                            }
                        })
                        { IsBackground = true, Name = "InlineSipThread" };
                        sipThread.Start();

                        var start = DateTime.Now;
                        int durationSeconds = 10;

                        while ((DateTime.Now - start).TotalSeconds < durationSeconds)
                        {
                            // If hardware drops MID-SCAN, break out gracefully
                            if (!RfidController.ComOpen) break;

                            foreach (var epc in RfidController.ReadAllEPCsOnPad(10))
                            {
                                string bc = RfidController.ExtractBarcodeFromEpcAscii(RfidController.HexToASCIIClean(epc));
                                if (string.IsNullOrWhiteSpace(bc)) continue;

                                if (!KioskSessionManager.SessionBooks.ContainsKey(bc))
                                {
                                    Log.Info($"  [SCAN] New tag: {bc} — queuing SIP2 lookup");
                                    KioskSessionManager.AddOrUpdateBook(bc, epc, 0);

                                    tagMap[bc] = new
                                    {
                                        Barcode = bc,
                                        EpcHex = epc,
                                        Flag = 0,
                                        SipReady = false,
                                        Success = false,
                                        Title = "",
                                        Author = "",
                                        CirculationStatus = "",
                                        DueDate = DateTime.MinValue,
                                        CurrentLocation = "",
                                        FeeAmount = "0.00",
                                        Error = ""
                                    };

                                    sipQueue.Add((bc, epc));
                                }
                            }

                            int remaining = durationSeconds - (int)(DateTime.Now - start).TotalSeconds;
                            string payload = JsonConvert.SerializeObject(new
                            {
                                Success = true,
                                Count = tagMap.Count,
                                Tags = tagMap.Values,
                                Remaining = Math.Max(0, remaining)
                            });

                            byte[] chunk = Encoding.UTF8.GetBytes($"data: {payload}\n\n");
                            try { resp.OutputStream.Write(chunk, 0, chunk.Length); resp.OutputStream.Flush(); }
                            catch { break; }

                            if (remaining <= 0) break;
                            Thread.Sleep(1000);
                        }

                        sipQueue.CompleteAdding();
                        sipThread.Join(5000);

                        try
                        {
                            string finalPayload = JsonConvert.SerializeObject(new
                            {
                                Success = true,
                                Count = tagMap.Count,
                                Tags = tagMap.Values,
                                Remaining = 0
                            });
                            byte[] finalChunk = Encoding.UTF8.GetBytes($"data: {finalPayload}\n\n");
                            resp.OutputStream.Write(finalChunk, 0, finalChunk.Length);
                            resp.OutputStream.Flush();
                        }
                        catch { }

                        Log.Info($"SSE closed. Unique tags: {tagMap.Count}");
                        RfidController.StopScan();
                        resp.Close();
                    }
                    finally { _scanRunning = false; }
                }

                // ── POST /iteminfo ───────────────────────────────────────────
                else if (path == "/iteminfo" && req.HttpMethod == "POST")
                {
                    Log.Section("ITEM INFO");
                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());

                    var tags = new List<dynamic>();
                    if (json?.tags != null) foreach (var t in json.tags) tags.Add(t);

                    Log.Info($"  Tags received: {tags.Count}");
                    RfidController.StopScan();
                    Thread.Sleep(300);

                    if (!EnsureSipConnection())
                    {
                        Log.Error("  Aborting — SIP2 unavailable.");
                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
                        return;
                    }

                    var epcLookup = BuildEpcLookup(tags);

                    var results = new List<ItemInfoItemResult>();
                    foreach (var tag in tags)
                    {
                        ItemInfoItemResult r;
                        try
                        {
                            r = CallSipSafe(() => ItemInfoService.ProcessSingleTag(tag, sipClient));
                        }
                        catch (Exception ex)
                        {
                            MarkSipDisconnected();
                            r = new ItemInfoItemResult
                            {
                                Barcode = tag?.Barcode?.ToString() ?? "?",
                                Success = false,
                                Error = "SIP2 socket error: " + ex.Message
                            };
                        }
                        results.Add(r);
                    }

                    sw.Stop();
                    Log.Dim($"  Elapsed: {sw.ElapsedMilliseconds} ms  ({tags.Count} tag(s))");

                    var finalResult = new ItemInfoBatchResult
                    {
                        TotalProcessed = tags.Count,
                        Results = results
                    };

                    LogSipResults(finalResult, "ITEM INFO");

                    var kioskResults = finalResult.Results.Select((ItemInfoItemResult r) =>
                    {
                        string epc = ResolveEpc(r.Barcode, epcLookup);
                        int flag = r.Success ? 0 : 2;
                        KioskSessionManager.AddOrUpdateBook(r.Barcode, epc, flag);

                        return new
                        {
                            Barcode = r.Barcode,
                            EpcHex = epc,
                            Flag = flag,
                            Status = r.Status,
                            Success = r.Success,
                            Error = r.Error,
                            MessageType = r.MessageType,
                            Title = r.Title,
                            Owner = r.Owner,
                            PatronName = r.PatronName,
                            PatronEmail = r.PatronEmail,
                            CirculationStatus = r.CirculationStatus,
                            DueDate = r.DueDate,
                            RecallDate = r.RecallDate,
                            HoldPickupDate = r.HoldPickupDate,
                            PermanentLocation = r.PermanentLocation,
                            CurrentLocation = r.CurrentLocation,
                            MediaType = r.MediaType,
                            FeeType = r.FeeType,
                            FeeAmount = r.FeeAmount,
                            CurrencyType = r.CurrencyType,
                            HoldQueueLength = r.HoldQueueLength,
                            ScreenMessage = r.ScreenMessage
                        };
                    }).ToList();

                    WriteJson(resp, new { TotalProcessed = finalResult.TotalProcessed, Results = kioskResults });
                    RfidController.StopScan();
                }

                // ── POST /checkin ────────────────────────────────────────────
                else if (path == "/checkin" && req.HttpMethod == "POST")
                {
                    Log.Section("CHECKIN");
                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());

                    string pid = (string)json?.patronId ?? "";
                    string patronName = (string)json?.patronName ?? "";
                    List<dynamic> tags = DeduplicateTags(json);

                    Log.Info($"  Unique tags: {tags.Count}");
                    RfidController.StopScan();
                    Thread.Sleep(300);

                    if (!EnsureSipConnection())
                    {
                        Log.Error("  Aborting — SIP2 unavailable.");
                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
                    }
                    else
                    {
                        var epcLookup = BuildEpcLookup(tags);

                        CheckInBatchResult result = CallSipSafe(() => CheckInService.ProcessCheckIn(pid, patronName, tags, sipClient));

                        LogSipResults(result, "CHECKIN");
                        checkinLogger.Info($"Checkin complete. Processed: {result.TotalProcessed}, Success: {result.TotalSuccess}");

                        var kioskResults = result.Results.Select((CheckInItemResult r) =>
                        {
                            string epc = ResolveEpc(r.Barcode, epcLookup);
                            int flag = r.Success ? 1 : 2;
                            KioskSessionManager.AddOrUpdateBook(r.Barcode, epc, flag);

                            return new
                            {
                                Barcode = r.Barcode,
                                EpcHex = epc,
                                Flag = flag,
                                Success = r.Success,
                                RfidRewriteSuccess = r.RfidRewriteSuccess,
                                Title = r.Title,
                                ScreenMessage = r.ScreenMessage
                            };
                        }).ToList();

                        WriteJson(resp, new
                        {
                            TotalProcessed = result.TotalProcessed,
                            TotalSuccess = result.TotalSuccess,
                            TotalFailed = result.TotalFailed,
                            PatronEmail = result.PatronEmail,
                            Results = kioskResults,
                            ReceiptText = result.ReceiptText
                        });
                    }
                    RfidController.StopScan();
                }

                // ── POST /checkout ───────────────────────────────────────────
                else if (path == "/checkout" && req.HttpMethod == "POST")
                {
                    Log.Section("CHECKOUT");
                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());

                    string pid = (string)json?.patronId;
                    string patronName = (string)json?.patronName ?? "";
                    List<dynamic> tags = DeduplicateTags(json);

                    Log.Info($"  Patron: {pid ?? "(none)"}  Unique tags: {tags.Count}");
                    RfidController.StopScan();
                    Thread.Sleep(300);

                    if (!EnsureSipConnection())
                    {
                        Log.Error("  Aborting — SIP2 unavailable.");
                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
                    }
                    else
                    {
                        var epcLookup = BuildEpcLookup(tags);
                        CheckOutBatchResult result = CallSipSafe(() => CheckOutService.ProcessCheckOut(pid, patronName, tags, sipClient));

                        LogSipResults(result, "CHECKOUT");
                        checkoutLogger.Info($"Checkout complete. Patron: {pid}. Processed: {result.TotalProcessed}, Success: {result.TotalSuccess}");

                        var kioskResults = result.Results.Select((CheckOutItemResult r) =>
                        {
                            string epc = ResolveEpc(r.Barcode, epcLookup);
                            int flag = (r.Success || r.SipApproved) ? 1 : 2;
                            KioskSessionManager.AddOrUpdateBook(r.Barcode, epc, flag);

                            return new
                            {
                                Barcode = r.Barcode,
                                EpcHex = epc,
                                Flag = flag,
                                Success = r.Success,
                                SipApproved = r.SipApproved,
                                RfidRewriteSuccess = r.RfidRewriteSuccess,
                                Title = r.Title,
                                ScreenMessage = r.ScreenMessage,
                                ErrorCode = r.ErrorCode,
                                TechnicalDetail = r.TechnicalDetail,
                                DueDate = r.DueDate
                            };
                        }).ToList();

                        WriteJson(resp, new
                        {
                            TotalProcessed = result.TotalProcessed,
                            TotalSuccess = result.TotalSuccess,
                            TotalFailed = result.TotalFailed,
                            Results = kioskResults,
                            ReceiptText = result.ReceiptText
                        });
                    }
                    RfidController.StopScan();
                }

                // ── POST /renew ──────────────────────────────────────────────
                else if (path == "/renew" && req.HttpMethod == "POST")
                {
                    Log.Section("RENEW");
                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());

                    string pid = (string)json?.patronId;
                    string patronName = (string)json?.patronName ?? "";
                    List<dynamic> tags = DeduplicateTags(json);

                    Log.Info($"  Patron: {pid ?? "(none)"}  Unique tags: {tags.Count}");
                    RfidController.StopScan();
                    Thread.Sleep(300);

                    if (!EnsureSipConnection())
                    {
                        Log.Error("  Aborting — SIP2 unavailable.");
                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
                    }
                    else
                    {
                        var epcLookup = BuildEpcLookup(tags);

                        RenewBatchResult result = CallSipSafe(() => RenewService.ProcessRenew(pid, patronName, tags, sipClient));
                        LogSipResults(result, "RENEW");
                        renewLogger.Info($"Renew complete. Patron: {pid}. Processed: {result.TotalProcessed}, Success: {result.TotalSuccess}");

                        var kioskResults = result.Results.Select((RenewItemResult r) =>
                        {
                            string epc = ResolveEpc(r.Barcode, epcLookup);
                            int flag = r.Success ? 1 : 2;
                            KioskSessionManager.AddOrUpdateBook(r.Barcode, epc, flag);

                            return new
                            {
                                Barcode = r.Barcode,
                                EpcHex = epc,
                                Flag = flag,
                                Success = r.Success,
                                Title = r.Title,
                                ScreenMessage = r.ScreenMessage,
                                DueDate = r.DueDate
                            };
                        }).ToList();

                        WriteJson(resp, new
                        {
                            TotalProcessed = result.TotalProcessed,
                            TotalSuccess = result.TotalSuccess,
                            TotalFailed = result.TotalFailed,
                            Results = kioskResults,
                            ReceiptText = result.ReceiptText
                        });
                    }
                    sw.Stop();
                    Log.Dim($"  Elapsed: {sw.ElapsedMilliseconds} ms");
                    RfidController.StopScan();
                }

                // ── POST /patroninfo ─────────────────────────────────────────
                else if (path == "/patroninfo" && req.HttpMethod == "POST")
                {
                    Log.Section("PATRON INFO");
                    dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());
                    string pid = (string)json?.patronId;
                    Log.Info($"  Patron ID : {pid ?? "(none)"}");

                    if (!EnsureSipConnection())
                    {
                        WriteJson(resp, new { Error = "SIP CONNECTION ERROR" });
                    }
                    else
                    {
                        object result = CallSipSafe(() => PatronInfoService.ProcessPatronInfo(pid, sipClient));

                        dynamic dynResult = result;
                        if (dynResult.Success == true && dynResult.Valid == true)
                        {
                            KioskSessionManager.ClearSession();
                            KioskSessionManager.SetPatron(pid);
                            Log.Success("  [KIOSK] Session initialized for patron.");
                        }

                        WriteJson(resp, result);
                    }
                }

                else if (path == "/health" && req.HttpMethod == "GET")
                {
                    Log.Section("HEALTH STREAM CONNECTED");
                    resp.ContentType = "text/event-stream";
                    resp.AddHeader("Cache-Control", "no-cache");
                    resp.AddHeader("Connection", "keep-alive");

                    // ── Read push interval from app.config (default 60s) ─────────────
                    int pushInterval = 60;
                    if (int.TryParse(ConfigurationManager.AppSettings["HealthStreamPushIntervalSeconds"], out int cfg) && cfg > 0)
                        pushInterval = cfg;
                    // ─────────────────────────────────────────────────────────────────

                    try
                    {
                        string lastSentJson = "";
                        DateTime lastPushed = DateTime.MinValue;

                        // Immediate push on connect
                        object initialData;
                        lock (_healthDataLock) { initialData = _latestHealthData; }
                        if (initialData != null)
                        {
                            lastSentJson = JsonConvert.SerializeObject(initialData);
                            byte[] init = Encoding.UTF8.GetBytes($"data: {lastSentJson}\n\n");
                            resp.OutputStream.Write(init, 0, init.Length);
                            resp.OutputStream.Flush();
                            lastPushed = DateTime.Now;
                        }

                        while (true)
                        {
                            Thread.Sleep(1000);  // poll every 1s for responsiveness

                            bool forceNow = _healthPushOverride;
                            bool intervalElapsed = (DateTime.Now - lastPushed).TotalSeconds >= pushInterval;

                            // Push if: forced (PRE/POST transaction) OR idle interval elapsed
                            if (forceNow || (!_transactionInProgress && intervalElapsed))
                            {
                                if (forceNow) _healthPushOverride = false;  // consume flag

                                object currentData;
                                lock (_healthDataLock) { currentData = _latestHealthData; }

                                if (currentData != null)
                                {
                                    string newJson = JsonConvert.SerializeObject(currentData);
                                    if (newJson != lastSentJson)  // only push if data changed
                                    {
                                        byte[] chunk = Encoding.UTF8.GetBytes($"data: {newJson}\n\n");
                                        resp.OutputStream.Write(chunk, 0, chunk.Length);
                                        resp.OutputStream.Flush();
                                        lastSentJson = newJson;
                                        lastPushed = DateTime.Now;
                                    }
                                }
                            }
                        }
                    }
                    catch { Log.Dim("  Health stream disconnected by frontend."); }
                    finally { try { resp.OutputStream.Close(); } catch { } }
                }

                // ── POST /email ──────────────────────────────────────────────
                else if (path == "/email" && req.HttpMethod == "POST")
                {
                    Log.Section("EMAIL RECEIPT");
                    try
                    {
                        dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());
                        string emailAddress = (string)json?.email;
                        string text = (string)json?.text;
                        string transactionType = (string)json?.type ?? "Transaction";

                        if (string.IsNullOrWhiteSpace(emailAddress))
                        {
                            WriteJson(resp, new { Success = false, Error = "No email address found." });
                            return;
                        }
                        try { var addr = new System.Net.Mail.MailAddress(emailAddress); }
                        catch { WriteJson(resp, new { Success = false, Error = "Invalid email format." }); return; }

                        EmailService.SendReceiptEmail(emailAddress, $"Your Library {transactionType} Receipt", text);
                        Log.Success($"  Email sent → {emailAddress}");
                        WriteJson(resp, new { Success = true, Message = "Email sent successfully!" });
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"  Email failed: {ex.Message}");
                        errorLogger.Error(ex, "API /email failed.");
                        WriteJson(resp, new { Success = false, Error = "Failed to send email: " + ex.Message });
                    }
                }

                // ── POST /sendinvoice ────────────────────────────────────────
                else if (path == "/sendinvoice" && req.HttpMethod == "POST")
                {
                    Log.Section("SEND EMAIL INVOICE (AUTOMATIC)");
                    try
                    {
                        string patronId = KioskSessionManager.CurrentPatronId;

                        if (string.IsNullOrWhiteSpace(patronId))
                        {
                            WriteJson(resp, new { Success = true, Message = "Skipped Email: No active session." });
                            return;
                        }

                        if (!PendingInvoices.TryGetValue(patronId, out var savedData) || savedData.Items == null || savedData.Items.Count == 0)
                        {
                            Log.Warn("  Skipped Email: No successful items.");
                            // Changed Success to false and mapped to an Error property
                            WriteJson(resp, new { Success = false, Error = "No successful items to send. Email skipped." });
                            return;
                        }




                        string patronEmail = "";
                        decimal totalPatronFines = 0;

                        dynamic pInfo = CallSipSafe(() => PatronInfoService.ProcessPatronInfo(patronId, sipClient));
                        if (pInfo != null && pInfo.Success == true)
                        {
                            patronEmail = pInfo.Email?.ToString() ?? "";
                            decimal.TryParse(pInfo.FineAmount?.ToString(), out totalPatronFines);
                        }

                        if (string.IsNullOrWhiteSpace(patronEmail))
                        {
                            WriteJson(resp, new { Success = false, Error = "No email address found on file." });
                            return;
                        }

                        var invoiceReq = new InvoiceEmailRequest
                        {
                            Action = "SEND_EMAIL_INVOICE",
                            TransactionId = "TXN-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                            PatronId = patronId,
                            PatronName = savedData.PatronName,
                            PatronEmail = patronEmail,
                            TotalItems = savedData.Items.Count,
                            TotalValue = totalPatronFines,
                            DueDate = savedData.DueDate,
                            Items = savedData.Items
                        };

                        EmailService.SendInvoiceEmail(invoiceReq);
                        Log.Success($"  Invoice sent automatically to → {patronEmail}");

                        WriteJson(resp, new { Success = true, Message = "Invoice sent automatically!" });
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"  /sendinvoice failed: {ex.Message}");
                        WriteJson(resp, new { Success = false, Error = ex.Message });
                    }
                }

                // ── POST /qrcode ─────────────────────────────────────────────
                else if (path == "/qrcode" && req.HttpMethod == "POST")
                {
                    Log.Section("GENERATE QR CODE (AUTOMATIC)");
                    try
                    {
                        string patronId = KioskSessionManager.CurrentPatronId;

                        if (string.IsNullOrWhiteSpace(patronId))
                        {
                            WriteJson(resp, new { Success = true, Message = "Skipped QR: No active session." });
                            return;
                        }

                        if (!PendingInvoices.TryGetValue(patronId, out var savedData) || savedData.Items == null || savedData.Items.Count == 0)
                        {
                            Log.Warn("  Skipped QR: No successful items.");
                            // Changed Success to false and mapped to an Error property
                            WriteJson(resp, new { Success = false, Error = "No successful items to generate. QR code skipped." });
                            return;
                        }

                        decimal totalPatronFines = 0;
                        try
                        {
                            dynamic pInfo = CallSipSafe(() => PatronInfoService.ProcessPatronInfo(patronId, sipClient));
                            if (pInfo != null && pInfo.Success == true && pInfo.FineAmount != null)
                                decimal.TryParse(pInfo.FineAmount.ToString(), out totalPatronFines);
                        }
                        catch { }

                        string txnType = "Transaction";
                        string firstStatus = savedData.Items[0].Status?.ToUpper() ?? "";
                        if (firstStatus == "VALID") txnType = "Check Out";
                        else if (firstStatus == "RETURNED") txnType = "Check In";
                        else if (firstStatus == "RENEWED") txnType = "Renew";

                        var sb = new System.Text.StringBuilder();
                        sb.AppendLine($"{txnType} Receipt");
                        sb.AppendLine("City Library");
                        sb.AppendLine();
                        sb.AppendLine(DateTime.Now.ToString("dddd, MMMM dd, yyyy"));
                        sb.AppendLine(DateTime.Now.ToString("h:mm:ss tt"));
                        sb.AppendLine();
                        sb.AppendLine($"Patron: {savedData.PatronName}");
                        sb.AppendLine($"Fines Balance: ₹{totalPatronFines:N2}");
                        sb.AppendLine();

                        foreach (var item in savedData.Items)
                        {
                            sb.AppendLine($"Item: {item.Epc}");
                            sb.AppendLine($"Title: {item.Title}");
                            if (firstStatus == "RETURNED")
                            {
                                sb.AppendLine($"Processed: {item.DueDate}");
                            }
                            else
                            {
                                sb.AppendLine($"Issued: {item.IssueDate}");
                                sb.AppendLine($"Due: {item.DueDate}");
                            }
                            sb.AppendLine();
                        }
                        sb.AppendLine($"Total items: {savedData.Items.Count}");

                        string base64Image = HardwareServices.GenerateQrBase64(sb.ToString());
                        Log.Success("  QR generated automatically from session data.");
                        WriteJson(resp, new { Success = true, QrBase64 = base64Image });
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"  QR failed: {ex.Message}");
                        errorLogger.Error(ex, "API /qrcode failed.");
                        WriteJson(resp, new { Success = false, Error = ex.Message });
                    }
                }

                // ── POST /print ──────────────────────────────────────────────
                else if (path == "/print" && req.HttpMethod == "POST")
                {
                    Log.Section("PHYSICAL PRINT (AUTOMATIC)");
                    try
                    {
                        string patronId = KioskSessionManager.CurrentPatronId;

                        if (string.IsNullOrWhiteSpace(patronId))
                        {
                            WriteJson(resp, new { Success = true, Message = "Skipped Print: No active session." });
                            return;
                        }

                        if (!PendingInvoices.TryGetValue(patronId, out var savedData) || savedData.Items == null || savedData.Items.Count == 0)
                        {
                            Log.Warn("  Skipped Print: No successful items.");
                            // Changed Success to false and mapped to an Error property
                            WriteJson(resp, new { Success = false, Error = "No successful items to print. Physical receipt skipped." });
                            return;
                        }

                        decimal totalPatronFines = 0;
                        try
                        {
                            dynamic pInfo = CallSipSafe(() => PatronInfoService.ProcessPatronInfo(patronId, sipClient));
                            if (pInfo != null && pInfo.Success == true && pInfo.FineAmount != null)
                                decimal.TryParse(pInfo.FineAmount.ToString(), out totalPatronFines);
                        }
                        catch { }

                        string txnType = "Transaction";
                        string firstStatus = savedData.Items[0].Status?.ToUpper() ?? "";
                        if (firstStatus == "VALID") txnType = "Check Out";
                        else if (firstStatus == "RETURNED") txnType = "Check In";
                        else if (firstStatus == "RENEWED") txnType = "Renew";

                        var sb = new System.Text.StringBuilder();
                        sb.AppendLine($"{txnType} Receipt");
                        sb.AppendLine("City Library");
                        sb.AppendLine();
                        sb.AppendLine(DateTime.Now.ToString("dddd, MMMM dd, yyyy"));
                        sb.AppendLine(DateTime.Now.ToString("h:mm:ss tt"));
                        sb.AppendLine();
                        sb.AppendLine($"Patron: {savedData.PatronName}");
                        sb.AppendLine($"Fines Balance: ₹{totalPatronFines:N2}");
                        sb.AppendLine();

                        foreach (var item in savedData.Items)
                        {
                            sb.AppendLine($"Item: {item.Epc}");
                            sb.AppendLine($"Title: {item.Title}");
                            if (firstStatus == "RETURNED")
                            {
                                sb.AppendLine($"Processed: {item.DueDate}");
                            }
                            else
                            {
                                sb.AppendLine($"Issued: {item.IssueDate}");
                                sb.AppendLine($"Due: {item.DueDate}");
                            }
                            sb.AppendLine();
                        }
                        sb.AppendLine($"Total items: {savedData.Items.Count}");

                        HardwareServices.PrintReceipt(sb.ToString());
                        Log.Success("  Receipt built and sent to printer automatically.");
                        WriteJson(resp, new { Success = true, Message = "Printed successfully" });
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"  Print failed: {ex.Message}");
                        errorLogger.Error(ex, "API /print failed.");
                        WriteJson(resp, new { Success = false, Error = "Ensure printer is connected. " + ex.Message });
                    }
                }

                // ── POST /savephoto ──────────────────────────────────────────
                else if (path == "/savephoto" && req.HttpMethod == "POST")
                {
                    Log.Section("SAVE PATRON PHOTO");
                    try
                    {
                        dynamic json = JsonConvert.DeserializeObject(new StreamReader(req.InputStream).ReadToEnd());
                        string photoData = (string)json?.photoData;

                        if (string.IsNullOrWhiteSpace(photoData))
                        {
                            WriteJson(resp, new { Success = false, Error = "Missing photo data from frontend." });
                            return;
                        }

                        string patronId = KioskSessionManager.CurrentPatronId;

                        if (string.IsNullOrWhiteSpace(patronId) && PendingInvoices.Count > 0)
                        {
                            patronId = PendingInvoices.Keys.First();
                        }

                        if (string.IsNullOrWhiteSpace(patronId) || patronId == "ANONYMOUS_PATRON")
                        {
                            patronId = "ANONYMOUS_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                        }

                        string txnType = "Session";
                        string filePrefix = patronId;

                        if (PendingInvoices.TryGetValue(patronId, out var savedData) && savedData.Items != null && savedData.Items.Count > 0)
                        {
                            string firstStatus = savedData.Items[0].Status?.ToUpper() ?? "";
                            if (firstStatus == "VALID") txnType = "Checkout";
                            else if (firstStatus == "RETURNED") txnType = "Checkin";
                            else if (firstStatus == "RENEWED") txnType = "Renew";

                            var barcodes = savedData.Items
                                .Select(i => i.Epc)
                                .Where(b => !string.IsNullOrWhiteSpace(b))
                                .ToList();

                            if (barcodes.Count > 0)
                            {
                                string joinedBarcodes = string.Join("_", barcodes);
                                filePrefix = $"{patronId}_{joinedBarcodes}";
                            }
                        }

                        if (filePrefix.Length > 150)
                        {
                            filePrefix = filePrefix.Substring(0, 150);
                        }

                        string savedPath = ImageService.SavePatronPhoto(filePrefix, txnType, photoData);

                        Log.Success($"  Photo saved → {savedPath}");
                        WriteJson(resp, new { Success = true, Message = "Photo saved.", FilePath = savedPath });
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"  /savephoto failed: {ex.Message}");
                        errorLogger.Error(ex, "API /savephoto failed.");
                        WriteJson(resp, new { Success = false, Error = "File System Error: " + ex.Message });
                    }
                }

                // ── POST /clear ──────────────────────────────────────────────
                else if (path == "/clear" && req.HttpMethod == "POST")
                {
                    Log.Section("CLEAR / BUFFER RESET");
                    try
                    {
                        RfidController.StopScan();
                        Thread.Sleep(500);

                        KioskSessionManager.ClearSession();
                        PendingInvoices.Clear();
                        Log.Info("  [KIOSK] Session and Books fully cleared.");

                        try { sipClient = new SIP_Socket(); _sipConnected = false; Log.Success("  SIP2 reset."); }
                        catch (Exception e) { Log.Warn($"  SIP2 reset warn: {e.Message}"); }

                        try
                        {
                            RfidController.CloseCOMPort();
                            Thread.Sleep(300);
                            RfidController.OpenCOMPort();
                            Log.Success("  COM port recycled.");
                        }
                        catch (Exception e) { Log.Warn($"  COM port warn: {e.Message}"); }

                        try
                        {
                            if (EnsureSipConnection())
                                Log.Success("  SIP2 reconnected after reset.");
                                
                            else
                                Log.Warn("  SIP2 reconnect failed — will retry on next request.");
                        }
                        catch (Exception e) { Log.Warn($"  SIP2 reconnect warn: {e.Message}"); }

                        Thread.Sleep(200);
                        RunAndSignalHealthCheck("POST-CLEAR");
                        Log.Success("  System reset complete.");
                        WriteJson(resp, new { Status = 1, Success = true, Message = "Buffer and Session cleared. RFID + SIP2 reset." });
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"  CLEAR FAILED: {ex.Message}");
                        errorLogger.Error(ex, "API /clear failed.");
                        WriteJson(resp, new { Status = 0, Success = false, Error = "CLEAR ERROR: " + ex.Message });
                    }
                }

                // ── POST /stop ───────────────────────────────────────────────
                else if (path == "/stop" && req.HttpMethod == "POST")
                {
                    Log.Section("STOP RFID SCAN");
                    try
                    {
                        RfidController.StopScan();
                        Log.Success("  RFID scanning stopped.");
                        WriteJson(resp, new { Status = 1, Success = true, Message = "RFID Scanning Stopped" });
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"  Stop failed: {ex.Message}");
                        errorLogger.Error(ex, "API /stop failed.");
                        WriteJson(resp, new { Status = 0, Success = false, Error = "STOP ERROR: " + ex.Message });
                    }
                }

                // ── Unknown ──────────────────────────────────────────────────
                else
                {
                    Log.Warn($"  Unknown endpoint: {req.HttpMethod} {path}");
                    WriteJson(resp, new { Success = false, Error = "Unknown API endpoint" });
                }
            }
            catch (Exception ex)
            {
                Log.Error($"  UNHANDLED EXCEPTION: {ex.Message}");
                errorLogger.Fatal(ex, $"Unhandled exception in HandleRequest: {path}");
                WriteJson(resp, new { Success = false, Error = "Internal Server Error", Details = ex.Message });
            }
        }

        // ── Helpers ──────────────────────────────────────────────────────────


        static T CallSipSafe<T>(Func<T> sipCall)
        {
            _sipSemaphore.Wait();
            try { return sipCall(); }
            finally { _sipSemaphore.Release(); }
        }

        static List<dynamic> DeduplicateTags1(dynamic json)
        {
            var tags = new List<dynamic>();
            var seen = new HashSet<string>();
            if (json?.tags == null) return tags;
            foreach (var t in json.tags)
            {
                string bc = t.Barcode?.ToString();
                if (!string.IsNullOrWhiteSpace(bc) && seen.Add(bc)) tags.Add(t);
            }
            return tags;
        }

        static List<dynamic> DeduplicateTags(dynamic json)
        {
            var tags = new List<dynamic>();
            var seen = new HashSet<string>();
            if (json?.tags == null) return tags;

            foreach (var t in json.tags)
            {
                // Safely check for PascalCase (Postman) or camelCase (Kiosk UI)
                string bc = (t["Barcode"] ?? t["barcode"])?.ToString();
                if (!string.IsNullOrWhiteSpace(bc) && seen.Add(bc))
                    tags.Add(t);
            }
            return tags;
        }

        static void LogSipResults(dynamic result, string label)
        {
            try
            {
                var raw = JsonConvert.SerializeObject(result);
                dynamic p = JsonConvert.DeserializeObject(raw);
                if (p?.Results == null) { Log.Warn($"  [{label}] No Results array."); return; }

                int ok = 0, fail = 0;
                foreach (var r in p.Results)
                {
                    bool success = (bool)(r.Success ?? false);
                    string bc = (string)(r.Barcode ?? "?");
                    string title = (string)(r.Title ?? r.ItemTitle ?? "Unknown");
                    string msg = (string)(r.ScreenMessage ?? r.Reason ?? "");

                    if (success) { ok++; Log.Success($"  ✓  [{bc}]  {title}"); }
                    else
                    {
                        fail++; Log.Error($"  ✕  [{bc}]  {title}");
                        if (!string.IsNullOrWhiteSpace(msg)) Log.Error($"     REASON: {msg}");
                    }
                }
                if (ok > 0) Log.Success($"  [{label}] {ok} succeeded.");
                if (fail > 0) Log.Error($"  [{label}] {fail} failed.");
            }
            catch (Exception ex) { Log.Warn($"  Could not parse SIP results: {ex.Message}"); }
        }

        static void WriteJson(HttpListenerResponse resp, object obj)
        {
            try
            {
                byte[] buf = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(obj, Formatting.Indented));
                resp.StatusCode = 200;
                resp.ContentType = "application/json";
                resp.ContentLength64 = buf.Length;
                resp.OutputStream.Write(buf, 0, buf.Length);
            }
            catch (Exception ex) { errorLogger.Error(ex, "Failed to write JSON response."); }
            finally { try { resp.OutputStream.Close(); } catch { } }
        }

        // ── HEALTH CHECK SNAPSHOT ─────────────────────────────────────────────
        static object PerformHealthCheck()
        {
            bool readerOk = RfidController.ComOpen;

            // Passive SIP Check
            bool sipOk = false;
            lock (_sipLock)
            {
                sipOk = _sipConnected;
            }

            bool internetOk = false;
            try
            {
                using (var ping = new Ping())
                {
                    var reply = ping.Send("8.8.8.8", 1000);
                    internetOk = reply?.Status == IPStatus.Success;
                }
            }
            catch { }

            bool printerOk = false;
            string defaultPrinter = "None";
            try
            {
                var ps = new PrinterSettings();
                printerOk = ps.IsValid;
                defaultPrinter = ps.PrinterName;
            }
            catch { }

            bool isHealthy = readerOk && sipOk && internetOk && printerOk;

            var data = new
            {
                Status = isHealthy ? "Healthy" : "Degraded",
                RFID_Reader = new
                {
                    Connected = readerOk,
                    Port = ConfigurationManager.AppSettings["Reader_COM_Port"] ?? "Unknown"
                },
                SIP_Connection = new
                {
                    Connected = sipOk,
                    Server = ConfigurationManager.AppSettings["SIPserver"] ?? "Unknown",
                    Port = ConfigurationManager.AppSettings["SIPserver_Port"] ?? "Unknown"
                },
                Internet = new
                {
                    Connected = internetOk,
                    Description = internetOk ? "Online" : "Offline"
                },
                Printer = new
                {
                    Ready = printerOk,
                    DefaultPrinter = defaultPrinter
                },
                System = new
                {
                    Uptime = (DateTime.Now - Process.GetCurrentProcess().StartTime).ToString(@"dd\.hh\:mm\:ss")
                },
                Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };

            lock (_healthDataLock)
            {
                _latestHealthData = data;
                _isHealthyOverall = isHealthy;
            }

            return data;
        }

        static void RunAndSignalHealthCheck(string phase)
        {
            try
            {
                PerformHealthCheck();
                _healthPushOverride = true;   // forces a push to the frontend
                Log.Dim($"  [HEALTH] {phase} snapshot ready → signaled to stream.");
            }
            catch (Exception ex)
            {
                Log.Warn($"  [HEALTH] Check failed at {phase}: {ex.Message}");
            }
        }

        // ── BACKGROUND HEALTH MONITOR ─────────────────────────────────────────
        static void StartHealthMonitor()
        {
            int interval = 15;
            if (int.TryParse(ConfigurationManager.AppSettings["HealthCheckIntervalSeconds"], out int cfg) && cfg > 0)
                interval = cfg;

            Log.Section("HEALTH MONITOR INIT");

            try { PerformHealthCheck(); Log.Success($"  Health Monitor started — idle interval: {interval}s"); }
            catch { }

            new Thread(() =>
            {
                while (true)
                {
                    Thread.Sleep(interval * 1000);

                    if (_transactionInProgress)
                    {
                        Log.Dim("  [HEALTH MONITOR] Skipped — transaction in progress.");
                        continue;
                    }

                    try { PerformHealthCheck(); }
                    catch (Exception ex) { Log.Warn($"  [HEALTH MONITOR] Error: {ex.Message}"); }
                }
            })
            { IsBackground = true, Name = "HealthMonitorThread" }.Start();
        }
        // ─────────────────────────────────────────────────────────────────────
    }
}