using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UHF_RRU18_Tagging
{
    public partial class Form1 : Form
    {
        DalLib.Repositery.ImageRepositery pimageRepositery = new DalLib.Repositery.ImageRepositery();
        DalLib.Model.FileDetails NVRfileDetails = new DalLib.Model.FileDetails();
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            Label1.Text = System.DateTime.Now.ToString();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            Tagging ftagging = new Tagging();
            ftagging.ShowDialog();

            //If (ftagging.IsDisposed = false);
            //    //TestFeigRdr = New TestFeigRdr
            //{
                ftagging.ShowDialog();
            //} else

            //    {
            //    ftagging.ShowDialog();
            //}
            Cursor.Current = Cursors.Default;
        }

        private void button5_Click(object sender, EventArgs e)
        {
            System.Windows.Forms.Application.Exit();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            Report fReport = new Report();
            fReport.ShowDialog();
        }

        private void button2_Click(object sender, EventArgs e)
        {

            Cursor.Current = Cursors.WaitCursor;
            CheckIN fcheckin = new CheckIN();
            fcheckin.ShowDialog();

            //If (ftagging.IsDisposed = false);
            //    //TestFeigRdr = New TestFeigRdr
            //{
            fcheckin.ShowDialog();
            //} else

            //    {
            //    ftagging.ShowDialog();
            //}
            Cursor.Current = Cursors.Default;
        }

        private void Button3_Click(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            CheckOut fcheckout = new CheckOut();
            fcheckout.ShowDialog();

            fcheckout.ShowDialog();
          
            Cursor.Current = Cursors.Default;
        }
    }
}
