using System;

namespace sserr.Common
{
    public partial class DataContext
    {
        public void AddLogEntry(string source, string userAgent, string exceptionmessage, string stacktrace, string email)
        {
            try
            {
                var logEntry = new LogEntry(source, userAgent, exceptionmessage, stacktrace, email);

                this.LogEntries.Add(logEntry);
                this.SaveChanges();
            }
            catch (Exception ex)
            {
                var e = ex.Message;
                throw;
            }
        }
    }
}
