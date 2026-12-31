/* 392: Radio Check pages (RadioCheckV2, ActiveGuardSinglePage, InActiveGuardSinglePage) - speed up the active
   guards table. Safe to re-run. Changes no data.

   1. sp_GetActiveGuardDetailsForRC worked out "completed rounds" for every activity row by converting the
      time zone of all scans the site has ever had. It could pass the 30 second command timeout, after which the
      page retried up to 5 times. It now does this once per site and only looks at recent scans.
      It also groups on ids instead of the long HTML text columns, so it no longer waits for a large memory grant.
      Columns, values, row order and logic are the same.
   2. IX_ClientSiteSmartWandTagsHitLogs_Performance gets HitUtcDateTime as a key column (it was an included
      column), so recent scans can be found directly.
   3. New index on GuardLogins.OnDuty: the patrol car summary, called by every Radio Check page, read the whole
      table to find today's logins.

   Both tables are locked for writes while their index is built, so run this at a quiet time. */

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes i
    JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 3
    JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id AND c.name = 'HitUtcDateTime'
    WHERE i.name = 'IX_ClientSiteSmartWandTagsHitLogs_Performance'
      AND i.object_id = OBJECT_ID('ClientSiteSmartWandTagsHitLogs'))
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ClientSiteSmartWandTagsHitLogs_Performance' AND object_id = OBJECT_ID('ClientSiteSmartWandTagsHitLogs'))
        CREATE NONCLUSTERED INDEX [IX_ClientSiteSmartWandTagsHitLogs_Performance]
            ON [dbo].[ClientSiteSmartWandTagsHitLogs] ([LoggedInClientSiteId], [TagUId], [HitUtcDateTime])
            WITH (DROP_EXISTING = ON, MAXDOP = 1)
    ELSE
        CREATE NONCLUSTERED INDEX [IX_ClientSiteSmartWandTagsHitLogs_Performance]
            ON [dbo].[ClientSiteSmartWandTagsHitLogs] ([LoggedInClientSiteId], [TagUId], [HitUtcDateTime])
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_GuardLogins_OnDuty' AND object_id = OBJECT_ID('GuardLogins'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_GuardLogins_OnDuty]
        ON [dbo].[GuardLogins] ([OnDuty])
        INCLUDE ([GuardId], [ClientSiteId])
        WITH (MAXDOP = 1)
