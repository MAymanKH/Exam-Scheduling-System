 
-- Create Database
IF DB_ID('ExamSchedulingSystemDB') IS NULL
BEGIN
    CREATE DATABASE ExamSchedulingSystemDB;
END
GO

USE ExamSchedulingSystemDB;
GO

-- Create Rooms Table
IF OBJECT_ID('Rooms', 'U') IS NULL
BEGIN
    CREATE TABLE Rooms
    (
        RoomID INT PRIMARY KEY IDENTITY(1,1),

        RoomName NVARCHAR(100) NOT NULL UNIQUE,

        Capacity INT NOT NULL
        CHECK (Capacity > 0)
    );
END
GO

-- Create TimeSlots Table
IF OBJECT_ID('TimeSlots', 'U') IS NULL
BEGIN
    CREATE TABLE TimeSlots
    (
        SlotID INT PRIMARY KEY IDENTITY(1,1),

        ExamDate DATE NOT NULL,

        StartTime TIME(0) NOT NULL,

        EndTime TIME(0) NOT NULL,

        CHECK (EndTime > StartTime),

        UNIQUE (ExamDate, StartTime, EndTime)
    );
END
GO

-- Insert Sample Rooms
IF NOT EXISTS (SELECT 1 FROM Rooms)
BEGIN
    INSERT INTO Rooms (RoomName, Capacity)
    VALUES
    ('Hall A', 120),
    ('Hall B', 100),
    ('Hall C', 160),
    ('Hall D', 140),
    ('Lab 1', 80),
    ('Lab 2', 90),
    ('Room 201', 100),
    ('Room 202', 120);
END
GO

-- Insert Sample TimeSlots
IF NOT EXISTS (SELECT 1 FROM TimeSlots)
BEGIN
    INSERT INTO TimeSlots
    (ExamDate, StartTime, EndTime)
    VALUES
    ('2026-12-05', '09:00', '11:00'),
    ('2026-12-05', '11:00', '13:00'),
    ('2026-12-05', '13:00', '15:00'),
    ('2026-12-06', '09:00', '11:00'),
    ('2026-12-06', '11:00', '13:00');
END
GO

-- Display Data
SELECT * FROM Rooms;

SELECT * FROM TimeSlots;
GO
