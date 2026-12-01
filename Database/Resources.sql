USE ExamSchedulingSystemDB;
GO

IF DB_NAME() <> N'ExamSchedulingSystemDB'
    THROW 50001, 'Switch to ExamSchedulingSystemDB before seeding resources.', 1;

SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- Insert Sample Rooms
IF NOT EXISTS (SELECT 1 FROM dbo.Rooms)
BEGIN
    INSERT INTO dbo.Rooms (RoomName, Capacity)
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

-- Insert Sample TimeSlots
IF NOT EXISTS (SELECT 1 FROM dbo.TimeSlots)
BEGIN
    INSERT INTO dbo.TimeSlots
    (ExamDate, StartTime, EndTime)
    VALUES
    ('2026-12-05', '09:00', '11:00'),
    ('2026-12-05', '11:00', '13:00'),
    ('2026-12-05', '13:00', '15:00'),
    ('2026-12-06', '09:00', '11:00'),
    ('2026-12-06', '11:00', '13:00');
END

COMMIT TRANSACTION;
