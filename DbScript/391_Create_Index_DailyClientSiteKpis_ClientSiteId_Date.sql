/* 391: the KPI import (api/KpiReportFast/Upload, api/KpiReport/Upload, Run Now) reads and updates a site's
   daily KPI rows by site and date. The table has only its primary key, so every read scans all of it.
   Changes no data. Not unique, so it cannot fail on existing rows. Safe to re-run. */

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DailyClientSiteKpis_ClientSiteId_Date' AND object_id = OBJECT_ID('DailyClientSiteKpis'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_DailyClientSiteKpis_ClientSiteId_Date]
        ON [DailyClientSiteKpis] ([ClientSiteId], [Date])
END
GO
