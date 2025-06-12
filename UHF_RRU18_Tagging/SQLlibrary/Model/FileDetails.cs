using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DalLib.Model
{
    public class FileDetails
    {
        public string ItemID { get; set; }
        public string ItemCode { get; set; }
        public string BibliographicCode { get; set; }
        public string LocationCode { get; set; }
        public string ItemTitle { get; set; }
        public string Camera_ID { get; set; }
        public DateTime Event_DateTime { get; set; }
        public int NVR_Status { get; set; }
        public string NVR_ID { get; set; }
        public string Video_Path { get; set; }
        public string Video_DownLoad_Status { get; set; }
        public string LocalHost_Disk_Space { get; set; }
        public int Cam_Status { get; set; }
        public string Message_Detail { get; set; }
        public string TagDateFrom { get; set; }
        public string TagDateto { get; set; }
    }
    public class FileDetailsWhitelist
    {
        public string Message_Id { get; set; }
        public string Description { get; set; }

    }

    }

