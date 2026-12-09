using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Amazon.SQS.Model;
using Amazon.SQS;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using sserr.Common;
using System.Diagnostics;
using System;
using System.Threading.Tasks;

namespace sserr.ReportGenerator
{
    public enum ReportGeneratorAction
    {
        ping = 9999,
        selftest = 9998,
        segment_talent = 1,
        music_talent = 2,
        create_report_job = 3,
        get_job_status = 4
    }

    public class DispatchHandler
    {
        public async Task<object> HandleAsync(
            JObject rawEvent, ILambdaContext ctx)
        {
            // Log the entire incoming payload
            var incoming = rawEvent.ToString(Formatting.None);
            LambdaLogger.Log("INCOMING EVENT: " + incoming);

            // Inspect rawEvent["Records"] vs. rawEvent["queryStringParameters"] etc.
            if (rawEvent["Records"] != null)
            {
                // SQS event
                var sqsEvent = rawEvent.ToObject<SQSEvent>();
                await new SqsHandler().Handle(sqsEvent, ctx);
                return null;
            }
            else
            {
                string email = null;

                // API Gateway event
                if (rawEvent.TryGetValue("requestContext", out var rc) &&
                    rc is JObject requestContext &&
                    requestContext.TryGetValue("authorizer", out var auth) &&
                    auth is JObject authorizer &&
                    authorizer.TryGetValue("claims", out var claimsToken) &&
                    claimsToken is JObject claims)
                {
                    // Grab e.g. the email/cognito:email claim
                    email = claims.Value<string>("email") ?? claims.Value<string>("cognito:email");
                }

                var apiEvent = rawEvent.ToObject<APIGatewayProxyRequest>();

                return new Handler().Execute(apiEvent, ctx, email);
            }
        }
    }

    public class SqsHandler
    {
        public async Task Handle(SQSEvent ev, ILambdaContext ctx)
        {
            foreach (var record in ev.Records)
            {
                LambdaLogger.Log("SQS record Body: " + record.Body);

                try
                {
                    using (var dataContext = new DataContext())
                    {
                        dataContext.EnsureDbSetup();
                        dataContext.GenerateTalentReport(record.Body);
                    }
                }
                catch (Exception ex)
                {
                    using (var sqs = new AmazonSQSClient())
                    {
                        await sqs.DeleteMessageAsync(new DeleteMessageRequest()
                        {
                            QueueUrl = Config.Reports.SQSCreateJobUrl,
                            ReceiptHandle = record.ReceiptHandle,
                        });
                    }

                    LambdaLogger.Log("SQS message deleted: " + record.MessageId);

                    throw;
                }
            }
        }
    }

    public class Handler
    {
        // Request-level logging (see AppLog). The real work is in ExecuteCore.
        public ReportGeneratorResponse Execute(APIGatewayProxyRequest request, ILambdaContext context, string email = null)
        {
            var timer = Stopwatch.StartNew();
            AppLog.BeginRequest(context, request);

            string action = null;

            if (request != null && request.QueryStringParameters != null)
            {
                request.QueryStringParameters.TryGetValue("a", out action);
            }

            try
            {
                var response = ExecuteCore(request, context, email);

                if (!AppLog.IsWarmer(action) && AppLog.IsEnabled("reports", AppLogLevel.Info))
                {
                    AppLog.Info("reports", "request", new { action, query = AppLog.SafeQuery(request?.QueryStringParameters, 300), status = response?.statusCode, ms = timer.ElapsedMilliseconds });
                }

                return response;
            }
            catch (Exception ex)
            {
                if (!AppLog.IsWarmer(action))
                {
                    AppLog.Error("reports", "failed", new { action, query = AppLog.SafeQuery(request?.QueryStringParameters, 300), error = ex.Message, detail = ex.ToString(), ms = timer.ElapsedMilliseconds });
                }

                throw;
            }
        }

