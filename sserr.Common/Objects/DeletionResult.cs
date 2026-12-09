using System;

namespace sserr.Common
{
    public class DeletionResult
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public bool Success { get; set; } 
        public string Message { get; set; }
    }
}
