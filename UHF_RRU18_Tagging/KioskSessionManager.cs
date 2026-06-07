using System;
using System.Collections.Concurrent;

namespace UHF_RRU18_Tagging
{
    public class KioskBookState
    {
        public string Barcode { get; set; }
        public string EpcHex { get; set; }
        public int Flag { get; set; } // 0 = Scanned, 1 = Success (Checkout/in/Renew), 2 = Failed
    }

    public static class KioskSessionManager
    {
        public static string CurrentPatronId { get; private set; }
        public static DateTime? SessionStartTime { get; private set; }

        // Thread-safe dictionary tracking all books within the current patron's kiosk session
        public static ConcurrentDictionary<string, KioskBookState> SessionBooks { get; } = new ConcurrentDictionary<string, KioskBookState>();

        // Called when /patroninfo is successfully validated
        public static void SetPatron(string patronId)
        {
            CurrentPatronId = patronId;
        }

        // Called in /readtags and processing endpoints to manage flags and prevent duplicates
        public static void AddOrUpdateBook(string barcode, string epcHex, int flag)
        {
            // Exact time session is started is upon the first book being scanned/added
            if (SessionStartTime == null)
            {
                SessionStartTime = DateTime.Now;
            }

            SessionBooks.AddOrUpdate(barcode,
                new KioskBookState { Barcode = barcode, EpcHex = epcHex, Flag = flag },
                (key, existingValue) =>
                {
                    existingValue.Flag = flag;
                    if (!string.IsNullOrEmpty(epcHex)) existingValue.EpcHex = epcHex;
                    return existingValue;
                });
        }

        // Called via /clear to reset the kiosk for the next patron
        public static void ClearSession()
        {
            CurrentPatronId = null;
            SessionStartTime = null;
            SessionBooks.Clear();
        }
    }
}