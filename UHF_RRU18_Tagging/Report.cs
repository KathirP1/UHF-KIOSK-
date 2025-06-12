using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ToolBar;
using static UHF_RRU18_Tagging.Globals;

namespace UHF_RRU18_Tagging
{
    public partial class Report : Form
    {
        public Report()
        {

           
            InitializeComponent();
        }
        private void Report_Load(object sender, EventArgs e)
        {
            
            scandateFrom.Format = DateTimePickerFormat.Custom;
            scandateFrom.CustomFormat = "yyyy-MMM-dd  hh:mm:ss";
        }
        private void Button1_Click(object sender, EventArgs e)
        {
            DataTable Rstb = new DataTable();
            string dfrom;
            DateTime ddfrom;
            string dto;
            DateTime ddto;
            TagDetail.pTagdatefrom= scandateFrom.Value;
            dfrom= (scandateFrom.Value.ToString("yyyy-MM-dd"));
            ddfrom = DateTime.Parse(dfrom);
           // dto = scandateto.Value.ToString("yyyy-MM-dd hh:mm:ss");
            dto = scandateto.Value.ToString("yyyy-MM-dd");
            ddto = DateTime.Parse(dto);
            DataTable dts = new DataTable();
            DalLib.Repositery.ImageRepositery pimageRepositery = new DalLib.Repositery.ImageRepositery();
            DalLib.Model.FileDetails TAGfileDetails = new DalLib.Model.FileDetails();


            TAGfileDetails.ItemID = TagDetail.pItemID;
            TAGfileDetails.ItemCode = TagDetail.pItemCode;
            TAGfileDetails.ItemTitle = TagDetail.pItemTitle;
            TAGfileDetails.TagDateFrom = dfrom ;
            TAGfileDetails.TagDateto = dto;
            Rstb = pimageRepositery.GetItemTaggedbydate(TAGfileDetails);

            DataGridView1.DataSource = Rstb;
            label2.Text= Rstb.Rows.Count.ToString();


        }

        private void Button6_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }

}
