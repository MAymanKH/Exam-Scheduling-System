/* ============================================================
   Scheduling module - Schedules, Exams, ExamAllocations
   Database : ExamSchedulingSystemDB (SQL Server)
   Depends on: Courses, Rooms, TimeSlots (created by teammates)
   Safe to re-run: every object is created only if missing.
   ============================================================ */
IF DB_ID('ExamSchedulingSystemDB') IS NULL
    CREATE DATABASE ExamSchedulingSystemDB;
GO
USE ExamSchedulingSystemDB;
GO

/* ---------- Schedules ---------- */
IF OBJECT_ID('dbo.Schedules', 'U') IS NULL
CREATE TABLE dbo.Schedules
(
    ScheduleID INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_Schedules PRIMARY KEY,
    CreatedAt  DATETIME2 NOT NULL
        CONSTRAINT DF_Schedules_CreatedAt DEFAULT SYSDATETIME(),
    Status     VARCHAR(20) NOT NULL
        CONSTRAINT DF_Schedules_Status DEFAULT 'Draft',
    CONSTRAINT CK_Schedules_Status CHECK (Status IN ('Draft', 'Approved', 'Published'))
);
GO

/* ---------- Exams ---------- */
IF OBJECT_ID('dbo.Exams', 'U') IS NULL
CREATE TABLE dbo.Exams
(
    ExamID     INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_Exams PRIMARY KEY,
    ScheduleID INT NOT NULL
        CONSTRAINT FK_Exams_Schedules REFERENCES dbo.Schedules (ScheduleID),
    CourseID   VARCHAR(20) NOT NULL
        CONSTRAINT FK_Exams_Courses REFERENCES dbo.Courses (CourseID),
    CONSTRAINT UQ_Exams_Schedule_Course UNIQUE (ScheduleID, CourseID)
);
GO

/* ---------- ExamAllocations ---------- */
IF OBJECT_ID('dbo.ExamAllocations', 'U') IS NULL
CREATE TABLE dbo.ExamAllocations
(
    AllocationID INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_ExamAllocations PRIMARY KEY,
    ExamID INT NOT NULL
        CONSTRAINT FK_ExamAllocations_Exams REFERENCES dbo.Exams (ExamID),
    RoomID INT NOT NULL
        CONSTRAINT FK_ExamAllocations_Rooms REFERENCES dbo.Rooms (RoomID),
    SlotID INT NOT NULL
        CONSTRAINT FK_ExamAllocations_TimeSlots REFERENCES dbo.TimeSlots (SlotID),
    CONSTRAINT UQ_ExamAllocations UNIQUE (ExamID, RoomID, SlotID)
);
GO

/* Helps the "is this room busy in this slot?" lookups */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ExamAllocations_Room_Slot')
    CREATE INDEX IX_ExamAllocations_Room_Slot ON dbo.ExamAllocations (RoomID, SlotID);
GO

/* ============================================================
   Sample data (testing only)
   Inserts ONE Draft schedule with two exams, but only if the
   teammates' tables already contain data and Schedules is empty.
   ============================================================ */
DECLARE @c1 VARCHAR(20), @c2 VARCHAR(20), @room INT, @s1 INT, @s2 INT;

SELECT TOP 1 @c1 = CourseID FROM dbo.Courses ORDER BY CourseID;
SELECT TOP 1 @c2 = CourseID FROM dbo.Courses WHERE CourseID <> @c1 ORDER BY CourseID;
SELECT TOP 1 @room = RoomID FROM dbo.Rooms ORDER BY Capacity DESC;
SELECT TOP 1 @s1 = SlotID FROM dbo.TimeSlots ORDER BY ExamDate, StartTime;
SELECT TOP 1 @s2 = SlotID FROM dbo.TimeSlots WHERE SlotID <> @s1 ORDER BY ExamDate, StartTime;

IF NOT EXISTS (SELECT 1 FROM dbo.Schedules)
   AND @c1 IS NOT NULL AND @c2 IS NOT NULL
   AND @room IS NOT NULL AND @s1 IS NOT NULL AND @s2 IS NOT NULL
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.Schedules (Status) VALUES ('Draft');
        DECLARE @sch INT = SCOPE_IDENTITY();

        INSERT INTO dbo.Exams (ScheduleID, CourseID) VALUES (@sch, @c1);
        DECLARE @e1 INT = SCOPE_IDENTITY();
        INSERT INTO dbo.Exams (ScheduleID, CourseID) VALUES (@sch, @c2);
        DECLARE @e2 INT = SCOPE_IDENTITY();

        INSERT INTO dbo.ExamAllocations (ExamID, RoomID, SlotID) VALUES (@e1, @room, @s1);
        INSERT INTO dbo.ExamAllocations (ExamID, RoomID, SlotID) VALUES (@e2, @room, @s2);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
ELSE
    PRINT 'Sample schedule skipped (Schedules not empty, or Courses/Rooms/TimeSlots have no data yet).';
GO
