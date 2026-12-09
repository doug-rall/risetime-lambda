# Sesame Street Hooperstore: Lambda backend

.NET Lambda projects (Admin, DataObjectCreator, ReportGenerator, RulesEngine, SearchProvider), shared library (Common), and Setup (CloudFormation templates, buildspecs, SQL change scripts).

Secrets are not in this repo. Supply these at deploy time:

- `Cognito_TempPassword` (environment variable for the Admin Lambda)
- `Templates/config.json`: `StaticAssetsS3BucketAccessKey`, `StaticAssetsS3BucketSecretKey`, `ReportsUrl`, `ReportsPass` are placeholders
- `Config.LoadDevelopmentDefaults()` reads local-only values from `LOCAL_*` environment variables (S3 keys, MySQL connection string, Reports URL and password)
- Database credentials come from AWS Secrets Manager
