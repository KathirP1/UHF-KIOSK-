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

namespace UHF_RRU18_Tagging
{
    public partial class Checklist : Form
    {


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


        public Checklist()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            timer1.Enabled = true;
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
            //CheckBox_TID.Checked = false;
            string sAdrTID = "";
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
                            aListItem = ListView1_EPC.Items[i];
                            textBox_Target.Text = ConvertHexTOASCII(sEPC.Trim());
                            
                            string[] epcwords = textBox_Target.Text.Split('|');

                            if (epcwords.Length == 2)
                            {
                                ChangeSubItem(aListItem, 1, (epcwords[0]));
                                textBoxEPC.Text = epcwords[0];
                                textBox2.Text = epcwords[1];
                                ChangeSubItem(aListItem, 2, (epcwords[1]));
                            }
                            else if (epcwords.Length == 1)
                            {
                                ChangeSubItem(aListItem, 1, (epcwords[0]));
                                textBoxEPC.Text = epcwords[0];
                                textBox2.Text = "";
                            }

                            //ChangeSubItem(aListItem, 1, (epcwords[0]));

                            isonlistview = true;
                          
                            ComboBox_EPC2.Text = (sEPC);
                        }
                    }
                    if (!isonlistview)
                    {
                        aListItem = ListView1_EPC.Items.Add((ListView1_EPC.Items.Count + 1).ToString());
                        aListItem.SubItems.Add("");
                        aListItem.SubItems.Add("");
                        aListItem.SubItems.Add("");
                        s = sEPC;
                        textBox_Target.Text = ConvertHexTOASCII(sEPC.Trim());
                        string[] epcwords = textBox_Target.Text.Split('|');

                        if (epcwords.Length == 2)
                        {
                            ChangeSubItem(aListItem, 1, epcwords[0]);
                            //textBoxEPC.Text = epcwords[0];
                            //textBox2.Text = epcwords[1];
                            ChangeSubItem(aListItem, 2, epcwords[1]);
                        }
                        else if (epcwords.Length == 1)
                        {
                            ChangeSubItem(aListItem, 2, epcwords[1]);
                            //textBoxEPC.Text = epcwords[0];
                            //textBox2.Text = "";
                        }


                        ChangeSubItem(aListItem, 1, s);
                        s = (sEPC.Length / 2).ToString().PadLeft(2, '0');
                        ChangeSubItem(aListItem, 2, s);
                        if (TIDFlag == 0)
                        {
                            if (ComboBox_EPC1.Items.IndexOf(sEPC) == -1)
                            {
                              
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
                    if (hs != "FF")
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

        private string ByteArrayToHexString(byte[] data)
        {
            StringBuilder sb = new StringBuilder(data.Length * 3);
            foreach (byte b in data)
                sb.Append(Convert.ToString(b, 16).PadLeft(2, '0'));
            return sb.ToString().ToUpper();

        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            Inventory();
        }

        private void button2_Click(object sender, EventArgs e)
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

            //Task<string> longRunningTask = messagedisplay("Communication Error Please Click the COM Button ", "Red", "Recovery");
            //pictureBox1.ImageLocation = @"C:\images\Resources\Hardware_S1.png";





            for (i = 6; i >= 0; i--)
            {
                fBaud = Convert.ToByte(i);
                if (fBaud == 3)
                    continue;
                openresult = StaticClassReaderB.OpenComPort(port, ref fComAdr, fBaud, ref frmcomportindex);
                fOpenComIndex = frmcomportindex;
                if (openresult == 0x35)
                {
                    //Task<string> longRunningTask212 = messagedisplay("Communication Error Please Click the COM Button ", "Red", "Recovery");
                    //pictureBox1.ImageLocation = @"C:\images\Resources\Hardware_S1.png";
                    MessageBox.Show("COM Opened", "Information");
                    return;
                }
                if (openresult == 0)
                {
                    ComOpen = true;

                    //Task<string> longRunningTask213 = messagedisplay("Place the Book on the pad ", "White", "Recovery");
                    //pictureBox1.ImageLocation = @"C:\images\Resources\placingbook.png";

                    button1_Click(sender, e);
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

        private void Checklist_FormClosing(object sender, FormClosingEventArgs e)
        {
            timer1.Enabled = false;
        }

        private void button3_Click(object sender, EventArgs e)
        {
            ListView1_EPC.Items.Clear();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            timer1.Enabled = false;
        }
    }
}
