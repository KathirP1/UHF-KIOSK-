using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SIP2Message
{
    public class SIPtype
    {



       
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
            public Enum_MediaType MediaType;
            public string ItemProperties;
            public string ScreenMessage;
            public string PrintLine;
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
            public Enum_FeeType FeeType;
            public bool SecurityInhibit;
            public Enum_CurrencyType CurrencyType;
            public string FeeAmount; // Currency
            public Enum_MediaType MediaType;
            public string ItemProperties;
            public string TransactionID;
            public string ScreenMessage;
            public string PrintLine;
        }

        public struct T_SC_PatronStatus
        {
            public string Header;
            public Enum_Language Language;
            public DateTime TransactionDate;
            public string InstitutionID;
            public string PatronIdentifier;
            public string TerminalPassword;
            public string PatronPassword;
        }

        public struct T_ACS_PatronStatus
        {
            public string Header;
            public Enum_PatronStatus ePatronStatus;
            public Enum_Language Language;
            public DateTime TransactionDate;
            public string InstitutionID;
            public string PatronIdentifier;
            public string PersonalName;
            public bool ValidPatron;
            public bool ValidPatronPassword;
            // public Enum_CurrencyType CurrencyType; // Uncomment if using the enum
            public string CurrencyType;
            public string FeeAmount; // Currency
            public string ScreenMessage;
            public string PrintLine;
        }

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


        public struct T_ACS_PatronInformation
        {
            public string Header;
            public Enum_PatronStatus ePatronStatus;
            public Enum_Language Language;
            public DateTime TransactionDate;
            public int HoldItemsCount;
            public int OverdueItemsCount;
            public int ChargedItemsCount;
            public int FineItemsCount;
            public int RecallItemCount;
            public int UnavailableHoldsCount;
            public string InstitutionID;
            public string PatronIdentifier;
            public string PersonalName;
            public int HoldItemsLimit;
            public int OverdueItemsLimit;
            public int ChargedItemsLimit;
            public bool ValidPatron;
            public bool ValidPatronPassword;
            public Enum_CurrencyType CurrencyType;
            public string FeeAmount; // Currency
            public string FeeLimit; // Currency
            public string[] HoldItems;
            public string[] OverdueItems;
            public string[] ChargedItems;
            public string[] FineItems;
            public string[] RecallItems;
            public string[] UnavailableHoldItems;
            public string HomeAddress;
            public string EmailAddress;
            public string HomePhoneNumber;
            public string ScreenMessage;
            public string PrintLine; // 
        }





        [Flags]
        public enum Enum_PatronStatus
        {
            epsChargePrivilegesDenied = 1,
            epsRenewalPrivilegesDenied = 2,
            epsRecallPrivilegesDenied = 4,
            epsHoldPrivilegesDenied = 8,
            epsCardReportedLost = 16,
            epsTooManyItemsCharged = 32,
            epsTooManyItemsOverdue = 64,
            epsTooManyRenewals = 128,
            epsTooManyClaimsLost = 256,
            epsTooManyItemsLost = 512,
            epsExcessiveOutstandingFines = 1024,
            epsExcessiveOutstandingFees = 2048,
            epsRecallOverdue = 4096,
            epsTooManyItemsBilled = 8192
        }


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
            elgCanadianFrench = 11,
            elgNorwegian = 12,
            elgHebrew = 13,
            elgJapanese = 14,
            elgRussian = 15,
            elgArabic = 16,
            elgPolish = 17,
            elgGreek = 18,
            elgChinese = 19,
            elgKorean = 20,
            elgNorthAmericanSpanish = 21,
            elgTamil = 22,
            elgMalay = 23,
            elgUnitedKingdom = 24,
            elgIcelandic = 25,
            elgBelgian = 26,
            elgTaiwanese = 27
        }

        public enum Enum_Summary
        {
            esyHoldItems = 1,
            esyOverdueItems = 2,
            esyChargedItems = 4,
            esyFineItems = 8,
            esyRecallItems = 16,
            esyInavailableHolds = 32
        }


        public partial struct T_ACS_ItemInformation
     {
        public string Header;
        public Enum_CirculationStatus CirculationStatus;
        public Enum_SecurityMarker SecurityMarker;
        public Enum_FeeType FeeType;
        public DateTime TransactionDate;
        public int HoldQueueLength;
        public DateTime DueDate;
        public DateTime RecallDate;
        public DateTime HoldPickupDate;
        public string ItemIdentifier;
        public string TitleIdentifier;
        public string Owner;
        public Enum_CurrencyType CurrencyType;
        public string FeeAmount; // Currency
        public Enum_MediaType MediaType;
        public string PermanentLocation;
        public string CurrentLocation;
        public string ItemProperties;
        public string ScreenMessage;
        public string PrintLine;
    }


        public enum Enum_CirculationStatus
        {
            ecsOther = 1,
            ecsOnOrder = 2,
            ecsAvailable = 3,
            ecsCharged = 4,
            ecsChargedNotToBeRecalledUntilEarliestRecallDate = 5,
            ecsInProcess = 6,
            ecsRecalled = 7,
            ecsWaitingOnHoldShelf = 8,
            ecsWaitingToBeReShelved = 9,
            ecsInTransitBetweenLibraryLocation = 10,
            ecsClaimedReturned = 11,
            ecsLost = 12,
            ecsMissing = 13
        }



        public enum Enum_SecurityMarker
        {
            esmOther = 0,
            esmNone = 1,
            esm3MTattleTapeSecurityStrip = 2,
            esm3MWhisperTape = 3
        }

        
    public enum Enum_FeeType
    {
     eftOther = 1,
     eftAdministrative = 2,
     eftDamage = 3,
     eftOverdue = 4,
     eftProcessing = 5,
     eftRental = 6,
     eftReplacement = 7,
     eftComputerAccessCharge = 8,
     eftHoldFee = 9
    }


        public enum Enum_MagneticMedia
        {
            emmN = 0,
            emmY = 1,
            emmU = 2
        }


        public enum Enum_Desensitize
        {
            ednN = 0,
            ednY = 1,
            ednU = 2
        }



        public enum Enum_CurrencyType
        {
            ectUSD = 0,
            ectCAD = 1,
            ectGBP = 2,
            ectFRF = 3,
            ectDEM = 4,
            ectITL = 4,
            ectESP = 5,
            ectJPY = 6
        }


        public enum Enum_MediaType
        {
            
            emtOther = 0,
            emtBook = 1,
            emtMagazine = 2,
            emtBoundJournal = 3,
            emtAudioTape = 4,
            emtVideoTape = 5,
            emtCDandCDROM = 6,
            emtDiskette = 7,
            emtBookWithDiskette = 8,
            emtBookWithCD = 9,
            emtBookWithAudioTape = 10
        }

        

    public partial struct T_SC_ItemInformation
    {
        public string Header;
        public DateTime TransactionDate;
        public string InstitutionID;
        public string ItemIdentifier;
        public string TerminalPassword;
    }


        public partial struct T_ACS_Login
        {
            public string Header;
            public bool OK;
        }


        public partial struct T_SC_Login
        {
            public string Header;
            public string UIDAlgorithm;
            public string PWDAlgorithm;
            public string LoginUserID;
            public string LoginPassword;
            public string LocationCode;
        }




