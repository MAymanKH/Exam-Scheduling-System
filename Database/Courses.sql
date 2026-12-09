USE ExamSchedulingSystemDB;
GO

IF DB_NAME() <> N'ExamSchedulingSystemDB'
    THROW 50001, 'Switch to ExamSchedulingSystemDB before seeding courses.', 1;

INSERT INTO dbo.Courses (CourseID, CourseName)
SELECT seed.CourseID, seed.CourseName
FROM (VALUES
    ('CS101', N'Introduction to Programming'),
    ('CS102', N'Object Oriented Programming'),
    ('CS103', N'Data Structures'),
    ('CS104', N'Operating Systems'),
    ('CS105', N'Computer Networks'),
    ('CS106', N'Computer Graphics'),
    ('MATH101', N'Calculus I'),
    ('MATH102', N'Calculus II'),
    ('MATH103', N'Linear Algebra'),
    ('MATH104', N'Discrete Mathematics'),
    ('MATH105', N'Probability and Statistics'),
    ('MATH106', N'Numerical Analysis'),
    ('IS101', N'Introduction to Information Systems'),
    ('IS102', N'Database Systems'),
    ('IS103', N'Systems Analysis and Design'),
    ('IS104', N'Software Engineering'),
    ('IS105', N'Web Development'),
    ('IS106', N'Management Information Systems'),
    ('AI101', N'Introduction to Artificial Intelligence'),
    ('AI102', N'Machine Learning'),
    ('AI103', N'Deep Learning'),
    ('AI104', N'Natural Language Processing'),
    ('AI105', N'Computer Vision'),
    ('AI106', N'Robotics')
) AS seed (CourseID, CourseName)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Courses AS existing WHERE existing.CourseID = seed.CourseID
);
