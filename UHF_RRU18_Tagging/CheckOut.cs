using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SIP2Message;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static SIP2Message.SIPtype;

namespace UHF_RRU18_Tagging
{
    public partial class CheckOut : Form
    {
        SIP_Socket client = new SIP_Socket();

        SIP2Message.SIPtype.T_SC_Checkout t_SC_Checkout;
        SIP2Message.SIPtype.T_ACS_Checkout t_ACS_Checkout;
        SIP2Message.SIPtype.T_SC_SCStatus SC_SCStatus;
        SIP2Message.SIPtype.T_ACS_ACSStatus ACS_Status;
        SIP2Message.SIPtype.T_SC_Login SC_Login;
        SIP2Message.SIPtype.T_ACS_Login ACS_Login;
        SIP2Message.SIPtype.T_SC_PatronStatus t_SC_PatronStatus;
        SIP2Message.SIPtype.T_ACS_PatronStatus t_ACS_PatronStatus;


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





        public CheckOut()
        {
            InitializeComponent();
        }


        private void Checkout_Load(object sender, EventArgs e)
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

                        SIPCHECKOUT();
                        ////  client.sip_disconnect();
                    }
                    else if (Globals.SIP2.pTagging_Source.Trim() == "ONLINE" && SIPconnection == false)
                    {

                        SIPCHECKOUTWITHLOGIN();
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

        private void textBox1_KeyPress_1(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == Convert.ToChar(Keys.Enter))
            {
                button1_Click(sender, e);
            }
        }
        public void SIPCHECKOUT()
        {


            try
            {

                if (true)
                {

                    //t_SC_Checkin.TransactionDate = DateTime.Now;
                    //t_SC_Checkin.InstitutionID = "";
                    //t_SC_Checkin.ItemIdentifier = textBox1.Text.Trim();
                    //t_SC_Checkin.TerminalPassword = "";

                    t_SC_Checkout.ItemIdentifier = textBox2.Text.Trim();
                    t_SC_Checkout.TransactionDate = DateTime.Now;
                    t_SC_Checkout.PatronIdentifier = textBox1.Text.Trim();





                    bool acsstatus;
                    acsstatus = (bool)client.SC_Checkout(t_SC_Checkout, ref t_ACS_Checkout);

                    if (acsstatus == true && t_ACS_Checkout.TitleIdentifier.ToString() != null)
                    {




                        //if (t_ACS_Checkout.ToString().Trim().Length >= 0 && t_ACS_Checkout.ToString().Trim().Length <= Globals.Tagconfig.pCallnumberLength)
                        //{
                        //    textBox3.Text = t_ACS_Checkout.ToString().Trim();
                        //}
                        //else
                        //{
                        //    textBox3.Text = t_ACS_Checkout.ToString().Trim().Substring(0, Globals.Tagconfig.pCallnumberLength);
                        //}


                        int serial = dataGridView1.Rows.Count + 1;
                        dataGridView1.Rows.Add(
                            serial,
                            t_ACS_Checkout.ItemIdentifier,
                            t_ACS_Checkout.TitleIdentifier,
                            t_ACS_Checkout.DueDate.ToString("yyyy-MM-dd")
                        );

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


        //public void SIPPATRONSTATUS()
        //{


        //    try
        //    {

        //        if (true)
        //        {

        //            //t_SC_Checkin.TransactionDate = DateTime.Now;
        //            //t_SC_Checkin.InstitutionID = "";
        //            //t_SC_Checkin.ItemIdentifier = textBox1.Text.Trim();
        //            //t_SC_Checkin.TerminalPassword = "";

        //            //t_SC_PatronStatus.ItemIdentifier = textBox2.Text.Trim();
        //            t_SC_PatronStatus.TransactionDate = DateTime.Now;
        //            t_SC_PatronStatus.PatronIdentifier = textBox1.Text.Trim();
        //            t_SC_PatronStatus.TerminalPassword = "";





        //            bool acsstatus;
        //            acsstatus = (bool)client.SC_PatronStatus(t_SC_PatronStatus, ref t_ACS_PatronStatus);

        //            if (acsstatus == true && t_ACS_PatronStatus.PatronIdentifier.ToString() != null)
        //            {





        //            }
        //            else
        //            {
        //                Console.WriteLine("Else1 Executed");
        //            }

        //        }
        //        else
        //        {
        //            Console.WriteLine("Else2 Executed");
        //        }

        //    }
        //    catch (Exception e)
        //    {
        //        // return false;
        //        Console.WriteLine(e);
        //    }
        //    finally
        //    {
        //        // client.sip_disconnect();
        //        Console.WriteLine("Finally block is executed");
        //    }


        //}


        public void SIPPatronStatus()
        {
            // 1) default to locked
            this.button1.Enabled = false;
            var userId = textBox1.Text.Trim();
            if (string.IsNullOrEmpty(userId))
            {
                lblUserStatus.Text = "Status: Invalid ID";
                lblUserStatus.ForeColor = Color.Red;
                return;
            }

            try
            {
                // populate your SC struct
                t_SC_PatronStatus.TransactionDate = DateTime.Now;
                t_SC_PatronStatus.PatronIdentifier = textBox1.Text.Trim();
                t_SC_PatronStatus.TerminalPassword = "";

                // call the server
                bool acsstatus = (bool)client.SC_PatronStatus(
                    t_SC_PatronStatus,
                    ref t_ACS_PatronStatus
                );

                // 2) if valid, unlock the Check Out button
                if (acsstatus
                    && !string.IsNullOrEmpty(t_ACS_PatronStatus.PatronIdentifier))
                {
                    this.button1.Enabled = true;

                    lblUserName.Text = "User Name: " + t_ACS_PatronStatus.PersonalName;
                    lblUserStatus.Text = "Status: Valid";
                    lblUserStatus.ForeColor = Color.Green;
                    Console.WriteLine("Patron valid");
                }
                else
                {
                    // remains disabled
                    this.button1.Enabled = false;
                    lblUserStatus.Text = "Status: Not found / Error";
                    lblUserStatus.ForeColor = Color.Red;
                    Console.WriteLine("Patron invalid");
                }
            }
            catch (Exception ex)
            {
                // on error, keep it locked
                this.button1.Enabled = false;
                MessageBox.Show(
                    "Error fetching patron status:\n" + ex.Message,
                    "SIPPatronStatus Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            finally
            {
                Console.WriteLine("SIPPatronStatus complete");
            }
        }



        public void SIPCHECKOUTWITHLOGIN()
        {
            try
            {
                // propagate connection status into your form‐level flag
                this.SIPconnection = client.sip_connect(
                    Globals.SIP2.pSIP2_IP,
                    Globals.SIP2.pSIP2_Port,
                    Globals.SIP2.pSIP2_Login_ID,
                    Globals.SIP2.pSIP2_Login_Password
                );

                if (this.SIPconnection)
                {
                    // make sure you have YES in your app.config or force it here:
                    if (Globals.SIP2.pSIP2_Login_Yes_No == "YES")
                    {
                        // build and send Login
                        SC_Login.UIDAlgorithm = "0";
                        SC_Login.PWDAlgorithm = "0";
                        SC_Login.LoginUserID = Globals.SIP2.pSIP2_Login_ID;
                        SC_Login.LoginPassword = Globals.SIP2.pSIP2_Login_Password;
                        SC_Login.LocationCode = "EKMS";

                        bool logstatus = client.Login(SC_Login, ref ACS_Login);

                        // prepare your checkout command
                        t_SC_Checkout.InstitutionID = "";
                        t_SC_Checkout.TerminalPassword = "";

                        // **swap** these two so you send BookID → ItemIdentifier
                        t_SC_Checkout.ItemIdentifier = textBox2.Text.Trim();
                        t_SC_Checkout.PatronIdentifier = textBox1.Text.Trim();
                        t_SC_Checkout.TransactionDate = DateTime.Now;

                        bool acsstatus = client.SC_Checkout(t_SC_Checkout, ref t_ACS_Checkout);
                        if (acsstatus && t_ACS_Checkout.TitleIdentifier != null)
                        {
                            var props = t_ACS_Checkout.ItemProperties.Trim();
                            var maxLen = Globals.Tagconfig.pCallnumberLength;
                            textBox2.Text = props.Length <= maxLen
                                            ? props
                                            : props.Substring(0, maxLen);
                            //textBox4.Text = t_ACS_Checkout.PatronIdentifier;
                            //textBox5.Text = t_ACS_Checkout.TitleIdentifier;
                            //textBox6.Text = t_ACS_Checkout.DueDate.ToString();
                        }
                        else
                        {
                            Console.WriteLine("Checkout failed or missing title");
                        }
                    }
                    else
                    {
                        // status‐only path if you really don’t want to login
                        SC_SCStatus.StatusCode = Enum_StatusCode.escSCunitIsOK;
                        SC_SCStatus.MaxPrintWidth = 100;
                        SC_SCStatus.ProtocolVersion = "2.00";

                        bool acsstatus = client.SC_Status(SC_SCStatus, ref ACS_Status);
                        Console.WriteLine("Returned status: " + acsstatus);
                    }
                }
                else
                {
                    Console.WriteLine("SIP2 Connection failed");
                    // TODO: show error to user
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Exception in SIPCHECKOUTWITHLOGIN: " + ex);
            }
            finally
            {
                Console.WriteLine("SIPCHECKOUTWITHLOGIN finally");
            }
        }

        private void btnValidate_Click(object sender, EventArgs e)
        {

            SIPPatronStatus();



            //var userId = textBox1.Text.Trim();
            //if (string.IsNullOrEmpty(userId))
            //{
            //    lblUserStatus.Text = "Status: Invalid ID";
            //    lblUserStatus.ForeColor = Color.Red;
            //    return;
            //}

            //// Example: call your SIP PatronStatus request
            //var cmd = new SIPtype.T_SC_PatronStatus
            //{
            //    PatronIdentifier = userId
            //    // … set any other required fields …
            //};
            //var resp = new SIPtype.T_ACS_PatronStatus();
            //bool ok = RequestServiceACSPatronStatus(SIPtype.EnumMessageID.miPatronStatus, cmd, ref resp, async: false);

            //SIPPatronStatus();
            //if (true)
            //{
            //    lblUserName.Text = "User Name: " + t_ACS_PatronStatus.PersonalName;
            //    lblUserStatus.Text = "Status: Valid";
            //    lblUserStatus.ForeColor = Color.Green;
            //    // optionally: load resp’s checked-out items into dataGridView1…
            //}
            //else
            //{
            //    lblUserStatus.Text = "Status: Not found / Error";
            //    lblUserStatus.ForeColor = Color.Red;
            //}
            //try
            //{
            //    var userId = textBox1.Text.Trim();
            //    if (string.IsNullOrEmpty(userId))
            //    {
            //        lblUserStatus.Text = "Status: Invalid ID";
            //        lblUserStatus.ForeColor = Color.Red;
            //        return;
            //    }


            //    if (textBox1.Text.Trim().Length > 0 && textBox1.Text.Trim().Length <= Globals.Tagconfig.pBarcodeLength)
            //    {

            //        SIPPatronStatus();
            //    }
            //    else
            //    {
            //        Exception exception = null;

            //    }
            //    if (ok)
            //    {
            //        lblUserName.Text = "User Name: " + resp.PersonalName;
            //        lblUserStatus.Text = "Status: Valid";
            //        lblUserStatus.ForeColor = Color.Green;
            //        // optionally: load resp’s checked-out items into dataGridView1…
            //    }

            //}

            //catch (Exception)
            //{
            //    //  Block of code to handle errors

            //    Cursor.Current = Cursors.Default;
            //}
            //Cursor.Current = Cursors.Default;
        }


        private void textBox3_TextChanged(object sender, EventArgs e)
        {

        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}
