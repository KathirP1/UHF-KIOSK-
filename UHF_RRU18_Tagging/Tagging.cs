using DalLib.Repositery;
using ReaderB;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Interop;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;
using static UHF_RRU18_Tagging.Globals;
using System.Threading;
using UHF_RRU18_Tagging.Properties;
using System.Text.RegularExpressions;
using System.Security.Cryptography.X509Certificates;
using SIP2Message;
using Microsoft.VisualBasic;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Helpers;
using EKCMS.Server.Helpers;
using Microsoft.VisualBasic.Devices;
using System.Data.SqlClient;

namespace UHF_RRU18_Tagging
{
    public partial class Tagging : Form
    {
        SIP_Socket client = new SIP_Socket();

    

        SIP2Message.SIPtype.T_SC_ItemInformation SC_ItemInformation;
        SIP2Message.SIPtype.T_ACS_ItemInformation ACS_ItemInformation;


        SIP2Message.SIPtype.T_SC_SCStatus SC_SCStatus;
        SIP2Message.SIPtype.T_ACS_ACSStatus ACS_Status;



        SIP2Message.SIPtype.T_SC_Login SC_Login;
        SIP2Message.SIPtype.T_ACS_Login ACS_Login;
        private bool fAppClosed; 
        private byte fComAdr = 0xff; 
        private int ferrorcode;
        private byte fBaud;
        private double fdminfre;
        private double fdmaxfre;
        private byte Maskadr;
        private byte MaskLen;
        private byte MaskFlag;
        private int fCmdRet = 30; 
        private int fOpenComIndex; 
        private bool fIsInventoryScan;
        private bool fisinventoryscan_6B;
        private byte[] fOperEPC = new byte[36];
        private byte[] fPassWord = new byte[4];
        private byte[] fOperID_6B = new byte[8];
        private int CardNum1 = 0;
        ArrayList list = new ArrayList();
        private bool fTimer_6B_ReadWrite;
        private string fInventory_EPC_List; 
        private int frmcomportindex;
        private bool ComOpen = false;
        private bool breakflag = false;
        private double x_z;
        private double y_f;
        
        public string fRecvUDPstring = "";
        public string RemostIP = "";
        public Boolean SIPconnection;
        public Tagging()

        {
            InitializeComponent();
        }

       

        private string Readconfig()
        {
           


            Globals.RFIDREADER.pPort_Badurate = ConfigurationManager.AppSettings["PortBaudRate"].ToString();
            Globals.RFIDREADER.pFreqBandSetting = ConfigurationManager.AppSettings["FreqBandSetting"].ToString();
            Globals.Tagconfig.pBarcodeLength = int.Parse(ConfigurationManager.AppSettings["BarcodeLength"].ToString());
            Globals.Tagconfig.pCallnumberLength = int.Parse(ConfigurationManager.AppSettings["CallnumberLength"].ToString());
            Globals.Tagconfig.pTitleLength = int.Parse(ConfigurationManager.AppSettings["TitleLength"].ToString());
            Globals.RFIDREADER.pReader_COM_Port = int.Parse(ConfigurationManager.AppSettings["Reader_COM_Port"].ToString());
            Globals.Tagconfig.pAFI_EAS_BOTH = ConfigurationManager.AppSettings["AFI_EAS_BOTH"].ToString();
            Globals.Tagconfig.pAFIBLOCK = ConfigurationManager.AppSettings["AFI_BLOCK"].ToString();
            Globals.TagDetail.AFI_Arm = ConfigurationManager.AppSettings["AFI_ARM"].ToString();
            Globals.TagDetail.AFI_DISARM = ConfigurationManager.AppSettings["AFI_DISARM"].ToString();

            Globals.TagDetail.pARMvalue_Slength = int.Parse(ConfigurationManager.AppSettings["ARML_Start_Length"].ToString());// Configuration
            Globals.TagDetail.pARMvalue_Elength = int.Parse(ConfigurationManager.AppSettings["ARML_End_Length"].ToString());// Configuration

            SIPconnection = false;
            

            return "ok";

        }






        private string SIPconfig()
        {

            Globals.SIP2.pSIP2_IP = (string)(ConfigurationManager.AppSettings["SIPserver"].ToString());
            Globals.SIP2.pSIP2_Port = (string)(ConfigurationManager.AppSettings["SIPserver_Port"].ToString());
            Globals.SIP2.pSIP2_Login_ID = (string)(ConfigurationManager.AppSettings["SIPUserName"].ToString());
            Globals.SIP2.pSIP2_Login_Password = (string)(ConfigurationManager.AppSettings["SIPpassword"].ToString());
            Globals.SIP2.pSIP2_Login_Yes_No = (string)(ConfigurationManager.AppSettings["SIP_login_YES_NO"].ToString());
            Globals.SIP2.pTagging_Source = (string)(ConfigurationManager.AppSettings["Tagging_Sourse"].ToString());
            Globals.SIP2.pmvarfSendChecksum = ConfigurationManager.AppSettings["SIP_Send_Check_Sum"].ToString();
            return "ok";

        }




        private void button5_Click(object sender, EventArgs e)

        {

            byte[] TrType = new byte[2];
            byte[] VersionInfo = new byte[2];
            byte ReaderType = 0;
            byte ScanTime = 10;
            byte dmaxfre = 0;
            byte dminfre = 0;
            byte powerdBm = 0;
            byte FreBand = 0;
            //Edit_Version.Text = "";
            //Edit_ComAdr.Text = "";
            //Edit_scantime.Text = "";
            //Edit_Type.Text = "";
            //ISO180006B.Checked = false;
            //EPCC1G2.Checked = false;
            //Edit_powerdBm.Text = "";
            //Edit_dminfre.Text = "";
            //Edit_dmaxfre.Text = "";

            fCmdRet = StaticClassReaderB.GetReaderInformation(ref fComAdr, VersionInfo, ref ReaderType, TrType, ref dmaxfre, ref dminfre, ref powerdBm, ref ScanTime, frmcomportindex);



            if (fCmdRet == 0)
            {
                string version;
                version = Convert.ToString(VersionInfo[0], 10).PadLeft(2, '0') + "." + Convert.ToString(VersionInfo[1], 10).PadLeft(2, '0');
                if (VersionInfo[1] >= 30)
                {
                    for (int i = 0; i < 31; i++)
                        ComboBox_PowerDbm.Items.Add(Convert.ToString(i));
                    if (powerdBm > 30)
                        ComboBox_PowerDbm.SelectedIndex = 30;
                    else
                        ComboBox_PowerDbm.SelectedIndex = powerdBm;
                }
                else
                {
                    for (int i = 0; i < 19; i++)
                        ComboBox_PowerDbm.Items.Add(Convert.ToString(i));
                    if (powerdBm > 18)
                        ComboBox_PowerDbm.SelectedIndex = 18;
                    else
                        ComboBox_PowerDbm.SelectedIndex = powerdBm;
                }
                Edit_ComAdr.Text = Convert.ToString(fComAdr, 16).PadLeft(2, '0');
                Edit_NewComAdr.Text = Convert.ToString(fComAdr, 16).PadLeft(2, '0');
                Edit_scantime.Text = Convert.ToString(ScanTime, 10).PadLeft(2, '0') + "*100ms";
                //ComboBox_scantime.SelectedIndex = ScanTime - 3;
                Edit_powerdBm.Text = Convert.ToString(powerdBm, 10).PadLeft(2, '0');

                FreBand = Convert.ToByte(((dmaxfre & 0xc0) >> 4) | (dminfre >> 6));
                switch (FreBand)
                {
                    case 0:
                        {
                            radioButton_band1.Checked = true;
                            fdminfre = 902.6 + (dminfre & 0x3F) * 0.4;
                            fdmaxfre = 902.6 + (dmaxfre & 0x3F) * 0.4;
                        }
                        break;
                    case 1:
                        {
                            radioButton_band2.Checked = true;
                            fdminfre = 920.125 + (dminfre & 0x3F) * 0.25;
                            fdmaxfre = 920.125 + (dmaxfre & 0x3F) * 0.25;
                        }
                        break;
                    case 2:
                        {
                            radioButton_band3.Checked = true;
                            fdminfre = 902.75 + (dminfre & 0x3F) * 0.5;
                            fdmaxfre = 902.75 + (dmaxfre & 0x3F) * 0.5;
                        }
                        break;
                    case 3:
                        {
                            radioButton_band4.Checked = true;
                            fdminfre = 917.1 + (dminfre & 0x3F) * 0.2;
                            fdmaxfre = 917.1 + (dmaxfre & 0x3F) * 0.2;
                        }
                        break;
                    case 4:
                        {
                            radioButton_band5.Checked = true;
                            fdminfre = 865.1 + (dminfre & 0x3F) * 0.2;
                            fdmaxfre = 865.1 + (dmaxfre & 0x3F) * 0.2;
                        }
                        break;
                }
                Edit_dminfre.Text = Convert.ToString(fdminfre) + "MHz";
                Edit_dmaxfre.Text = Convert.ToString(fdmaxfre) + "MHz";
                if (fdmaxfre != fdminfre)
                    CheckBox_SameFre.Checked = false;
                //ComboBox_dminfre.SelectedIndex = dminfre & 0x3F;
                //ComboBox_dmaxfre.SelectedIndex = dmaxfre & 0x3F;
                if (ReaderType == 0x03)
                    Edit_Type.Text = "";
                if (ReaderType == 0x06)
                    Edit_Type.Text = "";
                if (ReaderType == 0x09)
                    Edit_Type.Text = "UHFReader18";
                if ((TrType[0] & 0x02) == 0x02) 
                {
                    ISO180006B.Checked = true;
                    EPCC1G2.Checked = true;
                }
                else
                {
                    ISO180006B.Checked = false;
                    EPCC1G2.Checked = false;
                }
            }
            //AddCmdLog("GetReaderInformation", "GetReaderInformation", fCmdRet);


        }

