using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace sserr.ReportGenerator
{
    public class ReportGeneratorResponse
    {
        public bool isBase64Encoded { get; private set; } = false;
        public int statusCode { get; set; } = 200;
        public Dictionary<string, string> headers { get; } = new Dictionary<string, string>();
        public string body { get; }

        private ReportGeneratorResponse(bool p_isBase64Encoded, int p_statusCode, Dictionary<string, string> p_headers, string p_body)
        {
            isBase64Encoded = p_isBase64Encoded;
            statusCode = p_statusCode;
            headers = p_headers;
            body = p_body;
        }

        public ReportGeneratorResponse()
        {
            this.body = string.Empty;

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public ReportGeneratorResponse(ReportGeneratorAction action, string response)
        {
            body = Enum.GetName(typeof(ReportGeneratorAction), action) + ": " + response;
        }

        public ReportGeneratorResponse(ReportGeneratorResponseBody reportGeneratorResponseBody)
        {
            using (var ms = new System.IO.MemoryStream())
            {
                var serializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                serializer.Serialize(reportGeneratorResponseBody, ms);
                body = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public ReportGeneratorResponse(Exception exception)
        {
            this.statusCode = 500; // Use a proper HTTP status code for errors

            //while (exception != null)
            //{
            //    this.body += exception.Message + "\r\n" + exception.StackTrace;

            //    exception = exception.InnerException;
            //}

            this.body = exception.Message;

            headers.Add("Cache-Control", "max-age=0, no-cache, must-revalidate");
        }

        public static ReportGeneratorResponse GzipResponse(ReportGeneratorResponse response)
        {
            using (var inputStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(response.body)))
            {
                using (var gzipMemoryStream = new MemoryStream())
                {
                    using (var gzipStream = new GZipStream(gzipMemoryStream, CompressionLevel.Optimal))
                    {
                        inputStream.CopyTo(gzipStream);
                    }

                    var outBody = Convert.ToBase64String(gzipMemoryStream.ToArray());

                    var outHeaders = response.headers.ToDictionary(e => e.Key, e => e.Value);
                    outHeaders.Add("Content-Encoding", "gzip");

                    return new ReportGeneratorResponse(true, response.statusCode, outHeaders, outBody);
                }
            }
        }
    }

    public class ReportGeneratorResponseBody
    {
        public string Type => "ReportGeneratorResponseBody";
        public string fileName { get; set; }
        public string fileContentBase64 { get; set; }
        public string jobId { get; set; }
        public string status { get; set; }
        public string resultUrl { get; set; }

        public ReportGeneratorResponseBody(string filename, byte[] fileContent)
        {
            fileName = filename;
            fileContentBase64 = Convert.ToBase64String(fileContent);
        }

        public ReportGeneratorResponseBody(string jobid)
        {
            jobId = jobid;
        }

        public ReportGeneratorResponseBody(string jobid, string _status, string resulturl)
        {
            jobId = jobid;
            status = _status;
            resultUrl = resulturl;
        }
    }
}
