using Amazon.Lambda.Core;
using System;

namespace sserr.Common
{
    public class MockLambdaContext : Amazon.Lambda.Core.ILambdaContext
    {
        private Amazon.Lambda.Core.ICognitoIdentity _identity;

        public MockLambdaContext(Amazon.Lambda.Core.ICognitoIdentity identity)
        {
            _identity = identity;
        }

        public string AwsRequestId => throw new NotImplementedException();

        public IClientContext ClientContext => throw new NotImplementedException();

        public string FunctionName => throw new NotImplementedException();

        public string FunctionVersion => throw new NotImplementedException();

        public ICognitoIdentity Identity => _identity;

        public string InvokedFunctionArn => throw new NotImplementedException();

        public ILambdaLogger Logger => throw new NotImplementedException();

        public string LogGroupName => throw new NotImplementedException();

        public string LogStreamName => throw new NotImplementedException();

        public int MemoryLimitInMB => throw new NotImplementedException();

        public TimeSpan RemainingTime => throw new NotImplementedException();
    }

    public class MockCognitoIdentity : Amazon.Lambda.Core.ICognitoIdentity
    {
        public string IdentityId
        {
            get;
        }

        public string IdentityPoolId
        {
            get;
        }

        public MockCognitoIdentity(string identityId, string identityPoolId)
        {
            IdentityId = identityId;
            IdentityPoolId = identityPoolId;
        }
    }
}