public partial struct T_ACS_ACSStatus
    {
        public string Header;
        public bool OnlineStatus;
        public bool CheckinOK;
        public bool CheckoutOK;
        public bool ACSRenewalPolicy;
        public bool StatusUpdateOK;
        public bool OfflineOK;
        public int TimeoutPeriod;
        public int RetriesAllowed;
        public DateTime DateTimeSync;
        public string ProtocolVersion;
        public string InstitutionID;
        public string LibraryName;
        public Enum_SupportedMessages SupportedMessage;
        public string TerminalLocation;
        public string ScreenMessage;
        public string PrintLine;
    }


        public enum Enum_StatusCode
        {
            escSCunitIsOK = 0,
            escSCprinterIsOutOfPaper = 1,
            escSCisAboutToShutDown = 2
        }

        public partial struct T_SC_SCStatus
        {
            public string Header;
            public Enum_StatusCode StatusCode;
            public int MaxPrintWidth;
            public string ProtocolVersion;
        }

        public enum Enum_SupportedMessages
        {
            esmPatronStatusRequest = 1,
            esmCheckout = 2,
            esmCheckin = 4,
            esmBlockPatron = 8,
            esmSCandACSstatus = 16,
            esmRequestACandACSresend = 32,
            esmLogin = 64,
            esmPatronInformation = 128,
            esmEndPatronSession = 256,
            esmFeePaid = 512,
            esmItemInformation = 1024,
            esmItenStatusUpdate = 2048,
            esmPatronEnable = 4096,
            esmHold = 8192,
            esmRenew = 16384,
            esmRenewAll = 32768
        }




        public enum EnumMessageID
        {
            miBlockPatron = 1,

            miCheckin = 9,
            miCheckinResponse = 10,

            miCheckout = 11,
            miCheckoutResponse = 12,

            miHold = 15,
            miHoleResponse = 16,

            miItemInformation = 17,
            miItemInformationResponse = 18,

            miItemStatusUpdate = 19,
            miItemStatusUpdateResponse = 20,

            miPatronStatus = 23,
            miPatronStatusResponse = 24,

            miPatronEnable = 25,
            miPatronEnableResponse = 26,

            miRenew = 29,
            miRenewResponse = 30,

            miEndPatronSession = 35,
            miEndSessionResponse = 36,

            miFeePaid = 37,
            miFeePaidResponse = 38,

            miPatronInformation = 63,
            miPatronInformationResponse = 64,

            miRenewAll = 65,
            miRenewAllResponse = 66,

            miTaggingInformation = 81,
            miTaggingInformationResponse = 82,

            miLogin = 93,
            miLoginResponse = 94,

            miRequestACSResend = 97,
            miRequestSCResend = 96,

            miSCStatus = 99,
            miACSStatus = 98
        }


        public partial struct T_SC_ACSResend
        {
            public string Header;
        }

    }
}
