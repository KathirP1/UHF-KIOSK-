using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DalLib.Model;
using DalLib.HelperClass;
using DalLib.Common;
using System.Data.SqlClient;
using System.Windows.Forms;
using System.Data.SqlTypes;
using System.Globalization;

namespace DalLib.Repositery
{
    public class ImageRepositery
    {
        DataTable dtResult;
        DataTable dtbydate;
        string query = string.Empty;


        public DataTable GetItemDetails(string strItemcode)
        {
            dtResult = SqlServerHelper.ReadTable("select ItemCode,LocationCode,ItemTitle,BibliographicCode,Tagged from item where ItemCode ='" + strItemcode + "'", null);
            //return dtResult.ToList<FileDetails>();
            return dtResult;
        }

        public List<FileDetails> GetFileDetails()
        {
            dtResult = SqlServerHelper.ReadTable("select FileName,FilePath,FileDateTime from tbl_FileDetails", null);
            return dtResult.ToList<FileDetails>();
        }
        public List<FileDetailsWhitelist> GetPMDwhitelistMessages()
        {
            dtResult = SqlServerHelper.ReadTable("select Message_Id,Description from PMD_Message_Configuration", null);
            return dtResult.ToList<FileDetailsWhitelist>();

        }

        public DataTable GetPMDwhitelistMessagestable()
        {
            dtResult = SqlServerHelper.ReadTable("select Message_Id,Description from PMD_Message_Configuration", null);
            // return dtResult.ToList <FileDetailsWhitelist>();
            return dtResult;
        }


        public DataTable GetItemTaggedbydate(FileDetails fileDetails)
        {


            
            try
            {
                

                //string datefrom = datconcert(fileDetails.TagDateFrom.ToString());

                //   dtResult = SqlServerHelper.ReadTable(CommandType.StoredProcedure, "itemCheckInSearch",
                //    SqlServerHelper.CreateInputParameter("@ItemCode", SqlDbType.NVarChar, fileDetails.ItemID),
                //SqlServerHelper.CreateInputParameter("@ItemTitle", SqlDbType.NVarChar, fileDetails.ItemCode),
                //SqlServerHelper.CreateInputParameter("@ScanedDateto", SqlDbType.NVarChar, fileDetails.TagDateto),
                // SqlServerHelper.CreateInputParameter("@ScanedDatefrom", SqlDbType.NVarChar, fileDetails.TagDateFrom ));
                //  return dtResult;

                dtbydate = SqlServerHelper.ReadTable("SELECT ItemIDRF,ItemCode,BibliographicCode,ItemTitle,Tag_DateTime,Tagged FROM Taggingtransaction where Tag_DateTime BETWEEN '" + fileDetails.TagDateFrom.ToString() + "' and '" + fileDetails.TagDateto.ToString() +"'", null);
                 //return dtResult.ToList<FileDetails>();
                return dtbydate;      
            }
            catch (Exception e)
            {
                Console.WriteLine("{0} Exception caught.", e);
            }
            return dtResult;

        }

           


        public int AddTagdetails(FileDetails fileDetails)
        {
            int result = 5;
            try
            {
                result = SqlServerHelper.ExecuteNonQuery(CommandType.StoredProcedure, "itemtagged",
                 SqlServerHelper.CreateInputParameter("@ItemID", SqlDbType.NVarChar, fileDetails.ItemID),
             /// SqlServerHelper.CreateInputParameter("@Event_DateTime", SqlDbType.DateTime, fileDetails.Event_DateTime),
             //SqlServerHelper.CreateInputParameter("@Event_DateTime", SqlDbType.DateTime, System.DateTime.Now),
             SqlServerHelper.CreateInputParameter("@ItemCode", SqlDbType.NVarChar, fileDetails.ItemCode),
             SqlServerHelper.CreateInputParameter("@BibliographicCode", SqlDbType.NVarChar, fileDetails.BibliographicCode),
             SqlServerHelper.CreateInputParameter("@LocationCode", SqlDbType.NVarChar, fileDetails.LocationCode),
              SqlServerHelper.CreateInputParameter("@ItemTitle", SqlDbType.NVarChar, fileDetails.ItemTitle));

                //SqlServerHelper.CreateInputParameter("@Camera_ID", SqlDbType.NVarChar, fileDetails.Camera_ID));
                // SqlServerHelper.CreateInputParameter("@fileDateTime", SqlDbType.DateTime, System.DateTime.Now));
                return result;
            }
             catch (Exception e) 
            {
                Console.WriteLine("{0} Exception caught.", e);
            }
            return result;
        }


        public int UpdateNVRstatus(FileDetails NVRfileDetails)
        {
            int result = SqlServerHelper.ExecuteNonQuery(CommandType.StoredProcedure, "NVR_Status_Update",
                 
                  SqlServerHelper.CreateInputParameter("@LocalHost_Disk_Space", SqlDbType.NVarChar, NVRfileDetails.LocalHost_Disk_Space),
                   SqlServerHelper.CreateInputParameter("@CAM_Status", SqlDbType.SmallInt, NVRfileDetails.Cam_Status),
                    SqlServerHelper.CreateInputParameter("@NVR_IP", SqlDbType.NVarChar, NVRfileDetails.NVR_ID),
                     //SqlServerHelper.CreateInputParameter("@Message_detailp", SqlDbType.NVarChar, NVRfileDetails.Message_Detail),
              SqlServerHelper.CreateInputParameter("@NVR_Status", SqlDbType.SmallInt, NVRfileDetails.NVR_Status));

            return result;
        }

        public int Alarm_Update(FileDetails NVRfileDetails)
        {
            int result = SqlServerHelper.ExecuteNonQuery(CommandType.StoredProcedure, "PMD_Equip_Alarm_Update",

                  SqlServerHelper.CreateInputParameter("@LocalHost_Disk_Space", SqlDbType.NVarChar, NVRfileDetails.LocalHost_Disk_Space),
                   SqlServerHelper.CreateInputParameter("@CAM_Status", SqlDbType.SmallInt, NVRfileDetails.Cam_Status),
                    SqlServerHelper.CreateInputParameter("@NVR_IP", SqlDbType.NVarChar, NVRfileDetails.NVR_ID),
                     SqlServerHelper.CreateInputParameter("@Message_detailp", SqlDbType.NVarChar, NVRfileDetails.Message_Detail),
                      SqlServerHelper.CreateInputParameter("@Alarm_DateTime", SqlDbType.DateTime, NVRfileDetails.Event_DateTime),
              SqlServerHelper.CreateInputParameter("@NVR_Status", SqlDbType.SmallInt, NVRfileDetails.NVR_Status));

            return result;
        }
    }
}



