using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace sserr.Common
{
    public class S3Client
    {
        protected string AccessKey { get; }
        protected string SecretKey { get; }
        protected string BucketName { get; }
        protected RegionEndpoint RegionEndpoint { get; }

        private AmazonS3Client _client;
        public AmazonS3Client Client
        {
            get
            {
                if (_client == null)
                {
                    _client = new AmazonS3Client(AccessKey, SecretKey, RegionEndpoint);
                }

                return _client;
            }
        }

        public S3Client(string accessKey, string secretKey, string bucketName)
        {
            AccessKey = accessKey;
            SecretKey = secretKey;
            BucketName = bucketName;
            RegionEndpoint = RegionEndpoint.USEast1;
        }

        public S3Client(string accessKey, string secretKey, string bucketName, RegionEndpoint regionEndpoint)
        {
            AccessKey = accessKey;
            SecretKey = secretKey;
            BucketName = bucketName;
            RegionEndpoint = regionEndpoint;
        }

        public async Task<IEnumerable<string>> ListObjects(string folder)
        {
            var retList = new List<string>();
            ListObjectsV2Response response;
            ListObjectsV2Request request = new ListObjectsV2Request()
            {
                BucketName = BucketName,
                Prefix = folder
            };

            response = await Client.ListObjectsV2Async(request);

            foreach (var obj in response.S3Objects)
            {
                retList.Add(obj.Key);
            }

            return retList;
        }

        public async Task PublishObject(string key, Stream value, string contentType)
        {
            PutObjectResponse response;
            PutObjectRequest request = new PutObjectRequest
            {
                BucketName = BucketName,
                Key = key,
                InputStream = value,
                ContentType = contentType
            };

            response = await Client.PutObjectAsync(request);
        }

        public async Task<Tuple<Stream, string>> GetObject(string key)
        {
            GetObjectResponse response;
            GetObjectRequest request = new GetObjectRequest
            {
                BucketName = BucketName,
                Key = key,
            };

            response = await Client.GetObjectAsync(request);

            return new Tuple<Stream, string>(response.ResponseStream, response.Headers["Content-Type"]);
        }

        public string GeneratePresignedURL(string objectKey, double expiryMinutes = 30)
        {
            var request = new GetPreSignedUrlRequest()
            {
                BucketName = BucketName,
                Key = objectKey,
                Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
            };
                
            return Client.GetPreSignedURL(request);
        }

        public async Task<bool> ModifyObjectRetentionPeriod(
            string bucketName,
            string objectKey, 
            ObjectLockRetentionMode retention, 
            DateTime retainUntilDate)
        {

            var request = new PutObjectRetentionRequest()
            {
                BucketName = bucketName,
                Key = objectKey,
                Retention = new ObjectLockRetention()
                {
                    Mode = retention,
                    RetainUntilDate = retainUntilDate
                }
            };

            var response = await Client.PutObjectRetentionAsync(request);
            return response.HttpStatusCode == System.Net.HttpStatusCode.OK;
        }
    }
}