        private ReportGeneratorResponse ExecuteCore(APIGatewayProxyRequest request, ILambdaContext context, string email = null)
        {
            ReportGeneratorResponse response = null;

            try
            {
                using (var dataContext = new DataContext())
                {
                    dataContext.EnsureDbSetup();

                    LambdaLogger.Log("entering execute; request: " + request.ToString() + "; email: " + email);

                    var action = (ReportGeneratorAction)System.Enum.Parse(typeof(ReportGeneratorAction), request.QueryStringParameters["a"]);

                    switch (action)
                    {
                        case ReportGeneratorAction.ping:
                            {
                                LambdaLogger.Log("PONG!");

                                response = new ReportGeneratorResponse(action, "PONG!");
                                break;
                            }
                        case ReportGeneratorAction.selftest:
                            {
                                LambdaLogger.Log("Start Self Test.");
                                LambdaLogger.Log("End Self Test.");

                                response = new ReportGeneratorResponse(action, "OK!");
                                break;
                            }
                        // Synchronous, SQS-bypass endpoints. The frontend only calls these when
                        // environment.production is false (local debugging in Visual Studio). Production
                        // uses create_report_job + get_job_status, which run the report through SQS/S3.
                        case ReportGeneratorAction.segment_talent:
                            {
                                var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                var strRequest = reqSerializer.Deserialize<TalentReportRequest>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                // Validate request parameters
                                if (strRequest == null)
                                {
                                    throw new Exception("Request body is missing.");
                                }

                                // Generate the report inline and return the bytes directly
                                var bytes = dataContext.GenerateSegmentTalentReport(strRequest);

                                response = new ReportGeneratorResponse(new ReportGeneratorResponseBody($"SegmentTalentReport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx", bytes));

                                break;
                            }
                        case ReportGeneratorAction.music_talent:
                            {
                                var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                var mtrRequest = reqSerializer.Deserialize<TalentReportRequest>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                // Validate request parameters
                                if (mtrRequest == null)
                                {
                                    throw new Exception("Request body is missing.");
                                }

                                // Generate the report inline and return the bytes directly
                                var bytes = dataContext.GenerateMusicTalentReport(mtrRequest);

                                response = new ReportGeneratorResponse(new ReportGeneratorResponseBody($"MusicTalentReport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx", bytes));

                                break;
                            }
                        case ReportGeneratorAction.create_report_job:
                            {
                                LambdaLogger.Log("entering create_report_job");
                                LambdaLogger.Log("request.QueryStringParameters.ContainsKey(\"type\"): " + request.QueryStringParameters.ContainsKey("type"));
                                LambdaLogger.Log("request.QueryStringParameters[\"type\"]: " + request.QueryStringParameters["type"]);

                                if (request.QueryStringParameters.ContainsKey("type") 
                                    && Int32.TryParse(request.QueryStringParameters["type"], out int type))
                                {
                                    var reqSerializer = new Amazon.Lambda.Serialization.Json.JsonSerializer();
                                    var trRequest = reqSerializer.Deserialize<TalentReportRequest>(new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(request.Body)));

                                    // Validate request parameters
                                    if (trRequest == null)
                                    {
                                        throw new Exception("Request body is missing.");
                                    }

                                    // Generate the report
                                    LambdaLogger.Log("dataContext.CreateReportJob((TalentSearchType)type, trRequest, email): " + (TalentSearchType)type);

                                    var task = dataContext.CreateReportJob(type, trRequest, email);
                                    task.Wait();

                                    response = new ReportGeneratorResponse(new ReportGeneratorResponseBody(task.Result));
                                }
                                else
                                {
                                    response = new ReportGeneratorResponse(new Exception("Type required to create report job"));
                                }

                                break;
                            }
                        case ReportGeneratorAction.get_job_status:
                            {
                                if (request.QueryStringParameters.ContainsKey("job_id"))
                                {
                                    var statusObj = dataContext.GetJobStatus(request.QueryStringParameters["job_id"]);
                                    var jobId = Convert.ToString(statusObj.GetType().GetProperty("jobId").GetValue(statusObj, null));
                                    var status = Convert.ToString(statusObj.GetType().GetProperty("status").GetValue(statusObj, null));
                                    var resultUrl = Convert.ToString(statusObj.GetType().GetProperty("resultUrl").GetValue(statusObj, null));

                                    response = new ReportGeneratorResponse(new ReportGeneratorResponseBody(jobId, status, resultUrl));
                                }
                                else
                                {
                                    response = new ReportGeneratorResponse(new Exception("Job Id not found"));
                                }

                                break;
                            }
                    }

                    if (response != null)
                    {
                        if (Config.IsInDevMode())
                        {
                            return response;
                        }

                        return ReportGeneratorResponse.GzipResponse(response);
                    }

                    throw new NotImplementedException();
                }
            }
            catch (Exception ex)
            {
                return new ReportGeneratorResponse(ex);
            }
        }
    }
}