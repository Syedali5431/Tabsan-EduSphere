# Fills the demo schools with data: 01-School-Records.sql with sqlcmd, then 02-Learning-Activity.mjs, 05-School-Life-Demo.mjs,
# 06-School-Reports-Demo.mjs and 07-More-Demo-Data.mjs through the API, and 09-Wellbeing-Of-Past-Weeks.sql with sqlcmd (05 to 09 also need the demo admin and parent from
# 04-Demo-Login-Accounts.sql; they are skipped with a note when those are missing).
# Usage:  .\Run-School-Demo-Data.ps1 [-Server "localhost\SQLEXPRESS"] [-Database "Tabsan-EduSphere"] [-Api "http://localhost:5181/api/v1"]
#                                    [-RecordsOnly | -ActivityOnly] [-SkipSchoolLife]
# The API must be running for 02 and 05 to 07 (they are skipped with -RecordsOnly; -SkipSchoolLife leaves out 05 to 09).
param(
    [string]$Server = "localhost\SQLEXPRESS",
    [string]$Database = "Tabsan-EduSphere",
    [string]$Api = "http://localhost:5181/api/v1",
    [switch]$RecordsOnly,
    [switch]$ActivityOnly,
    [switch]$SkipSchoolLife
)
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

if (-not $ActivityOnly) {
    Write-Host "== 01-School-Records.sql" -ForegroundColor Cyan
    # -b stops on SQL errors; -f 65001 reads the file as UTF-8; -C trusts the server's own certificate (SQL Express).
    & sqlcmd -S $Server -d $Database -C -b -f 65001 -W -i (Join-Path $here "01-School-Records.sql")
    if ($LASTEXITCODE -ne 0) { throw "01-School-Records.sql failed (sqlcmd exit code $LASTEXITCODE)." }
}

if (-not $RecordsOnly) {
    Write-Host "== 02-Learning-Activity.mjs ($Api)" -ForegroundColor Cyan
    try { Invoke-WebRequest -Uri (($Api -replace '/api/v1/?$', '') + "/health") -UseBasicParsing -TimeoutSec 10 | Out-Null }
    catch { throw "The API is not answering at $Api. Start it, then run: .\Run-School-Demo-Data.ps1 -ActivityOnly" }
    & node (Join-Path $here "02-Learning-Activity.mjs") $Api
    if ($LASTEXITCODE -ne 0) { throw "02-Learning-Activity.mjs reported problems (exit code $LASTEXITCODE); it is safe to run again." }

    if (-not $SkipSchoolLife) {
        Write-Host "== 05-School-Life-Demo.mjs ($Api)" -ForegroundColor Cyan
        $parent = & sqlcmd -S $Server -d $Database -C -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM users WHERE Username = 'demo.parent'"
        if ("$parent".Trim() -ne "1") { Write-Host "Skipped: run 04-Demo-Login-Accounts.sql first (05 to 09 use demo.admin and demo.parent)." -ForegroundColor Yellow }
        else {
            & node (Join-Path $here "05-School-Life-Demo.mjs") $Api
            if ($LASTEXITCODE -ne 0) { throw "05-School-Life-Demo.mjs reported problems (exit code $LASTEXITCODE); it is safe to run again." }
            Write-Host "== 06-School-Reports-Demo.mjs ($Api)" -ForegroundColor Cyan
            & node (Join-Path $here "06-School-Reports-Demo.mjs") $Api
            if ($LASTEXITCODE -ne 0) { throw "06-School-Reports-Demo.mjs reported problems (exit code $LASTEXITCODE); it is safe to run again." }
            Write-Host "== 07-More-Demo-Data.mjs ($Api)" -ForegroundColor Cyan
            & node (Join-Path $here "07-More-Demo-Data.mjs") $Api
            if ($LASTEXITCODE -ne 0) { throw "07-More-Demo-Data.mjs reported problems (exit code $LASTEXITCODE); it is safe to run again." }
            Write-Host "== 09-Wellbeing-Of-Past-Weeks.sql" -ForegroundColor Cyan
            & sqlcmd -S $Server -d $Database -C -b -f 65001 -W -i (Join-Path $here "09-Wellbeing-Of-Past-Weeks.sql")
            if ($LASTEXITCODE -ne 0) { throw "09-Wellbeing-Of-Past-Weeks.sql failed (sqlcmd exit code $LASTEXITCODE)." }
        }
    }
}
