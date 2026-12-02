USE ExamSchedulingSystemDB;
GO

-- Insert Sample Students

INSERT INTO dbo.Students (StudentID, StudentName)
SELECT seed.StudentID, seed.StudentName
FROM (VALUES
    ('STU001', N'Ahmed Mohamed'),
    ('STU002', N'Mariam Ali'),
    ('STU003', N'Omar Hassan'),
    ('STU004', N'Salma Ibrahim'),
    ('STU005', N'Youssef Khaled'),
    ('STU006', N'Nour Mostafa'),
    ('STU007', N'Farida Adel'),
    ('STU008', N'Adam Mahmoud'),
    ('STU009', N'Jana Samir'),
    ('STU010', N'Kareem Tarek')
) AS seed (StudentID, StudentName)

WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.Students existing
    WHERE existing.StudentID = seed.StudentID
);
GO


-- Insert Courses if they don't exist

INSERT INTO dbo.Courses (CourseID, CourseName)
SELECT seed.CourseID, seed.CourseName
FROM (VALUES
    ('CS101', N'Introduction to Programming'),
    ('CS102', N'Object Oriented Programming'),
    ('CS103', N'Data Structures'),
    ('MATH101', N'Calculus I'),
    ('MATH102', N'Calculus II'),
    ('IS101', N'Introduction to Information Systems'),
    ('IS102', N'Database Systems'),
    ('AI101', N'Introduction to Artificial Intelligence')
) AS seed (CourseID, CourseName)

WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.Courses existing
    WHERE existing.CourseID = seed.CourseID
);
GO


-- Insert Student Enrollments

INSERT INTO dbo.Enrollments (StudentID, CourseID)

SELECT seed.StudentID, seed.CourseID

FROM (VALUES
    ('STU001', 'CS101'),
    ('STU001', 'CS102'),
    ('STU001', 'MATH101'),

    ('STU002', 'CS101'),
    ('STU002', 'MATH101'),
    ('STU002', 'IS102'),

    ('STU003', 'CS101'),
    ('STU003', 'CS103'),
    ('STU003', 'AI101'),

    ('STU004', 'CS102'),
    ('STU004', 'MATH102'),
    ('STU004', 'IS101'),

    ('STU005', 'CS101'),
    ('STU005', 'CS102'),
    ('STU005', 'CS103'),
    ('STU005', 'IS102'),

    ('STU006', 'MATH101'),
    ('STU006', 'MATH102'),
    ('STU006', 'IS101'),

    ('STU007', 'CS103'),
    ('STU007', 'AI101'),
    ('STU007', 'IS102'),

    ('STU008', 'CS101'),
    ('STU008', 'MATH101'),
    ('STU008', 'AI101'),

    ('STU009', 'CS102'),
    ('STU009', 'IS101'),
    ('STU009', 'IS102'),

    ('STU010', 'CS101'),
    ('STU010', 'CS103'),
    ('STU010', 'MATH102')

) AS seed (StudentID, CourseID)

WHERE EXISTS (
    SELECT 1
    FROM dbo.Students student
    WHERE student.StudentID = seed.StudentID
)

AND EXISTS (
    SELECT 1
    FROM dbo.Courses course
    WHERE course.CourseID = seed.CourseID
)

AND NOT EXISTS (
    SELECT 1
    FROM dbo.Enrollments existing
    WHERE existing.StudentID = seed.StudentID
    AND existing.CourseID = seed.CourseID
);
GO


-- Verify Data

SELECT
    s.StudentID,
    s.StudentName,
    COUNT(e.CourseID) AS CourseCount,
    STRING_AGG(c.CourseName, ', ') AS Courses

FROM dbo.Students s

LEFT JOIN dbo.Enrollments e
    ON s.StudentID = e.StudentID

LEFT JOIN dbo.Courses c
    ON e.CourseID = c.CourseID

GROUP BY
    s.StudentID,
    s.StudentName

ORDER BY s.StudentID;
GO