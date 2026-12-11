/* 390: Allowances on roster shifts (P9 Issue 33, steps 4-5).

   Add/Edit Shift (Booking, and the Guard Roster popup) has an "Allowances" picker. Each shift can
   carry any number of allowances from the Allowances master (Admin > Settings > HR Settings >
   Allowances), but the same allowance only ONCE per shift (UQ_RosterScheduleAllowances_Shift_Allowance).

   The allowance is paid ON TOP of the shift pay, never mixed into it. Amounts are worked out at
   read time from the Allowances master (RosterAllowanceHelper), by its FQ:
       Per hr    - rate x shift hours
       Per shift - rate, once per shift
       Per day   - rate, once per guard per day (per site)
       Per week  - rate, once per guard per roster week (per site); saving a shift with a weekly
                   allowance also tags the guard's other Mon-Fri shifts at that site that week, but it
                   is still paid once
       Per Km    - rate (no km figure is captured on a shift yet)

   Rows go when the shift is hard-deleted (ON DELETE CASCADE).

   Safe to re-run. */

IF OBJECT_ID('dbo.RosterScheduleAllowances', 'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RosterScheduleAllowances]
    (
        [Id]               INT IDENTITY(1,1) NOT NULL,
        [RosterScheduleId] INT NOT NULL,
        [AllowanceId]      INT NOT NULL,
        [CreatedDate]      DATETIME NOT NULL CONSTRAINT [DF_RosterScheduleAllowances_CreatedDate] DEFAULT (GETDATE()),
        CONSTRAINT [PK_RosterScheduleAllowances] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_RosterScheduleAllowances_RosterSchedules] FOREIGN KEY ([RosterScheduleId])
            REFERENCES [dbo].[RosterSchedules] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_RosterScheduleAllowances_Allowances] FOREIGN KEY ([AllowanceId])
            REFERENCES [dbo].[Allowances] ([Id]),
        CONSTRAINT [UQ_RosterScheduleAllowances_Shift_Allowance] UNIQUE ([RosterScheduleId], [AllowanceId])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RosterScheduleAllowances_AllowanceId'
               AND object_id = OBJECT_ID('dbo.RosterScheduleAllowances'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_RosterScheduleAllowances_AllowanceId]
        ON [dbo].[RosterScheduleAllowances] ([AllowanceId]);
END
GO