END
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[sp_GetActiveGuardDetailsForRC]
AS
BEGIN
    SET NOCOUNT ON;

    /* Activity counts per site and guard. Grouped here on the ids alone: grouping the final result on its long
       HTML text columns needed a large memory grant, which the query then had to wait for. */
    CREATE TABLE #Activity (ClientSiteId int NOT NULL, GuardId int NOT NULL, LogBook int NOT NULL, KeyVehicle int NOT NULL,
        IncidentReport int NOT NULL, SmartWands int NOT NULL, LatestDate datetime2 NULL, PRIMARY KEY (ClientSiteId, GuardId));

    INSERT INTO #Activity (ClientSiteId, GuardId, LogBook, KeyVehicle, IncidentReport, SmartWands, LatestDate)
    SELECT
        A.ClientSiteId,
        A.GuardId,
        SUM(CASE WHEN RTRIM(A.ActivityType)='LB' THEN 1 ELSE 0 END),
        SUM(CASE WHEN RTRIM(A.ActivityType)='KV' THEN 1 ELSE 0 END),
        SUM(CASE WHEN RTRIM(A.ActivityType)='IR' THEN 1 ELSE 0 END),
        SUM(CASE WHEN RTRIM(A.ActivityType)='SW' THEN 1 ELSE 0 END),
        MAX(MaxActivity.LatestDate)
    FROM ClientSiteRadioChecksActivityStatus as A
    CROSS APPLY (
        SELECT MAX(v) as LatestDate
        FROM (VALUES 
            (A.LastIRCreatedTime), 
            (A.LastKVCreatedTime), 
            (A.LastLBCreatedTime), 
            (A.LastSWCreatedTime)
        ) as value(v)
    ) as MaxActivity
    WHERE
        A.ClientSiteId IS NOT NULL
        AND A.GuardId IS NOT NULL
        AND NOT (
            A.GuardLoginTime IS NOT NULL 
            AND NOT EXISTS (
                SELECT 1 
                FROM ClientSiteRadioChecksActivityStatus ActivityCheck 
                WHERE ActivityCheck.ClientSiteId = A.ClientSiteId 
                  AND ActivityCheck.GuardId = A.GuardId 
                  AND ActivityCheck.ActivityType IS NOT NULL
            )
        )
        AND NOT EXISTS (
            SELECT 1 
            FROM RCActionList rca 
            WHERE rca.ClientSiteID = A.ClientSiteId 
              AND rca.IsRCBypass = 1
        )
    GROUP BY A.ClientSiteId, A.GuardId
    OPTION (LOOP JOIN, ORDER GROUP, MAXDOP 1);

    /* Completed rounds per site: the lowest number of scans today (site-local date) across the site's tags.
       Worked out once per site instead of once per activity row. The HitUtcDateTime range only stops the
       site's whole scan history being time zone converted: a site-local "today" always starts less than
       2 days before the current UTC time, so the exact date check below still decides which scans count.
       Written as one index seek per tag, with no grouping, so that it needs no memory grant. */
    CREATE TABLE #SiteRounds (ClientSiteId int NOT NULL PRIMARY KEY, CompletedRounds int NULL);

    INSERT INTO #SiteRounds (ClientSiteId, CompletedRounds)
    SELECT s.ClientSiteId, r.CompletedRounds
    FROM (
        SELECT a.ClientSiteId, MAX(ISNULL(kpi.TimezoneString, 'AUS Eastern Standard Time')) as Tz
        FROM #Activity a
        LEFT JOIN ClientSiteKpiSettings kpi ON kpi.ClientSiteId = a.ClientSiteId
        GROUP BY a.ClientSiteId
    ) as s
    OUTER APPLY (
        /* A tag listed more than once for the site counts its scans once per listing, as before */
        SELECT MIN(Listed.Listings * Scans.ScanCount) as CompletedRounds
        FROM ClientSiteSmartWandTags t
        CROSS APPLY (
            SELECT COUNT(*) as Listings
            FROM ClientSiteSmartWandTags same
            WHERE same.ClientSiteId = t.ClientSiteId AND same.UId = t.UId AND same.IsDeleted = 0 AND same.FqBypass = 0
        ) as Listed
        CROSS APPLY (
            SELECT COUNT(*) as ScanCount
            FROM ClientSiteSmartWandTagsHitLogs h
            WHERE h.LoggedInClientSiteId = t.ClientSiteId
                AND h.TagUId = t.UId
                AND h.HitUtcDateTime >= DATEADD(day, -2, GETUTCDATE())
                AND CAST(h.HitUtcDateTime AT TIME ZONE 'UTC' AT TIME ZONE s.Tz AS DATE)
                    = CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'UTC' AT TIME ZONE s.Tz AS DATE)
        ) as Scans
        WHERE t.ClientSiteId = s.ClientSiteId
            AND t.IsDeleted = 0
            AND t.FqBypass = 0
    ) as r
    OPTION (LOOP JOIN, ORDER GROUP, MAXDOP 1);

    SELECT   
        a.ClientSiteId,
        a.GuardId,
        '<a ><i class="fa fa-envelope clickenvelope" style="cursor: pointer;" data-target="#pushNoTificationsControlRoomModal" data-toggle="modal" data-id="'+ cast(a.ClientSiteId as varchar)+'"></i> </a>
