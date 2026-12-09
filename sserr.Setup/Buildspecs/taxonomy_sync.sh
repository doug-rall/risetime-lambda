#!/bin/bash
# Nightly Airtable -> goals / languages taxonomy sync. Run from the repository root by the CodeBuild project in
# Templates/taxonomy_sync.json (see taxonomy_sync_buildspec.yml for the bootstrap that clones the repo and calls this).
#
# Environment:
#   AIRTABLE_PAT, AIRTABLE_BASE_ID, AIRTABLE_GOALS_TABLE, AIRTABLE_LANGUAGES_TABLE   (the token is never printed)
#   DB_SECRET_ARN        RDS connection secret for this environment
#   EXPECT_HOST          refuse to run against any other database host
#   TARGET               uat | prod (report folder)
#   REPORT_BUCKET        report goes to s3://$REPORT_BUCKET/taxonomy-sync/$TARGET/<timestamp>/
#   MAX_SHRINK_PERCENT   refuse to apply when Airtable returns this much fewer nodes than the database holds (default 5)
#   APPLY                1 (default) applies; 0 fetches, checks and writes the report only

set -uo pipefail

export AWS_DEFAULT_REGION=${AWS_DEFAULT_REGION:-us-east-1}
RUN_ID=$(date -u +%Y%m%dT%H%M%SZ)
OUT=/tmp/sync-$RUN_ID
mkdir -p "$OUT"
RESULT=failed

# The report is written whether the run worked or not.
report() {
  {
    echo "result: $RESULT"
    echo "target: $TARGET   apply: ${APPLY:-1}"
    echo "build id: ${CODEBUILD_BUILD_ID:-local}"
  } > "$OUT/status.txt"
  aws s3 cp "$OUT" "s3://$REPORT_BUCKET/taxonomy-sync/$TARGET/$RUN_ID/" --recursive --only-show-errors \
    && echo "report: s3://$REPORT_BUCKET/taxonomy-sync/$TARGET/$RUN_ID/"
}
trap report EXIT

fail() { echo "SYNC FAILED: $*"; exit 1; }

command -v mysql > /dev/null || { apt-get update -qq && apt-get --assume-yes -qq install default-mysql-client > /dev/null; } || fail "could not install the mysql client"

aws secretsmanager get-secret-value --secret-id "$DB_SECRET_ARN" --query SecretString --output text > /tmp/db.json || fail "could not read the database secret"
MYSQL_HOST=$(python3 -c "import json; print(json.load(open('/tmp/db.json'))['host'])")
MYSQL_USER=$(python3 -c "import json; print(json.load(open('/tmp/db.json'))['username'])")
export MYSQL_PWD=$(python3 -c "import json; print(json.load(open('/tmp/db.json'))['password'])")
rm -f /tmp/db.json

[ "$MYSQL_HOST" = "$EXPECT_HOST" ] || fail "secret points at $MYSQL_HOST, expected $EXPECT_HOST"
echo "target host OK: $MYSQL_HOST"

sql() { mysql -h "$MYSQL_HOST" -u "$MYSQL_USER" -D sserr_dev "$@"; }

echo "=== fetch from Airtable and build the scripts"
dotnet run --project sserr.Setup/sserr.Setup.csproj -c Release -- sync-airtable "$OUT" 2>&1 | tee "$OUT/fetch.log"
[ "${PIPESTATUS[0]}" -eq 0 ] || fail "fetch or script generation failed (see fetch.log)"

# Refuse to apply when Airtable came back with far fewer nodes than the database holds: that is a bad fetch, not an edit.
MAX=${MAX_SHRINK_PERCENT:-5}
check() {
  local name="$1" new_rows="$2" db_rows="$3"
  echo "$name: airtable $new_rows, database $db_rows (max shrink ${MAX}%)"
  if [ "$db_rows" -gt 0 ] && [ $(( new_rows * 100 )) -lt $(( db_rows * (100 - MAX) )) ]; then
    fail "$name shrank by more than ${MAX}%"
  fi
}
GOALS_DB=$(sql -N -e "SELECT COUNT(*) FROM KeyValuePair WHERE setId = UNHEX('D4C6998BBB10BA45A6EED4515CDBA4A7') AND code IS NOT NULL AND isActive = 1") || fail "could not count goals"
LANG_DB=$(sql -N -e "SELECT COUNT(*) FROM KeyValuePair WHERE setId = UNHEX('F06D76BF8A364373B82397AC738E68AD') AND externalId IS NOT NULL AND isActive = 1") || fail "could not count languages"
check goals "$(grep -c "^( '" "$OUT/goals_sync.sql")" "$GOALS_DB"
check languages "$(grep -c "^( '" "$OUT/languages_sync.sql")" "$LANG_DB"

if [ "${APPLY:-1}" = "0" ]; then
  echo "=== APPLY=0: report only, database untouched"
else
  echo "=== apply goals"
  sql --table < "$OUT/goals_sync.sql" 2>&1 | tee "$OUT/goals_apply.log"
  [ "${PIPESTATUS[0]}" -eq 0 ] || fail "goals script failed (see goals_apply.log)"
  echo "=== apply languages"
  sql --table < "$OUT/languages_sync.sql" 2>&1 | tee "$OUT/languages_apply.log"
  [ "${PIPESTATUS[0]}" -eq 0 ] || fail "languages script failed (see languages_apply.log)"
fi

RESULT=ok
echo "sync finished: $RESULT"
