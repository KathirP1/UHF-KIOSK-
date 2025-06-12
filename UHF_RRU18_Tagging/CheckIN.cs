using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SIP2Message;
using static SIP2Message.SIPtype;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using System.Configuration;
using System.Collections;
using ReaderB;
using static UHF_RRU18_Tagging.Globals;

namespace UHF_RRU18_Tagging
{
    public partial class CheckIN : Form
    {
         SIP_Socket client = new SIP_Socket();

        SIP2Message.SIPtype.T_SC_Checkin t_SC_Checkin;
        SIP2Message.SIPtype.T_ACS_Checkin t_ACS_Checkin;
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





        public CheckIN()
        {
            InitializeComponent();
        }


        private void Checkin_Load(object sender, EventArgs e)
        {
            string rs = "ok";
            string rs1 = "ok";
            rs = Readconfig();
            rs1 = SIPconfig();
            //OpenPort_Click(sender, e);
            //pictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
            //label4.Text = "Security \n Arm DisArm";
            ActiveControl = textBox1;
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

        //private void OpenPort_Click(object sender, EventArgs e)
        //{
        //    int port = Convert.ToInt32(Globals.RFIDREADER.pReader_COM_Port);
        //    // Station-1
        //    //int port = 5;
        //    // Station 2
        //    //int port = 4;

        //    int openresult, i;
        //    openresult = 30;
        //    string temp;
        //    //temp = ComboBox_COM.SelectedItem.ToString();
        //    //temp = temp.Trim();
        //    //port = Convert.ToInt32(temp.Substring(3, temp.Length - 3));

        //    Task<string> longRunningTask = messagedisplay("Communication Error Please Click the COM Button ", "Red", "Recovery");
        //    pictureBox1.ImageLocation = @"C:\images\Resources\Hardware_S1.png";





        //    for (i = 6; i >= 0; i--)
        //    {
        //        fBaud = Convert.ToByte(i);
        //        if (fBaud == 3)
        //            continue;
        //        openresult = StaticClassReaderB.OpenComPort(port, ref fComAdr, fBaud, ref frmcomportindex);
        //        fOpenComIndex = frmcomportindex;
        //        if (openresult == 0x35)
        //        {
        //            Task<string> longRunningTask212 = messagedisplay("Communication Error Please Click the COM Button ", "Red", "Recovery");
        //            pictureBox1.ImageLocation = @"C:\images\Resources\Hardware_S1.png";
        //            MessageBox.Show("COM Opened", "Information");
        //            return;
        //        }
        //        if (openresult == 0)
        //        {
        //            ComOpen = true;

        //            Task<string> longRunningTask213 = messagedisplay("Place the Book on the pad & Scan Barcode", "White", "Recovery");
        //            pictureBox1.ImageLocation = @"C:\images\Resources\placingbook.png";

        //            button5_Click(sender, e);
        //            if (fBaud > 3)
        //            {
        //                ComboBox_baud.SelectedIndex = Convert.ToInt32(fBaud - 2);
        //            }
        //            else
        //            {
        //                ComboBox_baud.SelectedIndex = Convert.ToInt32(fBaud);
        //            }
        //            if ((fCmdRet == 0x35) || (fCmdRet == 0x30))
        //            {
        //                ComOpen = false;
        //                MessageBox.Show("Serial Communication Error or Occupied", "Information");
        //                StaticClassReaderB.CloseSpecComPort(frmcomportindex);
        //                return;
        //            }
        //            //RefreshStatus();                                     
        //            break;
        //        }

        //    }
        //}



        private void button1_Click(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            Refresh();

            // Initiate SIP2 check-in process
           
            try
            {



                if (textBox1.Text.Trim().Length > 0 && textBox1.Text.Trim().Length <= Globals.Tagconfig.pBarcodeLength)
                {


                    if (Globals.SIP2.pTagging_Source.Trim() == "ONLINE" && SIPconnection == true)
                    {

                        SIPCHECKIN();
                        ////  client.sip_disconnect();
                    }
                    else if (Globals.SIP2.pTagging_Source.Trim() == "ONLINE" && SIPconnection == false)
                    {

                        SIPCHECKINWITHLOGIN();
                    }
                    //else if (Globals.SIP2.pTagging_Source.Trim() == "OFFLINE")
                    //{
                    //    string rser;
                    //    rser = getItemdetailfromLocal(textBox1.Text.Trim());

                    //}

                }
                else
                {
                    Exception exception = null;

                }

            }

            catch (Exception)
            {
                //  Block of code to handle errors

                Cursor.Current = Cursors.Default;
            }
            Cursor.Current = Cursors.Default;

        }


        public void SIPCHECKIN()
        {


            try
            {
               
                if (true)
                {

                    t_SC_Checkin.TransactionDate = DateTime.Now;
                    t_SC_Checkin.InstitutionID = "";
                    t_SC_Checkin.ItemIdentifier = textBox1.Text.Trim();
                    t_SC_Checkin.TerminalPassword = "";



                    bool acsstatus;
                    acsstatus = (bool)client.SC_Checkin(t_SC_Checkin, ref t_ACS_Checkin);

                    if (acsstatus == true && t_ACS_Checkin.ToString() != null)
                    {
                        



                        if (t_ACS_Checkin.ToString().Trim().Length >= 0 && t_ACS_Checkin.ToString().Trim().Length <= Globals.Tagconfig.pCallnumberLength)
                        {
                            textBox2.Text = t_ACS_Checkin.ToString().Trim();
                        }
                        else
                        {
                            textBox2.Text = t_ACS_Checkin.ToString().Trim().Substring(0, Globals.Tagconfig.pCallnumberLength);
                        }

                      
                    }
                    else
                    {
                        Console.WriteLine("Else1 Executed");
                    }
                    
                }
                else
                {
                    Console.WriteLine("Else2 Executed");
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

        public void SIPCHECKINWITHLOGIN()
        {
            try
            {
                bool Sconnection = client.sip_connect(
                    Globals.SIP2.pSIP2_IP,
                    Globals.SIP2.pSIP2_Port,
                    Globals.SIP2.pSIP2_Login_ID,
                    Globals.SIP2.pSIP2_Login_Password);

                if (Sconnection)
                {
                    // Prepare check-in command
                    t_SC_Checkin.ItemIdentifier = textBox1.Text.Trim(); ;
                    t_SC_Checkin.NoBlock = false;
                    t_SC_Checkin.ReturnDate = DateTime.Now;
                    t_SC_Checkin.TransactionDate = DateTime.Now;

                    bool acsstatus = (bool)client.SC_Checkin(t_SC_Checkin, ref t_ACS_Checkin);
                    if (acsstatus && t_ACS_Checkin.TitleIdentifier != null)
                    {
                        string itemProps = t_ACS_Checkin.ItemProperties.ToString().Trim();
                        int maxLen = Globals.Tagconfig.pCallnumberLength;
                        if (itemProps.Length <= maxLen)
                        {
                            textBox1.Text = itemProps;
                            textBox2.Text = t_ACS_Checkin.ItemIdentifier;
                        }
                        else
                        {
                            textBox1.Text = itemProps.Substring(0, maxLen);
                        }
                    }
                    else
                    {
                        // Handle failed check-in or missing title
                        Console.WriteLine("Else condition is executed");
                    }
                }
                else
                {
                    // Handle SIP2 connection failure
                    Console.WriteLine("Else condition is executed");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
            finally
            {
                Console.WriteLine("Finally block is executed");
            }
        }
    }
}
