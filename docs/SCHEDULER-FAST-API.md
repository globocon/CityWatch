# Scheduler fast API

Performance copies of three nightly scheduler calls. The original calls and every function behind them
are unchanged, so falling back means pointing the scheduler at the old URL again.

| Original call | Fast call | App |
|---|---|---|
| `/api/SiteLogNew/Upload` | `/api/SiteLogFast/Upload` | CityWatch.Web |
| `/api/SiteLogNew/UploadSecondRun` | `/api/SiteLogFast/UploadSecondRun` | CityWatch.Web |
| `/api/KpiReport/Upload` | `/api/KpiReportFast/Upload` | CityWatch.Kpi |

Weekly and monthly dumps, KPI schedules, Run Now, timesheet and key vehicle uploads keep using the original code.

## Going live

1. Run `DbScript/391_Create_Index_DailyClientSiteKpis_ClientSiteId_Date.sql`.
2. Deploy CityWatch.Web and CityWatch.Kpi.
3. In the Windows scheduler, **replace** each old URL with the fast one. Never run both on the same night:
   both email the clients and both write the same Dropbox files.

To fall back, put the old URL back. The index can stay.

## What to watch

- Site logs: `SiteLogUploadHistory`. Fast runs start with `---Scheduler Start (Fast)---` or
  `---Scheduler Start Second run (Fast)---`; look for `Error Message :` rows, and compare the number of
  `Dropboxupload Status True` rows with an earlier night.
- KPI: `KpiDataImportJobs` (`Success`, `StatusMessage`, and `CreatedDate` to `CompletedDate`) and the
  application log lines starting `KpiReportFast:`. "Dropbox could not be read for N day(s), stored image
  counts kept" means Dropbox failed even after five attempts.

## What is different

| Fix | Where |
|---|---|
| 1. The log book is read by id, not by loading every log book for each PDF. History rows use their own DbContext | `ClientDataProvider.GetActiveClientSiteLogBookById`, `SiteLogUploadFastService` |
| 2. A report's images are read in one query, not one or two per entry | `GuardLogReportFastGenerator` |
| 3. Dropbox photo count: five day folders at a time, one sign-in per app, retries | `DropboxImageCountFastService` |
| 4. A month of KPI rows is read once, not once per day; new index | `ImportDataFastService`, DbScript 391 |
| 5. The KPI PDF is drawn by the same `ReportGenerator`, with repeated lookups remembered for that report | `ReportUploadFastService`, see `FAST-REPORT-GENERATOR.md` |

Behaviour that differs on purpose:

- **Photo counts when Dropbox fails.** The original stores 0 for every day it could not read. The fast
  import retries, and if that fails keeps the count already stored.
- **Drawing a KPI PDF no longer changes the database.** `ReportGenerator` alters guard and shift records
  in memory (an empty enrolment date becomes 01-Jan-2022). In the original, the next site's save could
  write those changes to the database. A guard without an enrolment date may therefore show the date as
  empty where a value written that way would have shown 01-Jan-2022.
- **A Dropbox folder that cannot be created** is logged and the site's other folders are still created.

Copied unchanged, though it looks like a bug: smart wand and fusion log books are looked up without the
site id, so only one site of each type is marked as uploaded per day.

## Checking the reports are the same

```
dotnet test CityWatch.Web.Tests --filter "FullyQualifiedName~SiteLogFastServiceTests"
dotnet test CityWatch.Web.Tests --filter "TestCategory=SiteLogFastIntegration"
```

The first compares every step of both services without a database. The second compares real PDFs page by
page (text, links, images) and needs the local database; it only reads, and takes several minutes.

Comparing two live PDFs by hand can show differences that neither version causes. Fusion and smart wand rows
are sorted by time only, so rows with the same time can swap places between two runs of the same code (seen
on 3 of 10 log books). An image is left out if the image storage does not answer. The second test therefore
gives both versions the same rows and the same downloaded images. Because the images are downloaded while the
original runs, the times it prints flatter the fast version.

## Deleting the original code

The code to delete is marked `TO BE DELETED (SCHEDULER-FAST-API)`. Nothing is deleted yet. Once the fast
calls have run long enough without problems, paste this to Claude Code:

```
The fast scheduler API has run in production without problems, so remove the code it replaces.
Read docs/SCHEDULER-FAST-API.md, then search the repo for "TO BE DELETED (SCHEDULER-FAST-API)".

1. First confirm with me that no Windows scheduler task still calls /api/SiteLogNew/Upload,
   /api/SiteLogNew/UploadSecondRun or /api/KpiReport/Upload.
2. Work on a new branch from master. Delete the marked controller actions, methods and interface members.
3. Then delete private methods, constructor parameters and usings that nothing references any more.
   Check every reference first. Keep whatever the weekly/monthly dumps, KPI schedules, Run Now, the
   dashboard, or the timesheet and key vehicle uploads still use. In particular keep UploadWeekly and
   UploadMonthly, SiteLogUploadService.GetLogFilePath, GuardLogReportGenerator,
   KeyVehicleLogReportGenerator, ImportDataService, and the Dropbox folder helpers in ReportUploadService.
4. Move the tests that call ProcessDailyGuardLogsNew or ProcessDailyGuardLogsSecondRunNew
   (PcarScheduleTests, PcarScheduleIntegrationTests) to SiteLogUploadFastService so their coverage is
   kept. Delete SiteLogFastServiceTests, which compares with the deleted code.
5. Build CityWatch.sln, run the tests, update docs/SCHEDULER-FAST-API.md, and show me the diff before
   committing.
```
