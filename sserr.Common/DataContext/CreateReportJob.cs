using Amazon.Lambda.Core;
using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using System;
using System.Threading.Tasks;

namespace sserr.Common
{
    public partial class DataContext
    {
        public async Task<string> CreateReportJob(int type, TalentReportRequest request, string username)
        {
            var jobId = Guid.NewGuid().ToString();

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    // 1. write job
                    using (var cmd = conn.CreateCommand())
                    {
                        var jobIdParam = new MySqlParameter("@jobId", MySqlDbType.String);
                        jobIdParam.Value = jobId;
                        cmd.Parameters.Add(jobIdParam);

                        var userParam = new MySqlParameter("@requester", MySqlDbType.String);
                        userParam.Value = username;
                        cmd.Parameters.Add(userParam);

                        var typeParam = new MySqlParameter("@type", MySqlDbType.String);
                        typeParam.Value = type;
                        cmd.Parameters.Add(typeParam);

                        var requestParam = new MySqlParameter("@params", MySqlDbType.String);
                        requestParam.Value = JsonConvert.SerializeObject(request);
                        cmd.Parameters.Add(requestParam);

                        cmd.Transaction = tx;
                        cmd.CommandText = @"
                            INSERT INTO ReportJobs (jobId, requester, params, `status`, created, modified, `type`)
                            VALUES (@jobId, @requester, @params, 'PENDING', CURRENT_TIMESTAMP(), CURRENT_TIMESTAMP(), @type);
                        ";

                        await cmd.ExecuteNonQueryAsync();
                    }

                    try
                    {
                        LambdaLogger.Log("SQS QueueUrl: " + Config.Reports.SQSCreateJobUrl);

                        // 2. send SQS msg
                        using (var sqs = new AmazonSQSClient())
                        {
                            var sendReq = new SendMessageRequest
                            {
                                QueueUrl = Config.Reports.SQSCreateJobUrl,
                                MessageBody = jobId
                            };
                            await sqs.SendMessageAsync(sendReq);
                        }

                        // 3. commit the queued job (PENDING) now that it has been enqueued
                        tx.Commit();
                    }
                    catch (Exception ex)
                    {
                        // Enqueue failed: best-effort mark the job FAILED and commit that state so the
                        // failure is visible, then rethrow. If even that fails, roll back rather than
                        // leave a dangling transaction (and don't mask the original exception).
                        try
                        {
                            using (var cmd = conn.CreateCommand())
                            {
                                var jobIdParam = new MySqlParameter("@jobId", MySqlDbType.String);
                                jobIdParam.Value = jobId;
                                cmd.Parameters.Add(jobIdParam);

                                cmd.Transaction = tx;
                                cmd.CommandText = "UPDATE ReportJobs SET `status` = 'FAILED', modified = CURRENT_TIMESTAMP() WHERE jobId = @jobId;";

                                await cmd.ExecuteNonQueryAsync();
                            }

                            tx.Commit();
                        }
                        catch (Exception markFailedEx)
                        {
                            LambdaLogger.Log("CreateReportJob: failed to mark job FAILED: " + markFailedEx);
                            tx.Rollback();
                        }

                        throw;
                    }

                    // 4. return job id
                    return jobId.ToString();
                }
            }
        }

        public object GetJobStatus(string jobId)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT `status`, resultS3Key FROM ReportJobs WHERE jobId = @jobId;";
                    LambdaLogger.Log($"GetJobStatus query: {cmd.CommandText}");

                    var jobIdParam = new MySqlParameter("@jobId", MySqlDbType.String);
                    jobIdParam.Value = jobId;
                    cmd.Parameters.Add(jobIdParam);

                    using (var result = cmd.ExecuteReader())
                    {
                        if (result.Read())
                        {
                            var status = result.GetStringLoose(0);
                            var key = result.IsDBNull(1) ? null : result.GetStringLoose(1);

                            LambdaLogger.Log($"GetJobStatus: jobId={jobId} status={status} resultUrl={key}");

                            return new
                            {
                                status,
                                jobId,
                                resultUrl = key,
                                fileName = (string)null,
                                fileContentBase64 = (string)null
                            };
                        }

                        throw new Exception("Job not found");
                    }
                }
            }
        }
    }
}
