using NLog;
using System;

namespace Helpers
{
    public static class LogHelper
    {
        private static Logger _logger = LogManager.GetCurrentClassLogger();

        public static void Info(string message, params object[] args)
        {
            if (string.IsNullOrEmpty(message))
                return;

            //if (Debugger.IsAttached)
            Console.WriteLine(message, args);

            if (args == null)
                _logger.Info(message);
            else
                _logger.Info(message, args);
        }

        public static void Warn(string message, params object[] args)
        {
            if (string.IsNullOrEmpty(message))
                return;

            //if (Debugger.IsAttached)
            Console.WriteLine(message, args);

            if (args == null)
                _logger.Warn(message);
            else
                _logger.Warn(message, args);
        }

        public static void Error(string message, params object[] args)
        {
            if (string.IsNullOrEmpty(message))
                return;

            //if (Debugger.IsAttached)
            Console.WriteLine(message, args);

            if (args == null)
                _logger.Error(message);
            else
                _logger.Error(message, args);
        }
    }
}