<i class="fa fa-building clickbuilding" style="cursor: pointer;" data-target="#pushNoTificationsControlRoomModal" data-toggle="modal" data-id="'+ cast(a.ClientSiteId as varchar)+'" aria-hidden="true"></i> '+b.Name +'&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp <span class="small"> <i class="fa fa-phone" aria-hidden="true"></i>'+ ISNULL(b.LandLine, '') + '</span>' as SiteName,
        '<i class="fa fa-location" aria-hidden="true"></i> '+ b.Address as Address,
        b.Gps as GPS,
        c.Name + CASE WHEN c.Initial IS NOT NULL THEN ' ['+c.Initial+']' ELSE '' END as GuardName,
        a.LogBook * ISNULL(d.Checks, 1) as LogBook,
        a.KeyVehicle * ISNULL(d.Checks, 1) as KeyVehicle,
        a.IncidentReport * ISNULL(d.Checks, 1) as IncidentReport,
        a.SmartWands * ISNULL(d.Checks, 1) as SmartWands,
        b.LandLine,
        d.RadioCheckStatusId as RcStatus,
        d.Status as Status,
        rm.Name as RcColor,
        rm.ColorId as RcColorId,
        b.Name as OnlySiteName,
        DATEDIFF(MINUTE, a.LatestDate, GETDATE()) as [LatestDate],
        CASE WHEN DATEDIFF(MINUTE, a.LatestDate, GETDATE()) > 80 THEN 1 ELSE 0 END as ShowColor,
        0 as hasmartwand,
        /* Map Scores to Colors */
        CASE ISNULL(ghs.HR1_Score, 0)
			WHEN 4 THEN 'Orange'
            WHEN 3 THEN 'Red'
            WHEN 2 THEN 'Yellow'
            WHEN 1 THEN 'Green'
            ELSE 'Grey'
        END as HR1,
        CASE ISNULL(ghs.HR2_Score, 0)
           WHEN 4 THEN 'Orange'
		   WHEN 3 THEN 'Red'
            WHEN 2 THEN 'Yellow'
            WHEN 1 THEN 'Green'
            ELSE 'Grey'
        END as HR2,
        CASE ISNULL(ghs.HR3_Score, 0)
            WHEN 4 THEN 'Orange'
			WHEN 3 THEN 'Red'
            WHEN 2 THEN 'Yellow'
            WHEN 1 THEN 'Green'
            ELSE 'Grey'
        END as HR3,
        b.State as State,
        /* Completed rounds */
        ISNULL(RoundsCalc.CompletedRounds, 0) as CompletedRounds,
        0 as haswandtags,
        '' as PatrolFqForDayOrHour,
        CASE b.PatrolTourMode
            WHEN 0 THEN 'STND'
            WHEN 1 THEN 'PCAR'
            WHEN 2 THEN 'INSP'
            ELSE 'Unknown'
        END as TourMode
    FROM #Activity as A
    LEFT JOIN ClientSites as b ON A.ClientSiteId = b.Id
    LEFT JOIN Guards as c ON a.GuardId = c.Id
    /* Checks: a guard with several identical active radio checks has its counts multiplied, as before */
    LEFT JOIN (
        SELECT ClientSiteId, GuardId, RadioCheckStatusId, Status, COUNT(*) as Checks
        FROM clientSiteRadioChecks
        WHERE Active = 1
        GROUP BY ClientSiteId, GuardId, RadioCheckStatusId, Status
    ) as d ON d.ClientSiteId = A.ClientSiteId AND d.GuardId = a.GuardId
    LEFT JOIN (
        SELECT rcs.Id as StatusId, rcsc.Name, rcsc.Id as ColorId 
        FROM RadioCheckStatus rcs 
        JOIN RadioCheckStatusColor rcsc ON rcsc.Id = rcs.RadioCheckStatusColorId
    ) as rm ON rm.StatusId = d.RadioCheckStatusId
    /* HR status scores: Orange (4) > Red (3) > Yellow (2) > Green (1) > Grey (0/NULL) */
    OUTER APPLY (
        SELECT
            MAX(CASE WHEN hrg.Name LIKE 'HR1%' THEN 
                CASE 
                    WHEN gcl.DateType = 1 THEN 1 -- Green (No Expiry)
					WHEN gcl.ExpiryDate < GETDATE() 
					 AND gcl.IsPending = 1
					 AND DATEDIFF(day, gcl.ExpiryDate, GETDATE()) < 60 
					 THEN 4 -- Orange (Expired but Pending within 60 days)
                    WHEN gcl.ExpiryDate < GETDATE() THEN 3 -- Red (Expired)
                    WHEN gcl.ExpiryDate < DATEADD(day, 45, GETDATE()) THEN 2 -- Yellow (Expiring Soon)
                    ELSE 1 -- Green
                END
            END) as HR1_Score,
            MAX(CASE WHEN hrg.Name LIKE 'HR2%' THEN 
                CASE 
                    WHEN gcl.DateType = 1 THEN 1
					WHEN gcl.ExpiryDate < GETDATE() 
         AND gcl.IsPending = 1
         AND DATEDIFF(day, gcl.ExpiryDate, GETDATE()) < 60 
         THEN 4 -- Orange (Expired but Pending within 60 days)
                    WHEN gcl.ExpiryDate < GETDATE() THEN 3
                    WHEN gcl.ExpiryDate < DATEADD(day, 45, GETDATE()) THEN 2
                    ELSE 1
                END
            END) as HR2_Score,
            MAX(CASE WHEN hrg.Name LIKE 'HR3%' THEN 
                CASE 
                    WHEN gcl.DateType = 1 THEN 1
					WHEN gcl.ExpiryDate < GETDATE() 
         AND gcl.IsPending = 1
         AND DATEDIFF(day, gcl.ExpiryDate, GETDATE()) < 60 
         THEN 4 -- Orange (Expired but Pending within 60 days)
                    WHEN gcl.ExpiryDate < GETDATE() THEN 3
                    WHEN gcl.ExpiryDate < DATEADD(day, 45, GETDATE()) THEN 2
                    ELSE 1
                END
            END) as HR3_Score
        FROM GuardComplianceLicense gcl
        JOIN HRGroups hrg ON gcl.HrGroup = hrg.Id
        WHERE gcl.GuardId = a.GuardId
    ) as ghs
    /* Completed rounds, calculated once per site above */
    LEFT JOIN #SiteRounds as RoundsCalc ON RoundsCalc.ClientSiteId = A.ClientSiteId
    WHERE c.IsActive = 1
        AND c.IsRCBypass = 0
    ORDER BY a.ClientSiteId, a.GuardId
    OPTION (LOOP JOIN, MAXDOP 1);
END
GO
