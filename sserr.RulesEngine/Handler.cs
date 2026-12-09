using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using sserr.Common;
using System.Diagnostics;
using System;

namespace sserr.RulesEngine
{
    public enum RulesEngineAction
    {
        ping = 9999,
        selftest = 9998
    }

    public class Handler
    {
        // Request-level logging (see AppLog). The real work is in ExecuteCore.
        public RulesEngineResponse Execute(APIGatewayProxyRequest request, ILambdaContext context)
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
                var response = ExecuteCore(request, context);

                if (!AppLog.IsWarmer(action) && AppLog.IsEnabled("rules", AppLogLevel.Info))
                {
                    AppLog.Info("rules", "request", new { action, query = AppLog.SafeQuery(request?.QueryStringParameters, 300), status = (int?)null, ms = timer.ElapsedMilliseconds });
                }

                return response;
            }
            catch (Exception ex)
            {
                if (!AppLog.IsWarmer(action))
                {
                    AppLog.Error("rules", "failed", new { action, query = AppLog.SafeQuery(request?.QueryStringParameters, 300), error = ex.Message, detail = ex.ToString(), ms = timer.ElapsedMilliseconds });
                }

                throw;
            }
        }

        private RulesEngineResponse ExecuteCore(APIGatewayProxyRequest request, ILambdaContext context)
        {
            using (var dataContext = new DataContext())
            {
                dataContext.EnsureDbSetup();

                var action = (RulesEngineAction)Enum.Parse(typeof(RulesEngineAction), request.QueryStringParameters["a"]);

                switch (action)
                {
                    case RulesEngineAction.ping:
                        {
                            LambdaLogger.Log("PONG!");
                            return new RulesEngineResponse(action, "PONG!");
                        }
                    case RulesEngineAction.selftest:
                        {
                            LambdaLogger.Log("Start Self Test.");



                            LambdaLogger.Log("End Self Test.");
                            return new RulesEngineResponse(action, "OK!");
                        }
                }

                return new RulesEngineResponse();
            }
        }
    }
}
