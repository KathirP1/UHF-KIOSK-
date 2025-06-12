using System;

namespace EKCMS.Server.Helpers
{
    public static class ConvertHelper
    {
        public const string DateTime24Format = "yyyy-MM-dd HH:mm:ss";

        public static string ToDateTime24(this DateTime datetime)
        {
            return datetime.ToString(DateTime24Format);
        }
    }
}