        private void button6_Click(object sender, EventArgs e)
        {
            byte WordPtr, ENum;
            byte Num = 0;
            byte Mem = 0;
            byte EPClength = 0;
            string str;
            byte[] CardData = new byte[320];
            //str = ComboBox_EPC2A.SelectedItem.ToString();
            str = ComboBox_EPC2.Text.Trim();
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(str.Length / 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray(str);
            WordPtr = Convert.ToByte("Textvalue", 16);
            fPassWord = HexStringToByteArray("Password");
            fCmdRet = StaticClassReaderB.ReadCard_G2(ref fComAdr, EPC, Mem, WordPtr, Num, fPassWord, Maskadr, MaskLen, MaskFlag, CardData, EPClength, ref ferrorcode, frmcomportindex);
        }

        private void button7_Click(object sender, EventArgs e)
        {
           
        }


        private byte[] HexStringToByteArray(string s)
        {
            s = s.Replace(" ", "");
            byte[] buffer = new byte[s.Length / 2];
            for (int i = 0; i < s.Length; i += 2)
                buffer[i / 2] = (byte)Convert.ToByte(s.Substring(i, 2), 16);
            return buffer;
        }

        private void button8_Click(object sender, EventArgs e)
        {
           
        }

        private void OpenPort_Click(object sender, EventArgs e)
        {
            int port = Convert.ToInt32(Globals.RFIDREADER.pReader_COM_Port);
            // Station-1
            //int port = 5;
            // Station 2
            //int port = 4;

            int openresult, i;
            openresult = 30;
            string temp;
            //temp = ComboBox_COM.SelectedItem.ToString();
            //temp = temp.Trim();
            //port = Convert.ToInt32(temp.Substring(3, temp.Length - 3));

            Task<string> longRunningTask=  messagedisplay("Communication Error Please Click the COM Button ", "Red", "Recovery");
            pictureBox1.ImageLocation = @"C:\images\Resources\Hardware_S1.png";





            for (i = 6; i >= 0; i--)
            {
                fBaud = Convert.ToByte(i);
                if (fBaud == 3)
                    continue;
                openresult = StaticClassReaderB.OpenComPort(port, ref fComAdr, fBaud, ref frmcomportindex);
                fOpenComIndex = frmcomportindex;
                if (openresult == 0x35)
                {
                    Task<string> longRunningTask212=  messagedisplay("Communication Error Please Click the COM Button ", "Red","Recovery");
                    pictureBox1.ImageLocation = @"C:\images\Resources\Hardware_S1.png";
                    MessageBox.Show("COM Opened", "Information");
                    return;
                }
                if (openresult == 0)
                {
                    ComOpen = true;

                    Task<string> longRunningTask213= messagedisplay("Place the Book on the pad & Scan Barcode", "White", "Recovery");
                    pictureBox1.ImageLocation = @"C:\images\Resources\placingbook.png";

                    button5_Click(sender, e); 
                    if (fBaud > 3)
                    {
                        ComboBox_baud.SelectedIndex = Convert.ToInt32(fBaud - 2);
                    }
                    else
                    {
                        ComboBox_baud.SelectedIndex = Convert.ToInt32(fBaud);
                    }
                    if ((fCmdRet == 0x35) || (fCmdRet == 0x30))
                    {
                        ComOpen = false;
                        MessageBox.Show("Serial Communication Error or Occupied", "Information");
                        StaticClassReaderB.CloseSpecComPort(frmcomportindex);
                        return;
                    }
                    //RefreshStatus();                                     
                    break;
                }
              
            }
        }

        private void button9_Click(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
             cleartxt();
            clearlabel();
            Refresh();
            richTextBox1.Clear();
            richTextBox1.Refresh();
            richTextBox1.BackColor=Color.White;

            try
            {



                if (textBox1.Text.Trim().Length > 0 && textBox1.Text.Trim().Length <= Globals.Tagconfig.pBarcodeLength)
                {


                    if (Globals.SIP2.pTagging_Source.Trim() == "ONLINE" && SIPconnection == true)
                    {
                        
                        SIPITEMINFO();
                      ////  client.sip_disconnect();
                    }
                    else if (Globals.SIP2.pTagging_Source.Trim() == "ONLINE" && SIPconnection == false)
                    {

                        
                        SIPITEMINFOWITHLOGIN();
                    }
                    else if (Globals.SIP2.pTagging_Source.Trim() == "OFFLINE")
                    {
                        string rser;
                        rser = getItemdetailfromLocal(textBox1.Text.Trim());

                    }

                }
                else
                {
                    Task<string> longRunningTask215 = messagedisplay("Barcode Length exceeded given length", "Red", "exe");

                }

            }

            catch (Exception )
            {
                //  Block of code to handle errors
               
                Cursor.Current = Cursors.Default;
            }
            Cursor.Current = Cursors.Default;
        }

        private string getItemdetailfromLocal(string str)
        {
            try
            {

                //List listmessage as new List
                // List<FileDetailsWhitelist> whitelists = new List<GetPMDwhitelistMessages>;
                DalLib.Repositery.ImageRepositery pimageRepositery = new DalLib.Repositery.ImageRepositery();

                // List<trs> AuthorList = new List<FileDetailsWhitelist>();
                // DalLib.Repositery.ImageRepositery imageRepositery = new DalLib.Repositery.ImageRepositery();


                DataTable Rstb = pimageRepositery.GetItemDetails(textBox1.Text.Trim());


                // var wmsg = new List<string>();
                if (Rstb.Rows.Count > 0)
                {
                    int i;

                    for (i = 0; i <= Rstb.Rows.Count - 1; i++)
                    {
                        string cell = Rstb.Rows[i][0].ToString().Trim();


                        if (Rstb.Rows[i][3].ToString().Trim().Length >= 0 && Rstb.Rows[i][3].ToString().Trim().Length <= Globals.Tagconfig.pCallnumberLength)
                        {
                            textBox2.Text = Rstb.Rows[i][3].ToString().Trim();
                        }
                        else
                        {
                            textBox2.Text = Rstb.Rows[i][3].ToString().Trim().Substring(0, Globals.Tagconfig.pCallnumberLength);
                        }

                        if (Rstb.Rows[i][2].ToString().Trim().Length >= 0 && Rstb.Rows[i][2].ToString().Trim().Length <= Globals.Tagconfig.pTitleLength)
                        {
                            richTextBox2.Text = Rstb.Rows[i][2].ToString().Trim();
                        }
                        else
                        {
                            richTextBox2.Text = Rstb.Rows[i][2].ToString().Trim().Substring(0, Globals.Tagconfig.pTitleLength);
                        }

                        if (Rstb.Rows[i][4].ToString() == "True")
                        {
                            pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                            Task<string> longRunningTask250 = messagedisplay("Item been tagged", "Yellow", "esc");
                            button13.Enabled = true;
                        }
                        else
                        {
                            pictureBox1.ImageLocation = @"C:\images\Resources\keypad.png";
                            Task<string> longRunningTask250 = messagedisplay("Place the Book on the Pad & Scan Barcode", "White", "esc");
                            string rsd;
                            rsd = Tagini();
                            button13.Focus();
                            button13.BackColor = Color.Aqua;
                            ActiveControl = button13;
                        }

                        //richTextBox2.Text = Rstb.Rows[i][1].ToString().Trim();
                        //richTextBox1.Text = Rstb.Rows[i][2].ToString().Trim();
                        //wtmsg.Add(Rstb.Rows[i][0], Rstb.Rows[i][1]);
                        //Wsgarray.Add(cell);
                    }


                    //messagedisplay("Place the book on the pad", "White","book");


                }
                else

                {
                    pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                    Task<string> longRunningTask260 = messagedisplay("Item not in the collection", "Red", "exp");

                    ////return;

                }

            }


            catch (Exception e)
            {
                //  Block of code to handle errors
                return e.ToString();
            }


            return str;
            // Action after the exception is caught

        }

        


            private void Tagging_Load(object sender, EventArgs e)
        {
            string rs = "ok";
            string rs1 = "ok";
            rs = Readconfig();
            rs1 = SIPconfig();
            OpenPort_Click(sender,e);
            pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
            label4.Text = "Security \n Arm DisArm";
            ActiveControl = textBox1;

            //if  (Globals.SIP2.pTagging_Source == "ONLINE")

            //{

            //    // SIP2Message.SIP_Socket mySIP = new SIP2Message.SIP_Socket();

            //    Boolean Sconnection;

            //    Sconnection = client.sip_connect(Globals.SIP2.pSIP2_IP, Globals.SIP2.pSIP2_Port, Globals.SIP2.pSIP2_Login_ID, Globals.SIP2.pSIP2_Login_Password);

            //    if (Sconnection)
            //    {
            //        label1.Text = "Connected";
            //    }
            //    else
            //    {
            //        label1.Text = "Fail";
            //    }

            //    if (Globals.SIP2.pSIP2_Login_Yes_No == "YES")
            //    {
            //        SC_Login.UIDAlgorithm = 0.ToString();
            //        SC_Login.PWDAlgorithm = 0.ToString();
            //        // 'SC_Login.LoginUserID = "SCIRC"
            //        // SC_Login.LoginUserID = "RFID_SOTAS"
            //        // '            SC_Login.LoginUserID = "21995800211704"
            //        // SC_Login.LoginPassword = "7Rn8c&t3n&si"

            //        SC_Login.LoginUserID = "miatsbg";
            //        // SC_Login.LoginUserID = "21995800211704"
            //        SC_Login.LoginPassword = "rfidgate2024";
            //        SC_Login.LocationCode = "KOHA";
            //        bool logstatus;

            //        logstatus = (bool)client.Login(SC_Login, ref ACS_Login);
            //    }

            //    bool bacstatus = false;
            //    bacstatus = SIPACSSTATUS();
            //    if (bacstatus==true)
            //    {
            //        label32.Text = "Connected";
            //        label32.BackColor = Color.Green;
            //    }
            //    else
            //    {
            //        label32.BackColor = Color.Red;
            //    }

            //}



        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            string rsval;
            rsval=Inventory();
        }


        public string Inventory()
        {
            int i;
            int CardNum = 0;
            int Totallen = 0;
            int EPClen, m;
            byte[] EPC = new byte[5000];
            int CardIndex;
            string temps;
            string s, sEPC;
            bool isonlistview;
            //fIsInventoryScan = true;
            byte AdrTID = 0;
            byte LenTID = 0;
            byte TIDFlag = 0;
            //Boolean CheckBox_TID = false;
            CheckBox_TID.Checked = false;
            string sAdrTID ="";
            string sLenTID = "";


                AdrTID = 0;
                LenTID = 0;
                TIDFlag = 0;
            //}
            ListViewItem aListItem = new ListViewItem();
            fCmdRet = StaticClassReaderB.Inventory_G2(ref fComAdr, AdrTID, LenTID, TIDFlag, EPC, ref Totallen, ref CardNum, frmcomportindex);
            if ((fCmdRet == 1) | (fCmdRet == 2) | (fCmdRet == 3) | (fCmdRet == 4) | (fCmdRet == 0xFB))
            {
                byte[] daw = new byte[Totallen];
                Array.Copy(EPC, daw, Totallen);
                temps = ByteArrayToHexString(daw);
                fInventory_EPC_List = temps.Trim();
                //textBox5.Text = temps.ToString().Trim();
                m = 0;
              
                /*   while (ListView1_EPC.Items.Count < CardNum)
                  {
                      aListItem = ListView1_EPC.Items.Add((ListView1_EPC.Items.Count + 1).ToString());
                      aListItem.SubItems.Add("");
                      aListItem.SubItems.Add("");
                      aListItem.SubItems.Add("");
                 * 
                  }*/
                if (CardNum == 0)
                {
                    button13.Enabled = false;
                    pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                    Task<string> longRunningTask269=   messagedisplay("Pad empty Place the book on the pad", "White", "into");
                    return "Task Complete";
                } else if (CardNum > 1)
                {
                    button13.Enabled = false;
                    pictureBox1.ImageLocation = @"C:\images\Resources\Books.png";
                    Task<string> longRunningTask270=  messagedisplay("Multiple Item found Place one at time", "Red","into");
                    return "Task Complete";
                }
                button13.Enabled = true;
                pictureBox1.ImageLocation = @"C:\images\Resources\keypad.png";
                Task<string> longRunningTask271= messagedisplay("Click the Tagging Buton", "White", "into");

                for (CardIndex = 0; CardIndex < CardNum; CardIndex++)
                {
                    EPClen = daw[m];
                    sEPC = temps.Substring(m * 2 + 2, EPClen * 2);
                    m = m + EPClen + 1;
                    if (sEPC.Length != EPClen * 2)
                        return "Task Complete";
                    isonlistview = false;
                    textBox5.Text = sEPC;
                    for (i = 0; i < ListView1_EPC.Items.Count; i++)     
                    {
                        if (sEPC == ListView1_EPC.Items[i].SubItems[1].Text)
                        {
                            aListItem = ListView1_EPC.Items[i];
                            ChangeSubItem(aListItem, 1, (sEPC));
                            isonlistview = true;

                            textBox_Target.Text = ConvertHexTOASCII(sEPC.Trim()); 
                            string[] epcwords = textBox_Target.Text.Split('|');

                            if (epcwords.Length == 2)
                            {
                                textBoxEPC.Text = epcwords[0];
                                textBox2.Text = epcwords[1];
                            }
                            else if (epcwords.Length == 1)
                            {
                                textBoxEPC.Text = epcwords[0];
                                textBox2.Text = "";
                            }                           
                            ComboBox_EPC2.Text =  (sEPC);
                        }
                    }
                    if (!isonlistview)
                    {
                        aListItem = ListView1_EPC.Items.Add((ListView1_EPC.Items.Count + 1).ToString());
                        aListItem.SubItems.Add("");
                        aListItem.SubItems.Add("");
                        aListItem.SubItems.Add("");
                        s = sEPC;
                        ChangeSubItem(aListItem, 1, s);
                        s = (sEPC.Length / 2).ToString().PadLeft(2, '0');
                        ChangeSubItem(aListItem, 2, s);
                        if (!CheckBox_TID.Checked)
                        {
                            if (ComboBox_EPC1.Items.IndexOf(sEPC) == -1)
                            {
                                textBox_Target.Text = ConvertHexTOASCII(sEPC.Trim());
                                string[] epcwords = textBox_Target.Text.Split('|');
                                if ( epcwords.Length == 2 )
                                {
                                    textBoxEPC.Text = epcwords[0];
                                    textBox2.Text = epcwords[1];
                                } else if (epcwords.Length == 1)
                                {
                                    textBoxEPC.Text = epcwords[0];
                                    textBox2.Text = "";
                                }
                                                           
                                ComboBox_EPC2.Text= (sEPC);                              
                            }
                        }

                    }
                }
            }
            //if (!CheckBox_TID.Checked)
            //{
            //    if ((ComboBox_EPC1.Items.Count != 0))
            //    {
            //        ComboBox_EPC1.SelectedIndex = 0;                   
            //    }
            //}

            return "Task Complete";


            //fIsInventoryScan = false;
            //if (fAppClosed)
            //    Close();
        }



        public string Tagini()
        {
            int i;
            int CardNum = 0;
            int Totallen = 0;
            int EPClen, m;
            byte[] EPC = new byte[5000];
            int CardIndex;
            string temps;
            string s, sEPC;
            bool isonlistview;
            //fIsInventoryScan = true;
            byte AdrTID = 0;
            byte LenTID = 0;
            byte TIDFlag = 0;
            //Boolean CheckBox_TID = false;
            CheckBox_TID.Checked = false;
            string sAdrTID = "";
            string sLenTID = "";


            AdrTID = 0;
            LenTID = 0;
            TIDFlag = 0;
            //}

            // Modi for multiple item ( Keep shpwing 2 card number 2 "Multiple item" -- 1

           

            // end --1








            ListViewItem aListItem = new ListViewItem();
            fCmdRet = StaticClassReaderB.Inventory_G2(ref fComAdr, AdrTID, LenTID, TIDFlag, EPC, ref Totallen, ref CardNum, frmcomportindex);
            if ((fCmdRet == 1) | (fCmdRet == 2) | (fCmdRet == 3) | (fCmdRet == 4) | (fCmdRet == 0xFB))//代表已查找结束，
            {
                byte[] daw = new byte[Totallen];
                Array.Copy(EPC, daw, Totallen);
                temps = ByteArrayToHexString(daw);
                fInventory_EPC_List = temps;
                m = 0;
                /*   while (ListView1_EPC.Items.Count < CardNum)
                  {
                      aListItem = ListView1_EPC.Items.Add((ListView1_EPC.Items.Count + 1).ToString());
                      aListItem.SubItems.Add("");
                      aListItem.SubItems.Add("");
                      aListItem.SubItems.Add("");
                 * 
                  }*/
                if (CardNum == 0)
                {
                    button13.Enabled = false;
                    pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                    Task<string> longRunningTask269 = messagedisplay("Pad empty Place the book on the pad", "White", "into");
                    return "Task Complete";
                }
                else if (CardNum > 1)
                {
                    button13.Enabled = false;
                    pictureBox1.ImageLocation = @"C:\images\Resources\Books.png";
                    Task<string> longRunningTask270 = messagedisplay("Multiple Item found Place one at time", "Red", "into");
                    return "Task Complete";
                }
                button13.Enabled = true;
                pictureBox1.ImageLocation = @"C:\images\Resources\keypad.png";
                Task<string> longRunningTask271 = messagedisplay("Verify Title & Hit Enter Key", "White", "into");

                for (CardIndex = 0; CardIndex < CardNum; CardIndex++)
                {
                    EPClen = daw[m];
                    sEPC = temps.Substring(m * 2 + 2, EPClen * 2);
                    m = m + EPClen + 1;
                    if (sEPC.Length != EPClen * 2)
                        return "Task Complete";
                    isonlistview = false;
                    for (i = 0; i < ListView1_EPC.Items.Count; i++)
                    {
                        if (sEPC == ListView1_EPC.Items[i].SubItems[1].Text)
                        {
                            ComboBox_EPC2.Text = (sEPC);
                            aListItem = ListView1_EPC.Items[i];
                            ChangeSubItem(aListItem, 1, (sEPC));
                            isonlistview = true;

                            //textBox_Target.Text = ConvertHexTOASCII(sEPC.Trim());
                            //string[] epcwords = textBox_Target.Text.Split('|');

                            //if (epcwords.Length == 2)
                            //{
                            //    //textBoxEPC.Text = epcwords[0];
                            //    //textBox2.Text = epcwords[1];
                            //}
                            //else if (epcwords.Length == 1)
                            //{
                            //    //textBoxEPC.Text = epcwords[0];
                            //    //textBox2.Text = "";
                            //}

                        }
                    }
                    if (!isonlistview)
                    {
                        aListItem = ListView1_EPC.Items.Add((ListView1_EPC.Items.Count + 1).ToString());
                        aListItem.SubItems.Add("");
                        aListItem.SubItems.Add("");
                        aListItem.SubItems.Add("");
                        s = sEPC;
                        ChangeSubItem(aListItem, 1, s);
                        s = (sEPC.Length / 2).ToString().PadLeft(2, '0');
                        ChangeSubItem(aListItem, 2, s);
                        if (!CheckBox_TID.Checked)
                        {
                            if (ComboBox_EPC1.Items.IndexOf(sEPC) == -1)
                            {
                                //textBox_Target.Text = ConvertHexTOASCII(sEPC.Trim());
                                //string[] epcwords = textBox_Target.Text.Split('|');
                                //if (epcwords.Length == 2)
                                //{
                                //    textBoxEPC.Text = epcwords[0];
                                //    textBox2.Text = epcwords[1];
                                //}
                                //else if (epcwords.Length == 1)
                                //{
                                //    textBoxEPC.Text = epcwords[0];
                                //    textBox2.Text = "";
                                //}

                                ComboBox_EPC2.Text = (sEPC);
                            }
                        }

                    }
                }
            }
            //if (!CheckBox_TID.Checked)
            //{
            //    if ((ComboBox_EPC1.Items.Count != 0))
            //    {
            //        ComboBox_EPC1.SelectedIndex = 0;                   
            //    }
            //}

            return "Task Complete";


            //fIsInventoryScan = false;
            //if (fAppClosed)
            //    Close();
        }



        private string checktags()
        {

            int i;
            int CardNum = 0;
            int Totallen = 0;
            int EPClen, m;
            byte[] EPC = new byte[5000];
            int CardIndex;
            string temps;
            string s, sEPC;
            bool isonlistview;
            //fIsInventoryScan = true;
            byte AdrTID = 0;
            byte LenTID = 0;
            byte TIDFlag = 0;
            //Boolean CheckBox_TID = false;
            CheckBox_TID.Checked = true;

            string sAdrTID, sLenTID;
            sAdrTID = "00";
            sLenTID = "06";

            CheckBox_TID.Checked = true;
            AdrTID = Convert.ToByte(sAdrTID, 16);
            LenTID = Convert.ToByte(sLenTID, 16);
            TIDFlag = 1;

            //AdrTID = 0;
            //LenTID = 0;
            //TIDFlag = 0;



            //}
            ListViewItem aListItem = new ListViewItem();
            fCmdRet = StaticClassReaderB.Inventory_G2(ref fComAdr, AdrTID, LenTID, TIDFlag, EPC, ref Totallen, ref CardNum, frmcomportindex);
            if ((fCmdRet == 1) | (fCmdRet == 2) | (fCmdRet == 3) | (fCmdRet == 4) | (fCmdRet == 0xFB))
            {
                byte[] daw = new byte[Totallen];
                Array.Copy(EPC, daw, Totallen);
                temps = ByteArrayToHexString(daw);
                fInventory_EPC_List = temps;
                m = 0;
                /*   while (ListView1_EPC.Items.Count < CardNum)
                  {
                      aListItem = ListView1_EPC.Items.Add((ListView1_EPC.Items.Count + 1).ToString());
                      aListItem.SubItems.Add("");
                      aListItem.SubItems.Add("");
                      aListItem.SubItems.Add("");
                 * 
                  }*/
                if (CardNum == 0)
                {
                    button13.Enabled = false;
                    pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                    Task<string> longRunningTask269 = messagedisplay("Pad empty Place the book on the pad", "White", "into");
                    return "Task Complete";
                }
                else if (CardNum > 1)
                {
                    button13.Enabled = false;
                    pictureBox1.ImageLocation = @"C:\images\Resources\Books.png";
                    Task<string> longRunningTask270 = messagedisplay("Multiple Item found Place one at time", "Red", "into");
                    return "Error";
                }
                //button13.Enabled = true;
                pictureBox1.ImageLocation = @"C:\images\Resources\keypad.png";
                Task<string> longRunningTask271 = messagedisplay("Verify Title & Hit Enter Key", "White", "into");

                for (CardIndex = 0; CardIndex < CardNum; CardIndex++)
                {
                    EPClen = daw[m];
                    sEPC = temps.Substring(m * 2 + 2, EPClen * 2);
                    m = m + EPClen + 1;
                    textBoxTID.Text = sEPC;
                    //if (sEPC.Length != EPClen * 2)
                    //    return "Task Complete";
                    //isonlistview = false;
                    //for (i = 0; i < ListView1_EPC.Items.Count; i++)
                    //{
                    //    if (sEPC == ListView1_EPC.Items[i].SubItems[1].Text)
                    //    {
                    //        aListItem = ListView1_EPC.Items[i];
                    //        ChangeSubItem(aListItem, 1, (sEPC));
                    //        isonlistview = true;

                    //        //textBox_Target.Text = ConvertHexTOASCII(sEPC.Trim());
                    //        //string[] epcwords = textBox_Target.Text.Split('|');

                    //        //if (epcwords.Length == 2)
                    //        //{
                    //        //    textBoxEPC.Text = epcwords[0];
                    //        //    textBox2.Text = epcwords[1];
                    //        //}
                    //        //else if (epcwords.Length == 1)
                    //        //{
                    //        //    textBoxEPC.Text = epcwords[0];
                    //        //    textBox2.Text = "";
                    //        //}
                    //        //ComboBox_EPC2.Text = (sEPC);
                    //    }
                    //}
                    //if (!isonlistview)
                    //{
                    //    aListItem = ListView1_EPC.Items.Add((ListView1_EPC.Items.Count + 1).ToString());
                    //    aListItem.SubItems.Add("");
                    //    aListItem.SubItems.Add("");
                    //    aListItem.SubItems.Add("");
                    //    s = sEPC;
                    //    ChangeSubItem(aListItem, 1, s);
                    //    s = (sEPC.Length / 2).ToString().PadLeft(2, '0');
                    //    ChangeSubItem(aListItem, 2, s);
                    //    if (!CheckBox_TID.Checked)
                    //    {
                    //        if (ComboBox_EPC1.Items.IndexOf(sEPC) == -1)
                    //        {
                    //            //textBox_Target.Text = ConvertHexTOASCII(sEPC.Trim());
                    //            //string[] epcwords = textBox_Target.Text.Split('|');
                    //            //if (epcwords.Length == 2)
                    //            //{
                    //            //    textBoxEPC.Text = epcwords[0];
                    //            //    textBox2.Text = epcwords[1];
                    //            //}
                    //            //else if (epcwords.Length == 1)
                    //            //{
                    //            //    textBoxEPC.Text = epcwords[0];
                    //            //    textBox2.Text = "";
                    //            //}

                    //            //ComboBox_EPC2.Text = (sEPC);
                    //        }
                    //    }

                    //}
                }
            }
            //if (!CheckBox_TID.Checked)
            //{
            //    if ((ComboBox_EPC1.Items.Count != 0))
            //    {
            //        ComboBox_EPC1.SelectedIndex = 0;                   
            //    }
            //}

            return "Task Complete";

            //fIsInventoryScan = false;
            //if (fAppClosed)
            //    Close();
         
        }
        private string ByteArrayToHexString(byte[] data)
        {
            StringBuilder sb = new StringBuilder(data.Length * 3);
            foreach (byte b in data)
                sb.Append(Convert.ToString(b, 16).PadLeft(2, '0'));
            return sb.ToString().ToUpper();

        }

        public void ChangeSubItem(ListViewItem ListItem, int subItemIndex, string ItemText)
        {
            if (subItemIndex == 1)
            {
                if (ItemText == "")
                {
                    ListItem.SubItems[subItemIndex].Text = ItemText;
                    if (ListItem.SubItems[subItemIndex + 2].Text == "")
                    {
                        ListItem.SubItems[subItemIndex + 2].Text = "1";
                    }
                    else
                    {
                        ListItem.SubItems[subItemIndex + 2].Text = Convert.ToString(Convert.ToInt32(ListItem.SubItems[subItemIndex + 2].Text) + 1);
                    }
                }
                else
                if (ListItem.SubItems[subItemIndex].Text != ItemText)
                {
                    ListItem.SubItems[subItemIndex].Text = ItemText;
                    ListItem.SubItems[subItemIndex + 2].Text = "1";
                }
                else
                {
                    ListItem.SubItems[subItemIndex + 2].Text = Convert.ToString(Convert.ToInt32(ListItem.SubItems[subItemIndex + 2].Text) + 1);
                    if ((Convert.ToUInt32(ListItem.SubItems[subItemIndex + 2].Text) > 9999))
                        ListItem.SubItems[subItemIndex + 2].Text = "1";
                }

            }
            if (subItemIndex == 2)
            {
                if (ListItem.SubItems[subItemIndex].Text != ItemText)
                {
                    ListItem.SubItems[subItemIndex].Text = ItemText;
                }
            }

        }






















        private void button10_Click(object sender, EventArgs e)
        {
            string rsd;
             rsd = Inventory();
        }

        private void button11_Click(object sender, EventArgs e)
        
            {
                if (fIsInventoryScan)
                    return;
                //fIsInventoryScan = true;
                byte WordPtr, ENum;
                byte Num = 0;
                //byte Mem = 0;
                byte EPClength = 0;
                string str;
             

                byte[] CardData = new byte[320];
                if ((maskadr_textbox.Text == "") || (maskLen_textBox.Text == ""))
                {
                    fIsInventoryScan = false;
                    return;
                }
                if (checkBox1.Checked)
                    MaskFlag = 1;
                else
                MaskFlag = 0;
                Maskadr = Convert.ToByte(maskadr_textbox.Text, 16);
                MaskLen = Convert.ToByte(maskLen_textBox.Text, 16);
                if (textBox4.Text == "")
                {
                    fIsInventoryScan = false;
                    return;
                }
                //if (ComboBox_EPC2.Items.Count == 0)
                //{
                //    fIsInventoryScan = false;
                //    return;
                //}
                //if (ComboBox_EPC2.SelectedItem == null)
                //{
                //    fIsInventoryScan = false;
                //    return;
                //}
                //str = ComboBox_EPC2.SelectedItem.ToString();
                  str = textBoxEPC.Text;
                if (str == "")
                {
                    // fIsInventoryScan = false;
                    //  return;
                }
                ENum = Convert.ToByte(str.Length / 4);
                EPClength = Convert.ToByte(str.Length / 2);
                byte[] EPC = new byte[ENum];
                EPC = HexStringToByteArray(str);
            
         

                //if (C_Reserve.Checked)
                //    Mem = 0;
                //if (C_EPC.Checked)
                //    Mem = 1;
                //if (C_TID.Checked)
                //    Mem = 2;
                //if (C_User.Checked)
                //    Mem = 3;
                if (Edit_AccessCode2.Text == "")
                {
                    fIsInventoryScan = false;
                    return;
                }
                if (Edit_WordPtr.Text == "")
                {
                    fIsInventoryScan = false;
                    return;
                }
                WordPtr = Convert.ToByte(Edit_WordPtr.Text, 16);
                Num = Convert.ToByte(textBox4.Text);
                if (Edit_AccessCode2.Text.Length != 8)
                {
                    fIsInventoryScan = false;
                    return;
                }


            int r ;
            byte Mem = 0;
            byte[] daw = new byte[Num * 2];
            for (int i = 0; i < 4; i++)
            {
                Mem = Convert.ToByte(i);
                fPassWord = HexStringToByteArray(Edit_AccessCode2.Text);
                fCmdRet = StaticClassReaderB.ReadCard_G2(ref fComAdr, EPC, Mem, WordPtr, Num, fPassWord, Maskadr, MaskLen, MaskFlag, CardData, EPClength, ref ferrorcode, frmcomportindex);
                if (fCmdRet == 0)
                {
                    ////byte[] daw = new byte[Num * 2];
                    Array.Copy(CardData, daw, Num * 2);
                    listBox1.Items.Add(ByteArrayToHexString(daw));
                    listBox1.SelectedIndex = listBox1.Items.Count - 1;
               
                    if (i == 0)
                    {
                    
                    textBoxReserve.Text = (ByteArrayToHexString(daw));
                    }
                    if (i == 1)
                    {
                        textBoxEPC.Text = (ByteArrayToHexString(daw));
                    }

                    if (i == 2)
                    {
                        textBoxTID.Text = (ByteArrayToHexString(daw));
                    }

                    if (i == 3)
                    {
                        //textBoxUser.Text = (ByteArrayToHexString(daw));
                    }
                    string rsd;
                    rsd= Inventory();
                }
                else
                {

                    if (ferrorcode != -1)
                    {
                        StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() +
                         " 'Read' Response ErrorCode=0x" + Convert.ToString(ferrorcode, 2) +
                         "(" + GetErrorCodeDesc(ferrorcode) + ")";
                        ferrorcode = -1;

                        richTextBox1.Text = DateTime.Now.ToLongTimeString() +
                        " 'Read' Response ErrorCode=0x" + Convert.ToString(ferrorcode, 2) +
                        "(" + GetErrorCodeDesc(ferrorcode) + ")";
                        ferrorcode = -1;

                    }

                }

                //AddCmdLog("ReadData", "Read", fCmdRet);
            }
                
                fIsInventoryScan = false;
                if (fAppClosed)
                    Close();
            }

        private string GetErrorCodeDesc(int cmdRet)
        {
            switch (cmdRet)
            {
                case 0x00:
                    return "Other error";
                case 0x03:
                    return "Memory out or pc not support";
                case 0x04:
                    return "Memory Locked and unwritable";
                case 0x0b:
                    return "No Power,memory write operation cannot be executed";
                case 0x0f:
                    return "Not Special Error,tag not support special errorcode";
                default:
                    return "";
            }
        }

        private void button12_Click(object sender, EventArgs e)
        {
           
        }

        private void button13_Click(object sender, EventArgs e)
        {
            if (textBox1.Text.Trim().Length <= 0)
            {
                string message = " Please Enter Barcode and Hit Enter Key ";
                string title = "Barcode Null";
                MessageBox.Show(message, title);
                textBox1.Focus();
                return;
            }

                clearlabel();

            string Errorsta;
            Errorsta = checktags();
            if (Errorsta == "Error")
                {              
                return;
               }

            Task<string> longRunningTask1 = UseDelay(200);

            // Read TagInitlise
            string rsd;
            rsd = Tagini();




            //Writing Password 
            //Task<string> longRunningTask09 = WreitePassword();

            button18_Click(sender, e);
            Task<string> longRunningTask10 = UseDelay(500);

            //string rsd1;
            //rsd1 = Inventory(); 

            byte[] WriteEPC = new byte[100];
            byte WriteEPClen;
            byte ENum;
            string vEdit_AccessCode3;
            vEdit_AccessCode3 = "00000000";

            // Get EPC fetail to write 

            Task<string> longRunningTask8 = EPCdata();
            //

            if (textBox11.Text.Trim().Length > 26)
                {
                    textBox11.Text = textBox11.Text.Trim().Substring(0, 26);                  
                }
                 
            //52
            textBox11.Text = ConvertAsciitoHex(textBox11.Text.Trim());

            if (textBox11.Text.Trim().Length < 52)
            {
                //int t;
                //t = 16 - s2.Length;
                //for (int i = 1; i <= t; i++)
                //{
                // sum = sum + i;
                //sum += i;
                string s3;
                s3 = textBox11.Text.Trim();
                s3 = s3.PadRight(52, 'F');
                s3 = s3.ToString().Trim();
                textBox11.Text = s3.ToString().Trim();
                //}

            }



            WriteEPClen = Convert.ToByte(textBox11.Text.Length / 2);
            ENum = Convert.ToByte(textBox11.Text.Length / 4);
            byte[] EPC = new byte[ENum];         
            EPC = HexStringToByteArray(textBox11.Text);
            fPassWord = HexStringToByteArray(vEdit_AccessCode3.Trim());
            fCmdRet = StaticClassReaderB.WriteEPC_G2(ref fComAdr, fPassWord, EPC, WriteEPClen, ref ferrorcode, frmcomportindex);
            //AddCmdLog("WriteEPC_G2", "Write EPC", fCmdRet);
            //if (fCmdRet == 0)
            //    StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + " 'Write EPC'Command Response=0x00" +
            //              "(Write EPC successfully)";


            if (fCmdRet == 0)
            {
                label25.BackColor = Color.LightGreen;

                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + " 'Write EPC'Command Response=0x00" +
                          "(Write EPC successfully)";
                richTextBox1.Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(Write EPC successfully)";

                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + "'Read'Command Response=0x00" +
                    "(Read back Data from Tag)";

                // Time out
                Task<string> longRunningTask12 = UseDelay(200);
                string rsp;
                 rsp= Inventory();

                

                if (textBox1.Text.Trim() == textBoxEPC.Text.Trim())
                    {

                    // Writing user area ( Title & Call number )
                    Task<string> longRunningTask3 = UseDelay(200);
                    button14_Click(sender, e);
                    //Task<string> longRunningTask63 = WriteTitlecallnumber();
                   


                    ////////Reading Password 
                    Task<string> longRunningTask568 = UseDelay(200);
                    button19_Click(sender, e);
                   

                    // Reading user area Userarea
                    Task<string> longRunningTask56 = UseDelay(300);
                    Task<string> longRunningTask100 = Readinguserarea();
                    //button15_Click(sender, e);

                    // Trun on Alarm
                    Task<string> longRunningTask5 = UseDelay(500);
                      ARMDISARM(1);

                    StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + "'Read'Command Response=0x00" +
                 "(Read back Data Matching with current Tagging value)";

                    pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                    Task<string> longRunningTask274= messagedisplay("Matching Data successfully", "Green", "Tick");


                   // richTextBox1.Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                   //"(Matching Data successfully)";

                    string rval;
                    TagDetail.pItemID = textBoxTID.Text.Trim();
                    TagDetail.pItemCode = textBoxEPC.Text.Trim();
                    TagDetail.pItemTitle = richTextBox2.Text.Trim();
                    TagDetail.pBibliographicCode = textBox2.Text.Trim();
                    TagDetail.pLocationCode = "UHF-Station-1";
                     rval= updateTagdetail();

                    textBox1.Text = "";
                    textBox1.Focus();

                    pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                    Task<string> longRunningTask275 = messagedisplay("Tagging Completed & Next Book on Pad ", "Green", "Tick");
                    button13.BackColor = Color.Transparent;
                    TagDetail.Tagcount = TagDetail.Tagcount + 1;
                    label31.Text = TagDetail.Tagcount.ToString();

                }
                else
                {
                  StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + "'Read'Command Response=0x00" +
                                      "(Write Error Tagging value)";

                    pictureBox1.ImageLocation = @"C:\images\Resources\into.png";
                    Task<string> longRunningTask274= messagedisplay("Tag Write Error ", "Red", "Tick");
                    button13.BackColor = Color.Transparent;
                    //   richTextBox1.Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                    //"(Data not Matching successfully)";
                }

                
            }



        }

       
       public async Task<string> UseDelay(int tim)
        {
            Thread.Sleep(tim); //
            await Task.Delay(tim); // wait for 1 second
            return "Task Complete";
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            ////C_EPC.Checked = true; // for EPC writing
            ////checkBox_pc.Checked = true; // for EPC writing

            int m, n;
            n = textBox1.Text.Length;
            if ((checkBox_pc.Checked) && (n % 4 == 0) && (C_EPC.Checked))
            {
                m = n / 4;
                m = (m & 0x3F) << 3;
                textBox_pc.Text = Convert.ToString(m, 16).PadLeft(2, '0') + "00";
            }


        }

       





        public async Task<string> WriteTitlecallnumber()
        {

            //richTextBox2.Text = "GLOS";

            byte WordPtr, ENum;
            byte Num = 0;
            byte Mem = 0;
            byte WNum = 0;
            byte EPClength = 0;
            byte Writedatalen = 0;
            int WrittenDataNum = 0;
            string s2, str;
            String Startblock;
            string Redlen;
            Startblock = "00";
            Redlen = "32";
            byte[] CardData = new byte[320];
            byte[] writedata = new byte[230];
            if ((maskadr_textbox.Text == "") || (maskLen_textBox.Text == ""))
            {
                fIsInventoryScan = false;
                return "False";
            }
            if (checkBox1.Checked)
                MaskFlag = 1;
            else
                MaskFlag = 0;
            Maskadr = Convert.ToByte(maskadr_textbox.Text, 16);
            MaskLen = Convert.ToByte(maskLen_textBox.Text, 16);
            if (ComboBox_EPC2.Text.Length == 0)
                return "False";
            //if (ComboBox_EPC2A.SelectedItem == null)
            //    return;
            str = ComboBox_EPC2.Text.ToString().Trim();
            if (str == "")
                return "False";
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(ENum * 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray((str));
            if (C_Reserve.Checked)
                Mem = 0;
            if (C_EPC.Checked)
                Mem = 1;
            if (C_TID.Checked)
                Mem = 2;
            if (C_User.Checked)
                Mem = 3;

            // sum all the call number and title




            //textBox_Target.Text = ConvertAsciitoHex(textBox2.Text.Trim()) + ConvertAsciitoHex(richTextBox2.Text.Trim());

            if (richTextBox2.Text.Trim().Length > 64)
            {
                richTextBox2.Text = richTextBox2.Text.Trim().Substring(0, 64);
            }

            //textBox_Target.Text = ConvertAsciitoHex(richTextBox2.Text.Trim());


            // Arabic conversion

            byte[] Writedata1 = Encoding.UTF8.GetBytes(richTextBox2.Text.Trim());

            //textBox_Target.Text= Encoding.UTF8.GetBytes(richTextBox2.Text.Trim());

            textBox_Target.Text = BitConverter.ToString(Writedata1).Replace("-", "");


            // End

            // arabic comen t 128

            if (textBox_Target.Text.Trim().Length < 236)
            {
                //int t;
                //t = 16 - s2.Length;
                //for (int i = 1; i <= t; i++)
                //{
                // sum = sum + i;
                //sum += i;
                string s3;
                s3 = textBox_Target.Text.Trim();
                s3 = s3.PadRight(236, 'F');
                s3 = s3.ToString().Trim();
                textBox_Target.Text = s3.ToString().Trim();
                //}

            }


            if (Edit_WordPtr.Text == "")
            {
                MessageBox.Show("Address of Tag Data is NULL", "Information");
                return "False";
            }
            if (textBox_Target.Text == "")
            {
                MessageBox.Show("Length of Data(Read/Block Erase) is NULL", "Information");
                 return "False";
            }
            if (Convert.ToInt32(Edit_WordPtr.Text, 16) + Convert.ToInt32(textBox4.Text) > 120)
                return "False";
            if (Edit_AccessCode2.Text == "")
            {
                return "False";
            }
            //WordPtr = Convert.ToByte(Edit_WordPtr.Text, 16);
            //Num = Convert.ToByte(textBox4.Text);

            WordPtr = Convert.ToByte(Startblock, 16);
            Num = Convert.ToByte(Redlen);

            if (Edit_AccessCode2.Text.Length != 8)
            {
                return "False";
            }
            fPassWord = HexStringToByteArray(Edit_AccessCode2.Text);
            if (textBox_Target.Text == "")
                return "False";
            s2 = textBox_Target.Text.Trim();
            if (s2.Length % 4 != 0)
            {
                MessageBox.Show("The Number must be 4 times.", "Wtite");
                return "False";
            }
            Mem = 3;
            WNum = Convert.ToByte(s2.Length / 4);
            byte[] Writedata = new byte[WNum * 2];
            Writedata = HexStringToByteArray(s2);
            Writedatalen = Convert.ToByte(WNum * 2);
            //if ((checkBox_pc.Checked) && (C_EPC.Checked))
            //{
            //WordPtr = 1;
            //Writedatalen = Convert.ToByte(textBox1.Text.Length / 2 + 2);
            //Writedata = HexStringToByteArray(textBox_pc.Text + textBox1.Text);
            //}
            fCmdRet = StaticClassReaderB.WriteCard_G2(ref fComAdr, EPC, Mem, WordPtr, Writedatalen, Writedata, fPassWord, Maskadr, MaskLen, MaskFlag, WrittenDataNum, EPClength, ref ferrorcode, frmcomportindex);
            //AddCmdLog("Write data", "Write", fCmdRet, ferrorcode);


            if (fCmdRet == 0)
            {
                label26.BackColor = Color.LightGreen;
                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(completely write Data successfully)";

                richTextBox1.Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(completely write Data successfully)";
                if (Globals.TagDetail.Retry == 0)
                    {
                    
                    Globals.TagDetail.Retry = 1;
                    }
                 
            }

            return "Ok";
        }

        

        private void button14_Click(object sender, EventArgs e)
        {
            //Task<string> longRunningTask63 = WriteTitlecallnumber();



            //richTextBox2.Text = "GLOS";

            byte WordPtr, ENum;
            byte Num = 0;
            byte Mem = 0;
            byte WNum = 0;
            byte EPClength = 0;
            byte Writedatalen = 0;
            int WrittenDataNum = 0;
            string s2, str;
            String Startblock;
            string Redlen;
            Startblock = "00";
            Redlen = "32";
            byte[] CardData = new byte[320];
            byte[] writedata = new byte[230];
            if ((maskadr_textbox.Text == "") || (maskLen_textBox.Text == ""))
            {
                fIsInventoryScan = false;
                return ;
            }
            if (checkBox1.Checked)
                MaskFlag = 1;
            else
                MaskFlag = 0;
            Maskadr = Convert.ToByte(maskadr_textbox.Text, 16);
            MaskLen = Convert.ToByte(maskLen_textBox.Text, 16);
            if (ComboBox_EPC2.Text.Length == 0)
                return ;
            //if (ComboBox_EPC2A.SelectedItem == null)
            //    return;
            str = ComboBox_EPC2.Text.ToString().Trim();
            if (str == "")
                return ;
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(ENum * 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray((str));
            if (C_Reserve.Checked)
                Mem = 0;
            if (C_EPC.Checked)
                Mem = 1;
            if (C_TID.Checked)
                Mem = 2;
            if (C_User.Checked)
                Mem = 3;

            // sum all the call number and title




            //textBox_Target.Text = ConvertAsciitoHex(textBox2.Text.Trim()) + ConvertAsciitoHex(richTextBox2.Text.Trim());

            if (richTextBox2.Text.Trim().Length > 64)
            {
                richTextBox2.Text = richTextBox2.Text.Trim().Substring(0, 64);
            }

            //textBox_Target.Text = ConvertAsciitoHex(richTextBox2.Text.Trim());


            // Arabic conversion

            byte[] Writedata1 = Encoding.UTF8.GetBytes(richTextBox2.Text.Trim());

            //textBox_Target.Text= Encoding.UTF8.GetBytes(richTextBox2.Text.Trim());

            textBox_Target.Text = BitConverter.ToString(Writedata1).Replace("-", "");


            // End

            // arabic comen t 128

            if (textBox_Target.Text.Trim().Length < 236)
            {
                //int t;
                //t = 16 - s2.Length;
                //for (int i = 1; i <= t; i++)
                //{
                // sum = sum + i;
                //sum += i;
                string s3;
                s3 = textBox_Target.Text.Trim();
                s3 = s3.PadRight(236, 'F');
                s3 = s3.ToString().Trim();
                textBox_Target.Text = s3.ToString().Trim();
                //}

            }


            if (Edit_WordPtr.Text == "")
            {
                MessageBox.Show("Address of Tag Data is NULL", "Information");
                return ;
            }
            if (textBox_Target.Text == "")
            {
                MessageBox.Show("Length of Data(Read/Block Erase) is NULL", "Information");
                return ;
            }
            if (Convert.ToInt32(Edit_WordPtr.Text, 16) + Convert.ToInt32(textBox4.Text) > 120)
                return ;
            if (Edit_AccessCode2.Text == "")
            {
                return ;
            }
            //WordPtr = Convert.ToByte(Edit_WordPtr.Text, 16);
            //Num = Convert.ToByte(textBox4.Text);

            WordPtr = Convert.ToByte(Startblock, 16);
            Num = Convert.ToByte(Redlen);

            if (Edit_AccessCode2.Text.Length != 8)
            {
                return ;
            }
            fPassWord = HexStringToByteArray(Edit_AccessCode2.Text);
            if (textBox_Target.Text == "")
                return ;
            s2 = textBox_Target.Text.Trim();
            if (s2.Length % 4 != 0)
            {
                MessageBox.Show("The Number must be 4 times.", "Wtite");
                return ;
            }
            Mem = 3;
            WNum = Convert.ToByte(s2.Length / 4);
            byte[] Writedata = new byte[WNum * 2];
            Writedata = HexStringToByteArray(s2);
            Writedatalen = Convert.ToByte(WNum * 2);
            //if ((checkBox_pc.Checked) && (C_EPC.Checked))
            //{
            //WordPtr = 1;
            //Writedatalen = Convert.ToByte(textBox1.Text.Length / 2 + 2);
            //Writedata = HexStringToByteArray(textBox_pc.Text + textBox1.Text);
            //}
            fCmdRet = StaticClassReaderB.WriteCard_G2(ref fComAdr, EPC, Mem, WordPtr, Writedatalen, Writedata, fPassWord, Maskadr, MaskLen, MaskFlag, WrittenDataNum, EPClength, ref ferrorcode, frmcomportindex);
            //AddCmdLog("Write data", "Write", fCmdRet, ferrorcode);


            if (fCmdRet == 0)
            {
                label26.BackColor = Color.LightGreen;
                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(completely write Data successfully)";

                richTextBox1.Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(completely write Data successfully)";

            }

            return ;








        }

        public async Task<string> Readinguserarea()
        {

            string tEdit_WordPtr;
            string tLength;
            tEdit_WordPtr = "00";
            tLength = "32";
            string totalreaddata;

            //if (fIsInventoryScan)
            //    return;
            //fIsInventoryScan = true;


            byte WordPtr, ENum;
            byte Num = 0;
            byte Mem = 0;
            byte EPClength = 0;
            string str;
            byte[] CardData = new byte[320];
            if ((maskadr_textbox.Text == "") || (maskLen_textBox.Text == ""))
            {
                fIsInventoryScan = false;
                return "ok";
            }
            if (checkBox1.Checked)
                MaskFlag = 1;
            else
                MaskFlag = 0;
            Maskadr = Convert.ToByte(maskadr_textbox.Text, 16);
            MaskLen = Convert.ToByte(maskLen_textBox.Text, 16);
            //if (tLength == "")
            //{
            //    fIsInventoryScan = false;
            //    return "ok";
            //}

            if (ComboBox_EPC2.Text.Trim().Length == 0)
            {
                fIsInventoryScan = false;
                return "ok";
            }

            //if (ComboBox_EPC2A.SelectedItem == null)
            //{
            //    fIsInventoryScan = false;
            //    return;
            //}
            str = ComboBox_EPC2.Text.Trim();
            //str = ComboBox_EPC2A.ToString().;
            if (str == "")
            {
                fIsInventoryScan = false;
                return "ok";
            }
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(str.Length / 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray(str);
            //if (C_Reserve.Checked)
            //    Mem = 0;
            //if (C_EPC.Checked)
            //    Mem = 1;
            //if (C_TID.Checked)
            //    Mem = 2;
            //if (C_User.Checked)
            //    Mem = 3;

            if (Edit_AccessCode2.Text == "")
            {
                fIsInventoryScan = false;
                return "ok";
            }
            //if (Edit_WordPtr.Text == "")
            //{
            //    fIsInventoryScan = false;
            //    return "ok";
            //}


            Mem = 3;


            //WordPtr = Convert.ToByte(Edit_WordPtr.Text, 16);
            //Num = Convert.ToByte(textBox4.Text);

            WordPtr = Convert.ToByte(tEdit_WordPtr, 16);
            Num = Convert.ToByte(tLength);

            if (Edit_AccessCode2.Text.Length != 8)
            {
                fIsInventoryScan = false;
                return "ok";
            }
            fPassWord = HexStringToByteArray(Edit_AccessCode2.Text);
            fCmdRet = StaticClassReaderB.ReadCard_G2(ref fComAdr, EPC, Mem, WordPtr, Num, fPassWord, Maskadr, MaskLen, MaskFlag, CardData, EPClength, ref ferrorcode, frmcomportindex);
            if (fCmdRet == 0)
            {
                label27.BackColor = Color.LightGreen;

                byte[] daw = new byte[Num * 2];
                Array.Copy(CardData, daw, Num * 2);
                listBox1.Items.Add(ByteArrayToHexString(daw));
                listBox1.SelectedIndex = listBox1.Items.Count - 1;
                //AddCmdLog("ReadData", "Read", fCmdRet);
                totalreaddata = ByteArrayToHexString(daw);
                richTextBox2.Text = ConvertHexTOASCII(totalreaddata);
                //textBox2.Text = "";


                Regex r = new Regex("^[a-zA-Z0-9]*$");
                if (r.IsMatch(richTextBox2.Text.Trim()))
                {

                }
                else
                {
                    // Arabic conversion

                    richTextBox2.Text = Encoding.UTF8.GetString((daw));
                    // end
                }




                //richTextBox2.Text = Regex.Replace(richTextBox2.Text, @"[^\u0000-\u007F]+", string.Empty);


            }
            if (ferrorcode != -1)
            {
                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() +
                 " 'Read' Response ErrorCode=0x" + Convert.ToString(ferrorcode, 2) +
                 "(" + GetErrorCodeDesc(ferrorcode) + ")";
                ferrorcode = -1;

                richTextBox1.Text = DateTime.Now.ToLongTimeString() +
                " 'Read' Response ErrorCode=0x" + Convert.ToString(ferrorcode, 2) +
                "(" + GetErrorCodeDesc(ferrorcode) + ")";
                ferrorcode = -1;


            }
           
            //fIsInventoryScan = false;
            //if (fAppClosed)
            //    Close();
            return "ok";
        }



        private void button15_Click(object sender, EventArgs e)
        {
            Task<string> longRunningTask = Readinguserarea();
          
        }

      

        private void timerView_Tick(object sender, EventArgs e)
        {
            string rsd;
            rsd = Inventory();
            button15_Click(sender, e);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            timerView.Enabled = false;
            int port = 4;
            fCmdRet = StaticClassReaderB.CloseSpecComPort(port);

            Checklist fChecklist = new Checklist();
            fChecklist.ShowDialog();
            //timerView.Enabled = true;
        }

        private void button3_Click(object sender, EventArgs e)
        {
            timerView.Enabled = false;
        }

        private void button16_Click(object sender, EventArgs e)
        {

            cleartxt();

            int i;
            int CardNum = 0;
            int Totallen = 0;
            int EPClen, m;
            byte[] EPC = new byte[5000];
            int CardIndex;
            string temps;
            string s, sEPC;
            bool isonlistview;
            //fIsInventoryScan = true;
            byte AdrTID = 0;
            byte LenTID = 0;
            byte TIDFlag = 0;
            //Boolean CheckBox_TID = false;
            CheckBox_TID.Checked = false;
            string sAdrTID = "";
            string sLenTID = "";

            sAdrTID = "00";
            sLenTID = "06";


            CheckBox_TID.Checked = true;

          
                AdrTID = Convert.ToByte(sAdrTID, 16);
                LenTID = Convert.ToByte(sLenTID, 16);
                TIDFlag = 1;
           
            ListViewItem aListItem = new ListViewItem();
            fCmdRet = StaticClassReaderB.Inventory_G2(ref fComAdr, AdrTID, LenTID, TIDFlag, EPC, ref Totallen, ref CardNum, frmcomportindex);
            if ((fCmdRet == 1) | (fCmdRet == 2) | (fCmdRet == 3) | (fCmdRet == 4) | (fCmdRet == 0xFB) | (fCmdRet == 55))//代表已查找结束，
            {
                byte[] daw = new byte[Totallen];
                Array.Copy(EPC, daw, Totallen);
                temps = ByteArrayToHexString(daw);
                fInventory_EPC_List = temps;  
                m = 0;
               
                if (CardNum == 1)
                {
                    pictureBox1.ImageLocation = @"C:\images\Resources\placingbook.png";
                    Task<string> longRunningTask278=  messagedisplay("Please the Book on the Pad & Scan the Book ID ", "Green","Book");



                    // Read Inventory
                    Task<string> longRunningTask123 = UseDelay(200);
                    string rsd;
                    rsd = Inventory();


                    // Reading user area call number and Title 
                    Task<string> longRunningTask16 = UseDelay(200);
                    //button15_Click(sender, e);
                    Task<string> longRunningTask100 = Readinguserarea();

                    //// Read Password 
                    UseDelay(100);
                    Task<string> longRunningTask101 = Readpassword();
                    //button19_Click(sender, e);

                    // Read Security Status
                    Task<string> longRunningTask20 = UseDelay(200);
                    Task<string> longRunningTask25 =  checkalarm();

                    // Read TAGID

                    for (CardIndex = 0; CardIndex < CardNum; CardIndex++)
                    {
                        EPClen = daw[m];
                        sEPC = temps.Substring(m * 2 + 2, EPClen * 2);
                        m = m + EPClen + 1;
                        if (sEPC.Length != EPClen * 2)
                            return;
                        isonlistview = false;
                        for (i = 0; i < ListView1_EPC.Items.Count; i++)     
                        {
                            if (sEPC == ListView1_EPC.Items[i].SubItems[1].Text)
                            {
                                aListItem = ListView1_EPC.Items[i];
                                ChangeSubItem(aListItem, 1, sEPC);
                                isonlistview = true;
                                textBoxTID.Text = sEPC;
                                //textBoxReserve.Text = sEPC.Substring(0, 8);
                                textBoxReserve.Text = "12345678";
                            }
                        }
                        if (!isonlistview)
                        {
                            aListItem = ListView1_EPC.Items.Add((ListView1_EPC.Items.Count + 1).ToString());
                            aListItem.SubItems.Add("");
                            aListItem.SubItems.Add("");
                            aListItem.SubItems.Add("");
                            s = sEPC;
                            ChangeSubItem(aListItem, 1, s);
                            s = (sEPC.Length / 2).ToString().PadLeft(2, '0');
                            ChangeSubItem(aListItem, 2, s);
                            textBoxTID.Text = sEPC;
                            //textBoxReserve.Text = sEPC.Substring(0, 8);
                            //textBoxReserve.Text = "12345678";
                            if (!CheckBox_TID.Checked)
                            {
                                if (ComboBox_EPC1.Items.IndexOf(sEPC) == -1)
                                {
                                    //textBoxEPC.Text = sEPC;
                                    //ComboBox_EPC1.Items.Add(sEPC);
                                    //ComboBox_EPC2.Text=(sEPC);
                                    //ComboBox_EPC2A.SelectedIndex = 0;
                                    //ComboBox_EPC3.Items.Add(sEPC);
                                    //ComboBox_EPC4.Items.Add(sEPC);
                                    //ComboBox_EPC5.Items.Add(sEPC);
                                    //ComboBox_EPC6.Items.Add(sEPC);
                                }
                            }

                        }
                    }
                    textBox1.Focus();
                    return;
                }


                if (CardNum == 0)
                {
                    pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                    Task<string> longRunningTask289= messagedisplay("Item not found on the pad", "Yellow", "Books");
                     textBox1.Focus();
                    return;
                }


                if (CardNum > 1)
                {
                    pictureBox1.ImageLocation = @"C:\images\Resources\Books.png";
                    Task<string> longRunningTask296= messagedisplay("Multiple Item found , Please place only Item on the pad", "Red","Books");
                    
                    return;
                }

              

            }
            if (!CheckBox_TID.Checked)
            {
                if ((ComboBox_EPC1.Items.Count != 0))
                {
                    ComboBox_EPC1.SelectedIndex = 0;
                    //ComboBox_EPC2A.SelectedIndex = 0;
                    //ComboBox_EPC3.SelectedIndex = 0;
                    //ComboBox_EPC4.SelectedIndex = 0;
                    //ComboBox_EPC5.SelectedIndex = 0;
                    //ComboBox_EPC6.SelectedIndex = 0;
                }
            }


            fIsInventoryScan = false;
            if (fAppClosed)
                Close();
           
        }


       
        

        private void button17_Click(object sender, EventArgs e)
        {
          
                DalLib.Repositery.ImageRepositery pimageRepositery = new DalLib.Repositery.ImageRepositery();
                DalLib.Model.FileDetails TAGfileDetails = new DalLib.Model.FileDetails();
                // ImageRepositery pimageRepositery = new ImageRepositery();
                // NVRfileDetails.NVR_ID = OVDS_LPR.DeviceDeatils.GetDeviceIpValue(); // "192.168.1.132";
                // NVRfileDetails.NVR_ID = pDeviceIP;

                // NVRfileDetails.NVR_Status = pDeviceStatus;
                //for (int i = 1; i < 16; i++)
                //{
               
                    TAGfileDetails.ItemID = TagDetail.pItemID;
                    TAGfileDetails.ItemCode = TagDetail.pItemCode;
                    TAGfileDetails.BibliographicCode = TagDetail.pBibliographicCode;
                    TAGfileDetails.LocationCode = TagDetail.pLocationCode;
                TAGfileDetails.ItemTitle = TagDetail.pItemTitle;
                //NVRfileDetails.NVR_ID = "192.168.1.132";
                //NVRfileDetails.NVR_Status = 1;
                //NVRfileDetails.LocalHost_Disk_Space = "79.98876611";
                //NVRfileDetails.Cam_Status = "1";

                    int result = pimageRepositery.AddTagdetails(TAGfileDetails);
                //}
            }

        public static string updateTagdetail()
        {
            DalLib.Repositery.ImageRepositery pimageRepositery = new DalLib.Repositery.ImageRepositery();
            DalLib.Model.FileDetails TAGfileDetails = new DalLib.Model.FileDetails();
           

            TAGfileDetails.ItemID = TagDetail.pItemID;
            TAGfileDetails.ItemCode = TagDetail.pItemCode;
            TAGfileDetails.BibliographicCode = TagDetail.pBibliographicCode;
            TAGfileDetails.LocationCode = TagDetail.pLocationCode;
            TAGfileDetails.ItemTitle = TagDetail.pItemTitle;
           

            int result = pimageRepositery.AddTagdetails(TAGfileDetails);



            return ("ok");
        }

        public async Task<string> WreitePassword()
        {

            byte WordPtr, ENum;
            byte Num = 0;
            byte Mem = 0;
            byte WNum = 0;
            byte EPClength = 0;
            byte Writedatalen = 0;
            int WrittenDataNum = 0;
            string s2, str;
            byte[] CardData = new byte[320];
            byte[] writedata = new byte[230];
            if ((maskadr_textbox.Text == "") || (maskLen_textBox.Text == ""))
            {
                fIsInventoryScan = false;
                return ("False");
            }
            if (checkBox1.Checked)
                MaskFlag = 1;
            else
                MaskFlag = 0;
            Maskadr = Convert.ToByte(maskadr_textbox.Text, 16);
            MaskLen = Convert.ToByte(maskLen_textBox.Text, 16);
            //if (ComboBox_EPC2.Items.Count == 0)
            //    return;
            //if (ComboBox_EPC2.SelectedItem == null)
            //    return;
            str = ComboBox_EPC2.Text.Trim();
            if (str == "")
                return ("False");
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(ENum * 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray((str));
            //if (C_Reserve.Checked)
            //    Mem = 0;
            //if (C_EPC.Checked)
            //    Mem = 1;
            //if (C_TID.Checked)
            //    Mem = 2;
            //if (C_User.Checked)
            //    Mem = 3;

            //Edit_WordPtr.Text = "02";
            //textBox4.Text = "04";

            string vEdit_WordPtr;
            vEdit_WordPtr = "2";
            string dLength;
            dLength = "2";
            string vEdit_AccessCode2;
            vEdit_AccessCode2 = "00000000";
            string vtextBoxReserve;
            vtextBoxReserve = "12345678";

            if (vEdit_WordPtr.Trim() == "")
            {
                MessageBox.Show("Address of Tag Data is NULL", "Information");
                return ("False");
            }

            if (vtextBoxReserve.Trim() == "")
            {
                MessageBox.Show("Length of Data(Read/Block Erase) is NULL", "Information");
                return ("False");
            }



            if (Convert.ToInt32(vEdit_WordPtr, 16) + Convert.ToInt32(dLength) > 120)
                return ("False");
            if (vEdit_AccessCode2 == "")
            {
                return ("False");
            }
            WordPtr = Convert.ToByte(vEdit_WordPtr, 16);
            Num = Convert.ToByte(dLength);
            if (vEdit_AccessCode2.Length != 8)
            {
                return ("False");
            }
            fPassWord = HexStringToByteArray(vEdit_AccessCode2);
            if (vtextBoxReserve.Trim() == "")
                return ("False");
            s2 = (vtextBoxReserve.Trim());
            if (s2.Length % 4 != 0)
            {
                MessageBox.Show("The Number must be 4 times.", "Wtite");
                return ("False");
            }
            WNum = Convert.ToByte(s2.Length / 4);
            byte[] Writedata = new byte[WNum * 2];
            Writedata = HexStringToByteArray(s2);
            Writedatalen = Convert.ToByte(WNum * 2);
            //if ((checkBox_pc.Checked) && (C_EPC.Checked))
            //{
            //    WordPtr = 1;
            //    Writedatalen = Convert.ToByte(textBoxReserve.Text.Length / 2 + 2);
            //    Writedata = HexStringToByteArray(textBox_pc.Text + textBoxReserve.Text);
            //}

            Mem = 0;
            fCmdRet = StaticClassReaderB.WriteCard_G2(ref fComAdr, EPC, Mem, WordPtr, Writedatalen, Writedata, fPassWord, Maskadr, MaskLen, MaskFlag, WrittenDataNum, EPClength, ref ferrorcode, frmcomportindex);
            //AddCmdLog("Write data", "Write", fCmdRet, ferrorcode);
            if (fCmdRet == 0)
            {
                label23.BackColor = Color.LightGreen;
                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(completely write Data successfully)";

                richTextBox1.Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(completely write Data successfully)";
              
            }
            else
            {
                richTextBox1.Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(Password write fail)";

            }
                    
           
            return ("ok");
        }

        private void button18_Click(object sender, EventArgs e)
        {
            //Task<string> longRunningTask78 = WreitePassword();



            byte WordPtr, ENum;
            byte Num = 0;
            byte Mem = 0;
            byte WNum = 0;
            byte EPClength = 0;
            byte Writedatalen = 0;
            int WrittenDataNum = 0;
            string s2, str;
            byte[] CardData = new byte[320];
            byte[] writedata = new byte[230];
            if ((maskadr_textbox.Text == "") || (maskLen_textBox.Text == ""))
            {
                fIsInventoryScan = false;
                return ;
            }
            if (checkBox1.Checked)
                MaskFlag = 1;
            else
                MaskFlag = 0;
            Maskadr = Convert.ToByte(maskadr_textbox.Text, 16);
            MaskLen = Convert.ToByte(maskLen_textBox.Text, 16);
            //if (ComboBox_EPC2.Items.Count == 0)
            //    return;
            //if (ComboBox_EPC2.SelectedItem == null)
            //    return;
            str = ComboBox_EPC2.Text.Trim();
            if (str == "")
                return;
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(ENum * 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray((str));
            //if (C_Reserve.Checked)
            //    Mem = 0;
            //if (C_EPC.Checked)
            //    Mem = 1;
            //if (C_TID.Checked)
            //    Mem = 2;
            //if (C_User.Checked)
            //    Mem = 3;

            //Edit_WordPtr.Text = "02";
            //textBox4.Text = "04";

            string vEdit_WordPtr;
            vEdit_WordPtr = "2";
            string dLength;
            dLength = "2";
            string vEdit_AccessCode2;
            vEdit_AccessCode2 = "00000000";
            string vtextBoxReserve;
            vtextBoxReserve = "12345678";

            if (vEdit_WordPtr.Trim() == "")
            {
                MessageBox.Show("Address of Tag Data is NULL", "Information");
                return;
            }

            if (vtextBoxReserve.Trim() == "")
            {
                MessageBox.Show("Length of Data(Read/Block Erase) is NULL", "Information");
                return;
            }



            if (Convert.ToInt32(vEdit_WordPtr, 16) + Convert.ToInt32(dLength) > 120)
                return;
            if (vEdit_AccessCode2 == "")
            {
                return;
            }
            WordPtr = Convert.ToByte(vEdit_WordPtr, 16);
            Num = Convert.ToByte(dLength);
            if (vEdit_AccessCode2.Length != 8)
            {
                return;
            }
            fPassWord = HexStringToByteArray(vEdit_AccessCode2);
            if (vtextBoxReserve.Trim() == "")
                return;
            s2 = (vtextBoxReserve.Trim());
            if (s2.Length % 4 != 0)
            {
                MessageBox.Show("The Number must be 4 times.", "Wtite");
                return;
            }
            WNum = Convert.ToByte(s2.Length / 4);
            byte[] Writedata = new byte[WNum * 2];
            Writedata = HexStringToByteArray(s2);
            Writedatalen = Convert.ToByte(WNum * 2);
            //if ((checkBox_pc.Checked) && (C_EPC.Checked))
            //{
            //    WordPtr = 1;
            //    Writedatalen = Convert.ToByte(textBoxReserve.Text.Length / 2 + 2);
            //    Writedata = HexStringToByteArray(textBox_pc.Text + textBoxReserve.Text);
            //}

            Mem = 0;
            fCmdRet = StaticClassReaderB.WriteCard_G2(ref fComAdr, EPC, Mem, WordPtr, Writedatalen, Writedata, fPassWord, Maskadr, MaskLen, MaskFlag, WrittenDataNum, EPClength, ref ferrorcode, frmcomportindex);
            //AddCmdLog("Write data", "Write", fCmdRet, ferrorcode);
            if (fCmdRet == 0)
            {
                //ARMDISARM(1);

                label23.BackColor = Color.LightGreen;
                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(completely write Data successfully)";

                richTextBox1.Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(completely write Data successfully)";

            }
            else
            {
                richTextBox1.Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(Password write fail)";

            }


            return;

        }

        public async Task<string> Readpassword()
        {
            string tEdit_WordPtr;
            string tLength;
            tEdit_WordPtr = "02";
            tLength = "02";
            string totalreaddata;

            if (fIsInventoryScan)
                return("ok");
            //fIsInventoryScan = true;
            byte WordPtr, ENum;
            byte Num = 0;
            byte Mem = 0;
            byte EPClength = 0;
            string str;
            byte[] CardData = new byte[320];
            if ((maskadr_textbox.Text == "") || (maskLen_textBox.Text == ""))
            {
                fIsInventoryScan = false;
                return ("ok");
            }
            if (checkBox1.Checked)
                MaskFlag = 1;
            else
                MaskFlag = 0;
            Maskadr = Convert.ToByte(maskadr_textbox.Text, 16);
            MaskLen = Convert.ToByte(maskLen_textBox.Text, 16);
            if (tLength == "")
            {
                fIsInventoryScan = false;
                return ("ok");
            }
            if (ComboBox_EPC2.Text.Trim().Length == 0)
            {
                fIsInventoryScan = false;
                return ("ok");
            }

            str = ComboBox_EPC2.Text.Trim();
            //str = ComboBox_EPC2A.ToString().;
            if (str == "")
            {
                fIsInventoryScan = false;
                return ("ok");
            }
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(str.Length / 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray(str);
            if (C_Reserve.Checked)
                Mem = 0;
            if (C_EPC.Checked)
                Mem = 1;
            if (C_TID.Checked)
                Mem = 2;
            if (C_User.Checked)
                Mem = 3;
            if (Edit_AccessCode2.Text == "")
            {
                fIsInventoryScan = false;
                return ("ok");
            }
            if (Edit_WordPtr.Text == "")
            {
                fIsInventoryScan = false;
                return ("ok");
            }

            Mem = 0;

            //WordPtr = Convert.ToByte(Edit_WordPtr.Text, 16);
            //Num = Convert.ToByte(textBox4.Text);

            WordPtr = Convert.ToByte(tEdit_WordPtr, 16);
            Num = Convert.ToByte(tLength);

            if (Edit_AccessCode2.Text.Length != 8)
            {
                fIsInventoryScan = false;
                return ("ok");
            }
            fPassWord = HexStringToByteArray("00000000");
            fCmdRet = StaticClassReaderB.ReadCard_G2(ref fComAdr, EPC, Mem, WordPtr, Num, fPassWord, Maskadr, MaskLen, MaskFlag, CardData, EPClength, ref ferrorcode, frmcomportindex);
            if (fCmdRet == 0)
            {
                byte[] daw = new byte[Num * 2];
                Array.Copy(CardData, daw, Num * 2);
                listBox1.Items.Add(ByteArrayToHexString(daw));
                listBox1.SelectedIndex = listBox1.Items.Count - 1;
                //AddCmdLog("ReadData", "Read", fCmdRet);
                totalreaddata = ByteArrayToHexString(daw);
                textBoxReserve.Text = (totalreaddata);
                //textBox2.Text = totalreaddata;
                //richTextBox2.Text = totalreaddata;
            }
            if (ferrorcode != -1)
            {
                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() +
                 " 'Read' Response ErrorCode=0x" + Convert.ToString(ferrorcode, 2) +
                 "(" + GetErrorCodeDesc(ferrorcode) + ")";
                ferrorcode = -1;

                richTextBox1.Text = DateTime.Now.ToLongTimeString() +
                " 'Read' Response ErrorCode=0x" + Convert.ToString(ferrorcode, 2) +
                "(" + GetErrorCodeDesc(ferrorcode) + ")";
                ferrorcode = -1;

            }
            return ("ok");


        }




        private void button19_Click(object sender, EventArgs e)
        {
            //Task<string> longRunningTask450 = Readpassword();

            string tEdit_WordPtr;
            string tLength;
            tEdit_WordPtr = "02";
            tLength = "02";
            string totalreaddata;

            //if (fIsInventoryScan)
            //    return ;
            //fIsInventoryScan = true;
            byte WordPtr, ENum;
            byte Num = 0;
            byte Mem = 0;
            byte EPClength = 0;
            string str;
            byte[] CardData = new byte[320];
            if ((maskadr_textbox.Text == "") || (maskLen_textBox.Text == ""))
            {
                fIsInventoryScan = false;
                return ;
            }
            if (checkBox1.Checked)
                MaskFlag = 1;
            else
                MaskFlag = 0;
            Maskadr = Convert.ToByte(maskadr_textbox.Text, 16);
            MaskLen = Convert.ToByte(maskLen_textBox.Text, 16);
            if (tLength == "")
            {
                fIsInventoryScan = false;
                return ;
            }
            if (ComboBox_EPC2.Text.Trim().Length == 0)
            {
                fIsInventoryScan = false;
                return ;
            }

            str = ComboBox_EPC2.Text.Trim();
            //str = ComboBox_EPC2A.ToString().;
            if (str == "")
            {
                fIsInventoryScan = false;
                return ;
            }
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(str.Length / 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray(str);
            if (C_Reserve.Checked)
                Mem = 0;
            if (C_EPC.Checked)
                Mem = 1;
            if (C_TID.Checked)
                Mem = 2;
            if (C_User.Checked)
                Mem = 3;
            if (Edit_AccessCode2.Text == "")
            {
                fIsInventoryScan = false;
                return ;
            }
            if (Edit_WordPtr.Text == "")
            {
                fIsInventoryScan = false;
                return;
            }

            Mem = 0;

            //WordPtr = Convert.ToByte(Edit_WordPtr.Text, 16);
            //Num = Convert.ToByte(textBox4.Text);

            WordPtr = Convert.ToByte(tEdit_WordPtr, 16);
            Num = Convert.ToByte(tLength);

            if (Edit_AccessCode2.Text.Length != 8)
            {
                fIsInventoryScan = false;
                return ;
            }
            fPassWord = HexStringToByteArray("00000000");
            fCmdRet = StaticClassReaderB.ReadCard_G2(ref fComAdr, EPC, Mem, WordPtr, Num, fPassWord, Maskadr, MaskLen, MaskFlag, CardData, EPClength, ref ferrorcode, frmcomportindex);
            if (fCmdRet == 0)
            {
                byte[] daw = new byte[Num * 2];
                Array.Copy(CardData, daw, Num * 2);
                listBox1.Items.Add(ByteArrayToHexString(daw));
                listBox1.SelectedIndex = listBox1.Items.Count - 1;
                //AddCmdLog("ReadData", "Read", fCmdRet);
                totalreaddata = ByteArrayToHexString(daw);
                textBoxReserve.Text = (totalreaddata);
                //textBox2.Text = totalreaddata;
                //richTextBox2.Text = totalreaddata;
            }
            if (ferrorcode != -1)
            {
                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() +
                 " 'Read' Response ErrorCode=0x" + Convert.ToString(ferrorcode, 2) +
                 "(" + GetErrorCodeDesc(ferrorcode) + ")";
                ferrorcode = -1;

                richTextBox1.Text = DateTime.Now.ToLongTimeString() +
                " 'Read' Response ErrorCode=0x" + Convert.ToString(ferrorcode, 2) +
                "(" + GetErrorCodeDesc(ferrorcode) + ")";
                ferrorcode = -1;

            }
            return ;

        }

        private void button2_Click(object sender, EventArgs e)
        {
            timerView.Enabled = false;
            int port = Globals.RFIDREADER.pReader_COM_Port;
            fCmdRet = StaticClassReaderB.CloseSpecComPort(port);


            //Tagging log = new Tagging();
            this.Close();
           
        }

        private void button20_Click(object sender, EventArgs e)
        {
           



            //static void Main(string[] args)
            //{
                string str = "gthuu198";
                char[] array = str.ToCharArray();
                string final = "";
                string final1 = "";
            foreach (var i in array)
                {
                    string hex = String.Format("{0:X}", Convert.ToInt32(i));
                    final += hex.Insert(0, "0X") + " ";
                    final1 = final1 + hex;
                }
                final = final.TrimEnd();
                //textBox5.Text = final1.TrimEnd();
                Console.WriteLine(final);
            //}

        }
        public static string ConvertAsciitoHex(string ascitext)
        {
            try
            {
                string str = ascitext.Trim();
                char[] array = str.ToCharArray();
                string final = "";
                string final1 = "";
                foreach (var i in array)
                {
                    string hex = String.Format("{0:X}", Convert.ToInt32(i));
                    final += hex.Insert(0, "0X") + " ";
                    final1 = final1 + hex;
                }
                final = final.TrimEnd();
                return final1;
            }
            
            catch (Exception ex) { Console.WriteLine(ex.Message); }

            return string.Empty;
        }


        public static string ConvertHexTOASCII(String hexString)
        {
            try
            {
                string ascii = string.Empty;

                for (int i = 0; i < hexString.Length; i += 2)
                {
                    String hs = string.Empty;

                    hs = hexString.Substring(i, 2);
                    if (hs != "FF" )
                    {
                        uint decval = System.Convert.ToUInt32(hs, 16);
                        char character = System.Convert.ToChar(decval);
                        ascii += character;
                    }
                   
                }

                return ascii;
            }
            catch (Exception ex) { Console.WriteLine(ex.Message); }

            return string.Empty;
        }

        private void button4_Click(object sender, EventArgs e)
        {

        }

        public async Task<string> checkalarm()
        {

            //cleartxt();
            //clearlabel();
            //textBox1.Focus();
            //textBox1.BackColor = Color.AliceBlue;

            string rsd;
            rsd = Inventory();

            if  ( (textBox5.Text.ToString().Length) >= 2 )
          {

                Int32 Astart = 0;
                Int32 Aend = 0;
                Astart = int.Parse(UHF_RRU18_Tagging.Globals.TagDetail.pARMvalue_Slength.ToString().Trim());
                Aend = int.Parse(UHF_RRU18_Tagging.Globals.TagDetail.pARMvalue_Elength.ToString().Trim());
                string Amval = textBox5.Text.ToString().Trim().Substring(Astart, Aend);

                ///  Check AFI Value
                if (Amval == UHF_RRU18_Tagging.Globals.TagDetail.AFI_DISARM.Trim())
                {
                    fCmdRet = 1;
                }
                else if (Amval == UHF_RRU18_Tagging.Globals.TagDetail.AFI_Arm.Trim())
                {
                    fCmdRet = 0;
                }

                /// End

                if (Globals.Tagconfig.pAFI_EAS_BOTH == "EAS")
                {


                    // Check for EAS

                    fCmdRet = StaticClassReaderB.CheckEASAlarm_G2(ref fComAdr, ref ferrorcode, frmcomportindex);
                    if (fCmdRet == 0)
                    {
                        StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + " 'Check EAS Alarm'Command Response=0x00" +
                                 "(EAS alarm detected)";
                        Label_Alarm.ForeColor = Color.Red;
                        pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                        Task<string> longRunningTask263 = messagedisplay(" EAS Alarm On", "Green", "Tick");                  //v2.1 add
                    }
                    else
                    {
                        Label_Alarm.ForeColor = Color.Green;
                        pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                        Task<string> longRunningTask296 = messagedisplay("EAS Alarm Off", "Green", "Tick");
                        //v2.1 add
                        //AddCmdLog("CheckEASAlarm_G2", "Check EAS Alarm", fCmdRet);
                    }

                }
                else if (Globals.Tagconfig.pAFI_EAS_BOTH == "AFI")
                {

                    if (fCmdRet == 0)
                    {
                        StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + " 'Check EAS Alarm'Command Response=0x00" +
                                 "(EAS alarm detected)";
                        Label_Alarm.ForeColor = Color.Red;
                        pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                        Task<string> longRunningTask263 = messagedisplay(" EAS Alarm On", "Green", "Tick");                  //v2.1 add
                    }
                    else
                    {
                        Label_Alarm.ForeColor = Color.Green;
                        pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                        Task<string> longRunningTask296 = messagedisplay("EAS Alarm Off", "Green", "Tick");
                        //v2.1 add
                        //AddCmdLog("CheckEASAlarm_G2", "Check EAS Alarm", fCmdRet);
                    }


                }

                else if (Globals.Tagconfig.pAFI_EAS_BOTH == "AFI_EAS")
                {


                    fCmdRet = StaticClassReaderB.CheckEASAlarm_G2(ref fComAdr, ref ferrorcode, frmcomportindex);
                    if (fCmdRet == 0)
                    {
                        StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + " 'Check EAS Alarm'Command Response=0x00" +
                                 "(EAS alarm detected)";
                        Label_Alarm.ForeColor = Color.Red;
                        pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                        Task<string> longRunningTask263 = messagedisplay(" EAS Alarm On", "Green", "Tick");                  //v2.1 add
                    }
                    else
                    {
                        Label_Alarm.ForeColor = Color.Green;
                        pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                        Task<string> longRunningTask296 = messagedisplay("EAS Alarm Off", "Green", "Tick");
                        //v2.1 add
                        //AddCmdLog("CheckEASAlarm_G2", "Check EAS Alarm", fCmdRet);
                    }

                }

            }
            return "Task Complete";

            //if (fAppClosed)
            //    Close();

        }

        public async Task<string> EPCdata()
        {

            string barcodecallnumber;


            barcodecallnumber = (textBox1.Text.Trim()) +'|'+  (textBox2.Text.Trim());
            

            if (barcodecallnumber.Length > 26 )
          
            {

                barcodecallnumber = barcodecallnumber.Substring(0, 26);
                textBox11.Text = barcodecallnumber;

            }
            else
            {
                textBox11.Text = barcodecallnumber;

            }

            return "Task Complete";
        }

        private bool  AFI_DISARM()
        {
            byte WordPtr, ENum;
            byte Num = 0;
            byte Mem = 0;
            byte WNum = 0;
            byte EPClength = 0;
            byte Writedatalen = 0;
            int WrittenDataNum = 0;
            string s2, str;
            byte[] CardData = new byte[320];
            byte[] writedata = new byte[230];
            textBox5.Text= string.Empty;
            // string Edit_WriteData = Globals.TagDetail.AFI_Arm;
            //  string Edit_WriteData = Globals.TagDetail.AFI_DISARM;


            string rsd;
            rsd = Inventory();




            string Edit_WriteData = Globals.TagDetail.AFIVAL;
            string tEdit_WordPtr = Globals.Tagconfig.pAFIBLOCK;
            //// string tlenghtofData = "4";
            string tlenghtofData = "1";
            string tfPassWord = "00000000";


            if ((maskadr_textbox.Text == "") || (maskLen_textBox.Text == ""))
            {
                fIsInventoryScan = false;
                return fIsInventoryScan;
            }
            if (checkBox1.Checked)
                MaskFlag = 1;
            else
                MaskFlag = 0;


            Maskadr = Convert.ToByte(maskadr_textbox.Text, 16);
            MaskLen = Convert.ToByte(maskLen_textBox.Text, 16);
            //////if (ComboBox_EPC2.Items.Count == 0)
            //////    return;
            //////if (ComboBox_EPC2.SelectedItem == null)
            //////    return;
            //////str = ComboBox_EPC2.SelectedItem.ToString();
            //////if (str == "")
            //////    return;
             //str = "3030303137307C3030362041445300000000FFFFFFFFFFFFFFFF";
            str = textBox5.Text.Trim();
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(ENum * 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray(str);
            if (C_Reserve.Checked)
                Mem = 0;
            if (C_EPC.Checked)
                Mem = 1;
            if (C_TID.Checked)
                Mem = 2;
            if (C_User.Checked)
                Mem = 3;

            Mem = 1;
            if (tEdit_WordPtr == "")
            {
                MessageBox.Show("Address of Tag Data is NULL", "Information");
                return fIsInventoryScan;
            }
            if (tlenghtofData == "")
            {
                MessageBox.Show("Length of Data(Read/Block Erase) is NULL", "Information");
                return fIsInventoryScan;
            }
            if (Convert.ToInt32(tEdit_WordPtr, 16) + Convert.ToInt32(tlenghtofData) > 120)
                return fIsInventoryScan;
            if (Edit_AccessCode2.Text == "")
            {
                return fIsInventoryScan;
            }
            WordPtr = Convert.ToByte(tEdit_WordPtr, 16);
            Num = Convert.ToByte(tlenghtofData);
            if (Edit_AccessCode2.Text.Length != 8)
            {
                return fIsInventoryScan;
            }
            fPassWord = HexStringToByteArray(tfPassWord);
            if (Edit_WriteData == "")
                return fIsInventoryScan;
            s2 = Edit_WriteData;
            if (s2.Length % 4 != 0)
            {
                MessageBox.Show("The Number must be 4 times.", "Wtite");
                return fIsInventoryScan;
            }


            WNum = Convert.ToByte(s2.Length / 4);
            byte[] Writedata = new byte[WNum * 2];
            Writedata = HexStringToByteArray(s2);
            Writedatalen = Convert.ToByte(WNum * 2);
            if ((checkBox_pc.Checked) && (C_EPC.Checked))
            {
                WordPtr = 1;
                Writedatalen = Convert.ToByte(Edit_WriteData.Length / 2 + 2);
                Writedata = HexStringToByteArray(textBox_pc.Text + Edit_WriteData);
            }
            fCmdRet = StaticClassReaderB.WriteCard_G2(ref fComAdr, EPC, Mem, WordPtr, Writedatalen, Writedata, fPassWord, Maskadr, MaskLen, MaskFlag, WrittenDataNum, EPClength, ref ferrorcode, frmcomportindex);
            //////AddCmdLog("Write data", "Write", fCmdRet, ferrorcode);
            if (fCmdRet == 0)
            {
                Task<string> longRunningTask = checkalarm();
                return true; 
                StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + "'Write'Command Response=0x00" +
                     "(completely write Data successfully)";
            }
            return true;
        }





        public string ARMDISARM(int stat)
        {

            byte EPClength = 0;
            byte EAS = 0;
            byte ENum;
            string str;
            string vpass;
            string vEPCArm;
            int setEAS = stat;

            string rsd;
           rsd =  Inventory();

            
            vpass = "12345678";
            vEPCArm = (ComboBox_EPC2.Text.Trim());
            //vEPCArm = ConvertAsciitoHex(textBoxEPC.Text.Trim());
            if (vpass.Length < 8)
            {
                MessageBox.Show("Access Password Less Than 8 digit!Please input again!", "Information");
                return "Task Complete";
            }
            
            str = vEPCArm.ToString();
            if (str == "")
                return "Task Complete";
            ENum = Convert.ToByte(str.Length / 4);
            EPClength = Convert.ToByte(str.Length / 2);
            byte[] EPC = new byte[ENum];
            EPC = HexStringToByteArray(str);
            fPassWord = HexStringToByteArray(vpass);
            if (setEAS == 1)
                EAS = 1;
            else
                EAS = 0;
            fCmdRet = StaticClassReaderB.SetEASAlarm_G2(ref fComAdr, EPC, fPassWord, Maskadr, MaskLen, MaskFlag, EAS, EPClength, ref ferrorcode, frmcomportindex);
            //AddCmdLog("SetEASAlarm_G2", "Alarm Setting", fCmdRet);     //v2.1 change
            if (fCmdRet == 0)
            {
                label29.BackColor = Color.LightGreen;
                if (EAS == 1) //v2.1 add
                {
                    StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + " 'Alarm Setting'Command Response=0x00" +
                              "(Set EAS Alarm successfully)";
                    Label_Alarm.ForeColor = Color.Red;
                    pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                    Task<string> longRunningTask210 = messagedisplay("Set EAS Alarm successfully", "Green", "Tick");
                   
                }

                else
                {
                    StatusBar1.Panels[0].Text = DateTime.Now.ToLongTimeString() + " 'Alarm Setting'Command Response=0x00" +
                              "(Clear EAS Alarm successfully)";
                    Label_Alarm.ForeColor = Color.Green;
                    pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                    Task<string> longRunningTask20 = messagedisplay("Clear EAS Alarm successfully", "Green", "Tick");
                   
                }

            }
            return "Task Complete";
        }

        public async Task<string> messagedisplay(string txtmsg, string alert,string imgn)
        {
            if (alert == "Red")

            {
                //pictureBox1.ImageLocation = @"C:\images\Resources\into.png";
                richTextBox1.ForeColor = Color.White;
                richTextBox1.BackColor = Color.Red;
                richTextBox1.SelectionFont = new Font("Arial", 12, FontStyle.Bold);
                richTextBox1.Font = new Font(richTextBox1.Font.FontFamily, 20, richTextBox1.Font.Style);
                //Clipboard.SetImage(Image.FromFile("D:\\ABDA\\RFID\\UHF\\DeskTopReader\\Tagging_UHF\\UHF_RRU18_Tagging\\UHF_RRU18_Tagging\\Resources\\into.png"));
                richTextBox1.Paste();
                richTextBox1.Text = txtmsg;

                
            }
            else if (alert == "Green")
            {
                //pictureBox1.ImageLocation = @"C:\images\Resources\Tick.png";
                richTextBox1.ForeColor = Color.White;
                richTextBox1.BackColor = Color.Green;
                richTextBox1.SelectionFont = new Font("Arial", 12, FontStyle.Bold);
                richTextBox1.Font = new Font(richTextBox1.Font.FontFamily, 20, richTextBox1.Font.Style);
                //Clipboard.SetImage(Image.FromFile("D:\\ABDA\\RFID\\UHF\\DeskTopReader\\Tagging_UHF\\UHF_RRU18_Tagging\\UHF_RRU18_Tagging\\Resources\\into.png"));
                richTextBox1.Paste();
                richTextBox1.Text = txtmsg;

            }
            else if (alert == "White")
            {
                //pictureBox1.ImageLocation = @"C:\images\Resources\Redbook.png";
                richTextBox1.ForeColor = Color.Black;
                richTextBox1.BackColor = Color.White;
                richTextBox1.SelectionFont = new Font("Arial", 12, FontStyle.Bold);
                richTextBox1.Font = new Font(richTextBox1.Font.FontFamily, 20, richTextBox1.Font.Style);
                //Clipboard.SetImage(Image.FromFile("D:\\ABDA\\RFID\\UHF\\DeskTopReader\\Tagging_UHF\\UHF_RRU18_Tagging\\UHF_RRU18_Tagging\\Resources\\into.png"));
                richTextBox1.Paste();
                richTextBox1.Text = txtmsg;
            }


            else if (alert == "Yellow")
            {
                //pictureBox1.ImageLocation = @"C:\images\Resources\Redbook.png";
                richTextBox1.ForeColor = Color.Black;
                richTextBox1.BackColor = Color.LightGoldenrodYellow;
                richTextBox1.SelectionFont = new Font("Arial", 12, FontStyle.Bold);
                richTextBox1.Font = new Font(richTextBox1.Font.FontFamily, 20, richTextBox1.Font.Style);
                //Clipboard.SetImage(Image.FromFile("D:\\ABDA\\RFID\\UHF\\DeskTopReader\\Tagging_UHF\\UHF_RRU18_Tagging\\UHF_RRU18_Tagging\\Resources\\into.png"));
                richTextBox1.Paste();
                richTextBox1.Text = txtmsg;
            }


            return "Task Complete";


        }

        public string cleartxt()
        {
            //textBox1.Text = "";
            textBoxTID.Text = "";
            textBoxEPC.Text = "";
            textBoxReserve.Text = "";
            richTextBox2.Text = "";
            textBox2.Text = "";
            textBox_Target.Text = "";
            richTextBox1.Text = "";
            textBoxEPC.Text = "";
            textBox5.Text=string.Empty;
           
            Label_Alarm.ForeColor = Color.LightGray;
            return "Task Complete";
        }

        public string clearlabel()
        {
            //textBox1.Text = "";
            label23.BackColor = Color.White;
            label25.BackColor = Color.White;
            label26.BackColor = Color.White;
            label27.BackColor = Color.White;
            label29.BackColor = Color.White;         
            Label_Alarm.ForeColor = Color.LightGray;
            richTextBox1.BackColor = Color.White;
          //  pictureBox1.Image = null;
            return "Task Complete";
        }

        private void button6_Click_1(object sender, EventArgs e)
        {

        }

        private void button10_Click_1(object sender, EventArgs e)
        {
            if (Globals.Tagconfig.pAFI_EAS_BOTH == "EAS")

            {
                LogHelper.Info($" Security On: {textBoxEPC.Text}");
                ARMDISARM(1);
            } 
            else if (Globals.Tagconfig.pAFI_EAS_BOTH == "AFI")
            {
                LogHelper.Info($" Security On: {textBoxEPC.Text}");
                Globals.TagDetail.AFIVAL = Globals.TagDetail.AFI_Arm;
                AFI_DISARM();
            }
            else if (Globals.Tagconfig.pAFI_EAS_BOTH == "AFI_EAS")
            {
                LogHelper.Info($" Security On: {textBoxEPC.Text}");
                Globals.TagDetail.AFIVAL = Globals.TagDetail.AFI_Arm;
                ARMDISARM(1);
            }
        
           
        }

        private void button11_Click_1(object sender, EventArgs e)
        {
            if (Globals.Tagconfig.pAFI_EAS_BOTH == "EAS")
            {
                LogHelper.Info($" Security Off: {textBoxEPC.Text}");
                ARMDISARM(0);
            }
            else if (Globals.Tagconfig.pAFI_EAS_BOTH == "AFI")
            {
                LogHelper.Info($" Security Off: {textBoxEPC.Text}");
                Globals.TagDetail.AFIVAL = Globals.TagDetail.AFI_DISARM;
                AFI_DISARM();
            }
            else if (Globals.Tagconfig.pAFI_EAS_BOTH == "AFI_EAS")
            {
                LogHelper.Info($" Security Off: {textBoxEPC.Text}");
                Globals.TagDetail.AFIVAL = Globals.TagDetail.AFI_DISARM;
                ARMDISARM(0);
            }
        }




        private void button12_Click_1(object sender, EventArgs e)
        {
            Task<string> longRunningTask = checkalarm();
        }

        private void textBox1_KeyPress_1(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == Convert.ToChar(Keys.Enter))
            {
                button9_Click(sender, e);
            }
        }

        private void label23_Click(object sender, EventArgs e)
        {
            Task<string> longRunningTask78 = WreitePassword();
        }

        private void label29_Click(object sender, EventArgs e)
        {
            //Task<string> longRunningTask = ARMDISARM(1);
            ARMDISARM(1);
        }

        private void button20_Click_1(object sender, EventArgs e)
        {
            cleartxt();
            clearlabel();
            textBox1.Focus();
            textBox1.BackColor = Color.AliceBlue;
           
        }

        private void button21_Click(object sender, EventArgs e)

        {

            Cursor.Current = Cursors.WaitCursor;

            SIPITEMINFO();

            Cursor.Current = Cursors.Default;

            // SIP2Message.SIP_Socket mySIP = new SIP2Message.SIP_Socket();

            Boolean Sconnection;

            //Sconnection = client.sip_connect(Globals.SIP2.pSIP2_IP, Globals.SIP2.pSIP2_Port, Globals.SIP2.pSIP2_Login_ID, Globals.SIP2.pSIP2_Login_Password);

            //if (Sconnection)
            //{
            //    label1.Text = "Connected";
            //}
            //else
            //{
            //    label1.Text = "Fail";
            //}

            //if (Globals.SIP2.pSIP2_Login_Yes_No == "YES")
            // {
            //    SC_Login.UIDAlgorithm = 0.ToString();
            //    SC_Login.PWDAlgorithm = 0.ToString();
            //    // 'SC_Login.LoginUserID = "SCIRC"
            //    // SC_Login.LoginUserID = "RFID_SOTAS"
            //    // '            SC_Login.LoginUserID = "21995800211704"
            //    // SC_Login.LoginPassword = "7Rn8c&t3n&si"

            //    SC_Login.LoginUserID = "miatsbg";
            //    // SC_Login.LoginUserID = "21995800211704"
            //    SC_Login.LoginPassword = "rfidgate2024";
            //    SC_Login.LocationCode = "KOHA";
            //    bool logstatus;

            //    logstatus = (bool)client.Login(SC_Login, ref ACS_Login);
            //}

            //bool bacstatus=false;
            //bacstatus= SIPACSSTATUS();


        }


        public bool SIPLogin()
        {


            try
            {

                // Boolean Sconnection;

                SIPconnection = client.sip_connect(Globals.SIP2.pSIP2_IP, Globals.SIP2.pSIP2_Port, Globals.SIP2.pSIP2_Login_ID, Globals.SIP2.pSIP2_Login_Password);

                if (SIPconnection)
                {
                    label32.Text = "Connected";
                }
                else
                {
                    label32.Text = "Fail";

                }


                SC_Login.UIDAlgorithm = 0.ToString();
                SC_Login.PWDAlgorithm = 0.ToString();
                // 'SC_Login.LoginUserID = "SCIRC"
                // SC_Login.LoginUserID = "RFID_SOTAS"
                // '            SC_Login.LoginUserID = "21995800211704"
                // SC_Login.LoginPassword = "7Rn8c&t3n&si"

                SC_Login.LoginUserID = Globals.SIP2.pSIP2_Login_ID;
                // SC_Login.LoginUserID = "21995800211704"
                SC_Login.LoginPassword = Globals.SIP2.pSIP2_Login_Password;
                SC_Login.LocationCode = "KOHA";
             
                bool logstatus;
                logstatus = (bool)client.Login(SC_Login, ref ACS_Login);


                return logstatus;


            }
            catch (Exception e)
            {
                SIPconnection=false;    
                return false;
                Console.WriteLine(e);
            }
            finally
            {
               
                Console.WriteLine("Finally block is executed");
            }


        }


        public  bool SIPACSSTATUS()
        {


            try
            {

                //Boolean Sconnection;

                //Sconnection = client.sip_connect(Globals.SIP2.pSIP2_IP, Globals.SIP2.pSIP2_Port, Globals.SIP2.pSIP2_Login_ID, Globals.SIP2.pSIP2_Login_Password);

                //if (Sconnection)
                //{
                //    label1.Text = "Connected";
                //}
                //else
                //{
                //    label1.Text = "Fail";

                //}


                SC_SCStatus.StatusCode = SIP2Message.SIPtype.Enum_StatusCode.escSCunitIsOK;
                SC_SCStatus.MaxPrintWidth = 100;
                SC_SCStatus.ProtocolVersion = "2.00";


                bool acsstatus;
                acsstatus = (bool)client.SC_Status(SC_SCStatus, ref ACS_Status);

                if ((acsstatus) == true)
                {
                    //textBox1.Text = ACS_Status.InstitutionID.ToString();
                    //textBox2.Text = ACS_Status.ProtocolVersion.ToString();
                    //textBox3.Text = ACS_Status.CheckinOK.ToString();
                    //textBox4.Text = ACS_Status.ScreenMessage.ToString();
                    return true;
                }


            }
            catch (Exception e)
            {
               return false;
                Console.WriteLine(e);
            }
            finally
            {

                Console.WriteLine("Finally block is executed");
            }

            return false;
        }



        public void SIPITEMINFOWITHLOGIN()
         {


            try
            {
                Boolean Sconnection;

                //Sconnection = client.sip_connect(Globals.SIP2.pSIP2_IP, Globals.SIP2.pSIP2_Port, Globals.SIP2.pSIP2_Login_ID, Globals.SIP2.pSIP2_Login_Password);

                //if (Sconnection)
                //{
                //    label1.Text = "Connected";
                //}
                //else
                //{
                //    label1.Text = "Fail";

                //}
                //// Login

                //Boolean Sconnection;

                Sconnection = client.sip_connect(Globals.SIP2.pSIP2_IP, Globals.SIP2.pSIP2_Port, Globals.SIP2.pSIP2_Login_ID, Globals.SIP2.pSIP2_Login_Password);

                if (Sconnection)
                {
                    label32.Text = "Connected";
                    label32.BackColor = Color.Green;
                    SIPconnection=true; 
                    if (Globals.SIP2.pSIP2_Login_Yes_No == "YES")
                    {
                        SC_Login.UIDAlgorithm = 0.ToString();
                        SC_Login.PWDAlgorithm = 0.ToString();
                        // 'SC_Login.LoginUserID = "SCIRC"
                        // SC_Login.LoginUserID = "RFID_SOTAS"
                        // '            SC_Login.LoginUserID = "21995800211704"
                        // SC_Login.LoginPassword = "7Rn8c&t3n&si"

                        SC_Login.LoginUserID = Globals.SIP2.pSIP2_Login_ID;
                        // SC_Login.LoginUserID = "21995800211704"
                        SC_Login.LoginPassword = Globals.SIP2.pSIP2_Login_Password;
                        SC_Login.LocationCode = "EKMS";
                        bool logstatus;

                        logstatus = (bool)client.Login(SC_Login, ref ACS_Login);





                        // End

                        // Item Information


                        SC_ItemInformation.TransactionDate = DateTime.Now;
                        SC_ItemInformation.InstitutionID = "";
                        SC_ItemInformation.ItemIdentifier = textBox1.Text.Trim();
                        SC_ItemInformation.TerminalPassword = "";



                        bool acsstatus;
                        acsstatus = (bool)client.SC_ItemInformation(SC_ItemInformation, ref ACS_ItemInformation);

                        if (acsstatus == true && ACS_ItemInformation.TitleIdentifier.ToString() != null)
                        {
                            //textBox1.Text = ACS_ItemInformation.ItemIdentifier.ToString();
                            //textBox2.Text = ACS_ItemInformation.ItemProperties.ToString();




                            if (ACS_ItemInformation.ItemProperties.ToString().Trim().Length >= 0 && ACS_ItemInformation.ItemProperties.ToString().Trim().Length <= Globals.Tagconfig.pCallnumberLength)
                            {
                                textBox2.Text = ACS_ItemInformation.ItemProperties.ToString().Trim();
                            }
                            else
                            {
                                textBox2.Text = ACS_ItemInformation.ItemProperties.ToString().Trim().Substring(0, Globals.Tagconfig.pCallnumberLength);
                            }

                            if (ACS_ItemInformation.TitleIdentifier.ToString().Length >= 0 && ACS_ItemInformation.TitleIdentifier.ToString().Length <= Globals.Tagconfig.pTitleLength)
                            {
                                richTextBox2.Text = ACS_ItemInformation.TitleIdentifier.ToString().Trim();
                            }
                            else
                            {
                                richTextBox2.Text = ACS_ItemInformation.TitleIdentifier.ToString().Trim().Substring(0, Globals.Tagconfig.pTitleLength);
                            }


                            //textBox2.Text = ACS_ItemInformation.ItemProperties.ToString();  
                            //richTextBox2.Text = ACS_ItemInformation.TitleIdentifier.ToString();


                            pictureBox1.ImageLocation = @"C:\images\Resources\keypad.png";
                            Task<string> longRunningTask250 = messagedisplay("Place the Book on the Pad & Scan Barcode", "White", "esc");
                            string rsd;
                            rsd = Tagini();
                            button13.Focus();
                            button13.BackColor = Color.Aqua;
                            ActiveControl = button13;

                        } else
                        {

                            pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                            Task<string> longRunningTask260 = messagedisplay("Item not in the collection or Record not Completed", "Red", "exp");


                        }
                    }
                    else
                    {
                        SC_SCStatus.StatusCode = SIP2Message.SIPtype.Enum_StatusCode.escSCunitIsOK;
                        SC_SCStatus.MaxPrintWidth = 100;
                        SC_SCStatus.ProtocolVersion = "2.00";


                        bool acsstatus;
                        acsstatus = (bool)client.SC_Status(SC_SCStatus, ref ACS_Status);

                        if ((acsstatus) == true)
                        {
                            //textBox1.Text = ACS_Status.InstitutionID.ToString();
                            //textBox2.Text = ACS_Status.ProtocolVersion.ToString();
                            //textBox3.Text = ACS_Status.CheckinOK.ToString();
                            //textBox4.Text = ACS_Status.ScreenMessage.ToString();
                           // return true;
                        }



                    }
                }
                else
                {

                    pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                    Task<string> longRunningTask260 = messagedisplay("SIP2 Connection Fail", "Red", "exp");


                    label32.Text = "Fail";
                    label32.BackColor = Color.Red;
                }

             

            }
            catch (Exception e)
            {
                // return false;
                Console.WriteLine(e);
            }
            finally
            {
               // client.sip_disconnect();
                Console.WriteLine("Finally block is executed");
            }


        }

        public void SIPITEMINFO()
        {


            try
            {
               // Boolean Sconnection;

                //Sconnection = client.sip_connect(Globals.SIP2.pSIP2_IP, Globals.SIP2.pSIP2_Port, Globals.SIP2.pSIP2_Login_ID, Globals.SIP2.pSIP2_Login_Password);

                //if (Sconnection)
                //{
                //    label1.Text = "Connected";
                //}
                //else
                //{
                //    label1.Text = "Fail";

                //}
                //// Login

                //Boolean Sconnection;

              //  Sconnection = client.sip_connect(Globals.SIP2.pSIP2_IP, Globals.SIP2.pSIP2_Port, Globals.SIP2.pSIP2_Login_ID, Globals.SIP2.pSIP2_Login_Password);

                if (SIPconnection)
                {
                    //label32.Text = "Connected";
                    //label32.BackColor = Color.Green;

                    //if (Globals.SIP2.pSIP2_Login_Yes_No == "YES")
                    //{
                    //    SC_Login.UIDAlgorithm = 0.ToString();
                    //    SC_Login.PWDAlgorithm = 0.ToString();
                    //    // 'SC_Login.LoginUserID = "SCIRC"
                    //    // SC_Login.LoginUserID = "RFID_SOTAS"
                    //    // '            SC_Login.LoginUserID = "21995800211704"
                    //    // SC_Login.LoginPassword = "7Rn8c&t3n&si"

                    //    SC_Login.LoginUserID = Globals.SIP2.pSIP2_Login_ID;
                    //    // SC_Login.LoginUserID = "21995800211704"
                    //    SC_Login.LoginPassword = Globals.SIP2.pSIP2_Login_Password;
                    //    SC_Login.LocationCode = "EKMS";
                    //    bool logstatus;

                    //    logstatus = (bool)client.Login(SC_Login, ref ACS_Login);





                        // End

                        // Item Information

                        SC_ItemInformation.TransactionDate = DateTime.Now;
                        SC_ItemInformation.InstitutionID = "";
                        SC_ItemInformation.ItemIdentifier = textBox1.Text.Trim();
                        SC_ItemInformation.TerminalPassword = "";



                        bool acsstatus;
                        acsstatus = (bool)client.SC_ItemInformation(SC_ItemInformation, ref ACS_ItemInformation);

                        if (acsstatus == true && ACS_ItemInformation.TitleIdentifier.ToString() != null)
                        {
                            //textBox1.Text = ACS_ItemInformation.ItemIdentifier.ToString();
                            //textBox2.Text = ACS_ItemInformation.ItemProperties.ToString();




                            if (ACS_ItemInformation.ItemProperties.ToString().Trim().Length >= 0 && ACS_ItemInformation.ItemProperties.ToString().Trim().Length <= Globals.Tagconfig.pCallnumberLength)
                            {
                                textBox2.Text = ACS_ItemInformation.ItemProperties.ToString().Trim();
                            }
                            else
                            {
                                textBox2.Text = ACS_ItemInformation.ItemProperties.ToString().Trim().Substring(0, Globals.Tagconfig.pCallnumberLength);
                            }

                            if (ACS_ItemInformation.TitleIdentifier.ToString().Length >= 0 && ACS_ItemInformation.TitleIdentifier.ToString().Length <= Globals.Tagconfig.pTitleLength)
                            {
                                richTextBox2.Text = ACS_ItemInformation.TitleIdentifier.ToString().Trim();
                            }
                            else
                            {
                                richTextBox2.Text = ACS_ItemInformation.TitleIdentifier.ToString().Trim().Substring(0, Globals.Tagconfig.pTitleLength);
                            }


                            //textBox2.Text = ACS_ItemInformation.ItemProperties.ToString();  
                            //richTextBox2.Text = ACS_ItemInformation.TitleIdentifier.ToString();


                            pictureBox1.ImageLocation = @"C:\images\Resources\keypad.png";
                            Task<string> longRunningTask250 = messagedisplay("Place the Book on the Pad & Scan Barcode", "White", "esc");
                            string rsd;
                                rsd = Tagini();
                            button13.Focus();
                            button13.BackColor = Color.Aqua;
                            ActiveControl = button13;

                        }
                        else
                        {
                        SIPconnection = false;
                        pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                            Task<string> longRunningTask260 = messagedisplay("Item not in the collection or Record not Completed", "Red", "exp");


                        }
                //    }
                //    else
                //    {
                //        SC_SCStatus.StatusCode = SIP2Message.SIPtype.Enum_StatusCode.escSCunitIsOK;
                //        SC_SCStatus.MaxPrintWidth = 100;
                //        SC_SCStatus.ProtocolVersion = "2.00";


                //        bool acsstatus;
                //        acsstatus = (bool)client.SC_Status(SC_SCStatus, ref ACS_Status);

                //        if ((acsstatus) == true)
                //        {
                //            //textBox1.Text = ACS_Status.InstitutionID.ToString();
                //            //textBox2.Text = ACS_Status.ProtocolVersion.ToString();
                //            //textBox3.Text = ACS_Status.CheckinOK.ToString();
                //            //textBox4.Text = ACS_Status.ScreenMessage.ToString();
                //            // return true;
                //        }



                //    }
                }
                else
                {

                    pictureBox1.ImageLocation = @"C:\images\Resources\escla.png";
                    Task<string> longRunningTask260 = messagedisplay("SIP2 Connection Fail", "Red", "exp");
                    SIPconnection = false;

                    label32.Text = "Fail";
                    label32.BackColor = Color.Red;
                }



            }
            catch (Exception e)
            {
                // return false;
                Console.WriteLine(e);
            }
            finally
            {
                // client.sip_disconnect();
                Console.WriteLine("Finally block is executed");
            }


        }






        private void button22_Click(object sender, EventArgs e)
        {
            client.sip_disconnect();
        }

        private void Tagging_Close(object sender, FormClosingEventArgs e)
        {
            client.sip_disconnect();
        }

        private void textBoxTID_TextChanged(object sender, EventArgs e)
        {

        }

        private void textBoxEPC_TextChanged(object sender, EventArgs e)
        {

        }
    }

}
