USE ExamSchedulingSystemDB;
GO

BEGIN TRANSACTION;

-- Change BUS codes to AI
UPDATE dbo.Courses
SET CourseID = REPLACE(CourseID, 'BUS', 'AI')
WHERE CourseID IN
('BUS101', 'BUS102', 'BUS103',
 'BUS104', 'BUS105', 'BUS106');

-- Update course names
UPDATE dbo.Courses
SET CourseName = CASE CourseID

    WHEN 'CS101' THEN N'Introduction to Programming'
    WHEN 'CS102' THEN N'Object Oriented Programming'
    WHEN 'CS103' THEN N'Data Structures'
    WHEN 'CS104' THEN N'Operating Systems'
    WHEN 'CS105' THEN N'Computer Networks'
    WHEN 'CS106' THEN N'Computer Graphics'

    WHEN 'MATH101' THEN N'Calculus I'
    WHEN 'MATH102' THEN N'Calculus II'
    WHEN 'MATH103' THEN N'Linear Algebra'
    WHEN 'MATH104' THEN N'Discrete Mathematics'
    WHEN 'MATH105' THEN N'Probability and Statistics'
    WHEN 'MATH106' THEN N'Numerical Analysis'

    WHEN 'IS101' THEN N'Introduction to Information Systems'
    WHEN 'IS102' THEN N'Database Systems'
    WHEN 'IS103' THEN N'Systems Analysis and Design'
    WHEN 'IS104' THEN N'Software Engineering'
    WHEN 'IS105' THEN N'Web Development'
    WHEN 'IS106' THEN N'Management Information Systems'

    WHEN 'AI101' THEN N'Introduction to Artificial Intelligence'
    WHEN 'AI102' THEN N'Machine Learning'
    WHEN 'AI103' THEN N'Deep Learning'
    WHEN 'AI104' THEN N'Natural Language Processing'
    WHEN 'AI105' THEN N'Computer Vision'
    WHEN 'AI106' THEN N'Robotics'

    ELSE CourseName
END;

COMMIT TRANSACTION;

SELECT * FROM dbo.Courses
ORDER BY CourseID;