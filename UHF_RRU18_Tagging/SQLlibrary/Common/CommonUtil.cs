using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
 using System.Configuration;
using System.Data;

using System.Reflection;

using DalLib.HelperClass;

namespace DalLib.Common
{
    public static class CommonUtil
    {
        
        public static string GetAppItem(string appKeyName)
        {
              return ConfigurationManager.AppSettings[appKeyName];
           // return ConfigurationManager.ConnectionStrings[appKeyName].ConnectionString;
        }
     
      
        public static List<TSource> ToList<TSource>(this DataTable dataTable) where TSource : new()
        {
           
            var dataList = new List<TSource>();

            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic;
            var objFieldNames = (from PropertyInfo aProp in typeof(TSource).GetProperties(flags)
                                 select new
                                 {
                                     Name = aProp.Name,
                                     Type = Nullable.GetUnderlyingType(aProp.PropertyType) ?? aProp.PropertyType
                                 }).ToList();
            var dataTblFieldNames = (from DataColumn aHeader in dataTable.Columns
                                     select new { Name = aHeader.ColumnName, Type = aHeader.DataType }).ToList();
            var commonFields = objFieldNames.Intersect(dataTblFieldNames).ToList();

            foreach (DataRow dataRow in dataTable.AsEnumerable().ToList())
            {
                var aTSource = new TSource();
               // foreach (var aField in commonFields)
                foreach (var aField in dataTblFieldNames)
                {
                    PropertyInfo propertyInfos = aTSource.GetType().GetProperty(aField.Name);
                    if (dataRow[aField.Name] is DBNull)
                    {
                        if (propertyInfos != null)
                        {
                            if(propertyInfos.Name.ToLower()== "FileDateTime".ToLower())
                                propertyInfos.SetValue(aTSource, null, null);
                            else
                            propertyInfos.SetValue(aTSource, string.Empty, null);
                        }
                      
                    }
                    else
                    {
                   //     int intResult;
                   //     decimal decResult;
                   //     string strResult;
                   //     bool isResult;
                   //isResult =     int.TryParse(Convert.ToString(dataRow[aField.Name]),out intResult);
                   //if (isResult)
                   //{
                   //    strResult = intResult.ToString();
                   //}

                   //else if (decimal.TryParse(Convert.ToString(dataRow[aField.Name]), out decResult))
                   //{
                   //    strResult = decResult.ToString();
                   //}
                   //else
                   //{
                   //    strResult = Convert.ToString(dataRow[aField.Name]);
                   //}
                   //     // decimal.TryParse(
                   //   //  Convert.to
                   //if (!(string.IsNullOrEmpty(strResult.Trim())))
                   //{
                   //    propertyInfos.SetValue(aTSource, strResult, null);

                   //}
                        if (propertyInfos != null)
                        {
                            propertyInfos.SetValue(aTSource, Convert.ChangeType(dataRow[aField.Name], propertyInfos.PropertyType), null);
                        }
                    }
                   
                }
                dataList.Add(aTSource);
            }
            return dataList;
        }


        public static void LogException(string methodName, string errorMessage, string innerMessage, string loginUserName, string storeProceName)
        {
            SqlServerHelper.ExecuteNonQueryProc("QMM_LogException", SqlServerHelper.CreateInputParameter("@METHODNAME", SqlDbType.VarChar, methodName),
                 SqlServerHelper.CreateInputParameter("@ERRORMESSAGE", SqlDbType.VarChar, errorMessage),
                 SqlServerHelper.CreateInputParameter("@LOGINUSERNAME", SqlDbType.VarChar, loginUserName),
                SqlServerHelper.CreateInputParameter("@INNEREXCEPTION", SqlDbType.VarChar, innerMessage),
                SqlServerHelper.CreateInputParameter("@STOREPROCNAME", SqlDbType.VarChar, storeProceName));
        }

        //checkprofile
        public static string GetUserProfile(string impesonatedUserName)
        {
            return SqlServerHelper.ExecuteScalar(CommandType.StoredProcedure, "vpn_validation",
         SqlServerHelper.CreateInputParameter("@string", SqlDbType.VarChar, impesonatedUserName)).ToString();
        }

        public static DataTable FilterExcel(DataTable dtResult,string queryString)
        {
            
            DataView dv = dtResult.DefaultView;
            dv.RowFilter = queryString;
            DataTable dtNew = dv.ToTable();
            return dtNew;

        }

    
    }
}
