USE master;
GO

IF DB_ID(N'ExamSchedulingSystemDB') IS NULL
    CREATE DATABASE ExamSchedulingSystemDB;
GO

USE ExamSchedulingSystemDB;
GO

IF DB_NAME() <> N'ExamSchedulingSystemDB'
    THROW 50001, 'Switch to ExamSchedulingSystemDB before creating the tables.', 1;

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Students', N'U') IS NULL
    CREATE TABLE dbo.Students (
        StudentID varchar(20) NOT NULL CONSTRAINT PK_Students PRIMARY KEY,
        StudentName nvarchar(150) NOT NULL
    );

IF OBJECT_ID(N'dbo.Courses', N'U') IS NULL
    CREATE TABLE dbo.Courses (
        CourseID varchar(20) NOT NULL CONSTRAINT PK_Courses PRIMARY KEY,
        CourseName nvarchar(150) NOT NULL
    );

IF OBJECT_ID(N'dbo.Rooms', N'U') IS NULL
    CREATE TABLE dbo.Rooms (
        RoomID int IDENTITY(1,1) CONSTRAINT PK_Rooms PRIMARY KEY,
        RoomName nvarchar(100) NOT NULL CONSTRAINT UQ_Rooms_RoomName UNIQUE,
        Capacity int NOT NULL CONSTRAINT CK_Rooms_Capacity CHECK (Capacity > 0)
    );

IF OBJECT_ID(N'dbo.TimeSlots', N'U') IS NULL
    CREATE TABLE dbo.TimeSlots (
        SlotID int IDENTITY(1,1) CONSTRAINT PK_TimeSlots PRIMARY KEY,
        ExamDate date NOT NULL,
        StartTime time(0) NOT NULL,
        EndTime time(0) NOT NULL,
        CONSTRAINT CK_TimeSlots_TimeRange CHECK (EndTime > StartTime),
        CONSTRAINT UQ_TimeSlots_DateAndTime UNIQUE (ExamDate, StartTime, EndTime)
    );

IF OBJECT_ID(N'dbo.Schedules', N'U') IS NULL
    CREATE TABLE dbo.Schedules (
        ScheduleID int IDENTITY(1,1) CONSTRAINT PK_Schedules PRIMARY KEY,
        CreatedAt datetime2 NOT NULL CONSTRAINT DF_Schedules_CreatedAt DEFAULT SYSDATETIME(),
        Status varchar(20) NOT NULL CONSTRAINT DF_Schedules_Status DEFAULT 'Draft',
        CONSTRAINT CK_Schedules_Status CHECK (Status IN ('Draft', 'Approved', 'Published'))
    );

IF OBJECT_ID(N'dbo.Enrollments', N'U') IS NULL
    CREATE TABLE dbo.Enrollments (
        StudentID varchar(20) NOT NULL,
        CourseID varchar(20) NOT NULL,
        CONSTRAINT PK_Enrollments PRIMARY KEY (StudentID, CourseID),
        CONSTRAINT FK_Enrollments_Students FOREIGN KEY (StudentID) REFERENCES dbo.Students (StudentID),
        CONSTRAINT FK_Enrollments_Courses FOREIGN KEY (CourseID) REFERENCES dbo.Courses (CourseID)
    );

IF OBJECT_ID(N'dbo.Exams', N'U') IS NULL
    CREATE TABLE dbo.Exams (
        ExamID int IDENTITY(1,1) CONSTRAINT PK_Exams PRIMARY KEY,
        ScheduleID int NOT NULL,
        CourseID varchar(20) NOT NULL,
        CONSTRAINT FK_Exams_Schedules FOREIGN KEY (ScheduleID) REFERENCES dbo.Schedules (ScheduleID),
        CONSTRAINT FK_Exams_Courses FOREIGN KEY (CourseID) REFERENCES dbo.Courses (CourseID),
        CONSTRAINT UQ_Exams_ScheduleAndCourse UNIQUE (ScheduleID, CourseID)
    );

IF OBJECT_ID(N'dbo.ExamAllocations', N'U') IS NULL
    CREATE TABLE dbo.ExamAllocations (
        AllocationID int IDENTITY(1,1) CONSTRAINT PK_ExamAllocations PRIMARY KEY,
        ExamID int NOT NULL,
        RoomID int NOT NULL,
        SlotID int NOT NULL,
        CONSTRAINT FK_ExamAllocations_Exams FOREIGN KEY (ExamID) REFERENCES dbo.Exams (ExamID),
        CONSTRAINT FK_ExamAllocations_Rooms FOREIGN KEY (RoomID) REFERENCES dbo.Rooms (RoomID),
        CONSTRAINT FK_ExamAllocations_TimeSlots FOREIGN KEY (SlotID) REFERENCES dbo.TimeSlots (SlotID),
        CONSTRAINT UQ_ExamAllocations_ExamRoomSlot UNIQUE (ExamID, RoomID, SlotID)
    );

COMMIT TRANSACTION;
GO
