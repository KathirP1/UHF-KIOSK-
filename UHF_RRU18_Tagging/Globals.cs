using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms.VisualStyles;
using SIP2Message;

namespace UHF_RRU18_Tagging
{
    internal class Globals
    {

        public static class SIP2
        {
            public static string pSIP2_IP = "Localhost";
            public static string pSIP2_Port = "6060";
            public static string pSIP2_Login_Yes_No = "NO";
            public static string pSIP2_Login_ID = "6060";
            public static string pSIP2_Login_Password = "6060";
            public static string pTagging_Source = "OFFLINE";
            public static string pmvarfSendChecksum = "NO";



        }
        public static class RFIDSERVER
        {
            // Station 1
            public static string pServer_IP = "IKIM-PC-00298\\SQLEXPRESS";
            public static string pServer_Login = "sa";
            public static string pServer_Password = "GardenBuyer2013";
        }

        public static class RFIDREADER
        {
            public static int pReader_COM_Port = 1;
            public static string pPort_Badurate ="115200";
            public static string pFreqBandSetting = "US band";
            public static string pPowerband = "12";
            public static string pRFTimer_Interval = "10000";

        }

        public static class Tagconfig
        {
            public static int pBarcodeLength = 10;
            public static int pCallnumberLength =6;
            public static int pTitleLength = 12;
            public static string pAFIBLOCK = "9";
            public static string pAFI_EAS_BOTH = "AFI";
         

        }

        public static class TagDetail
        {
            public static string pItemID = "";
            public static string pItemCode = "";
            public static string pBibliographicCode = "";
            public static string pLocationCode = "";
            public static string pItemTitle = "";
            public static Int64 Tagcount = 0;
            public static DateTime pTagdatefrom = new DateTime();
            public static DateTime pTagdateto = new DateTime();
            public static Int64 Retry = 0;
            public static string AFI_Arm = "FFFF";
            public static string AFI_DISARM = "0000";
            public static string AFIVAL = "";
            public static string AFI_EAS_BOTH = "AFI";
            public static Int64 pARMvalue_Slength = 10;
            public static Int64 pARMvalue_Elength = 12;

        }

    }
}
