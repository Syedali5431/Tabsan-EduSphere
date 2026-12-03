-- School demo data: databases filled before 2026-12-03 have the same five lesson times for all ten classes of a campus,
-- so that a teacher has several classes at once. This gives Class 6 to 10 the morning (08:00-11:55) and Class 1 to 5 the
-- afternoon (12:30-16:25), with every teacher, room and lab in one place at a time, as 01-School-Records.sql does now.
-- Safe to run more than once: it only changes campuses where a teacher still has two classes at the same time.
-- Run:  sqlcmd -S "localhost\SQLEXPRESS" -E -C -d Tabsan-EduSphere -b -f 65001 -i 08-Timetable-Without-Clashes.sql
SET NOCOUNT ON;

DECLARE @Campus TABLE (Code NVARCHAR(20) PRIMARY KEY);
INSERT INTO @Campus VALUES (N'TMS-GUL'),(N'TMS-JT'),(N'TMS-DHA'),(N'CPS-MAIN'),(N'CPS-NTH'),(N'GVGS-CTY'),(N'GVGS-MT');

DECLARE @Slot TABLE (Code NVARCHAR(3) PRIMARY KEY, Slot INT);
INSERT INTO @Slot VALUES (N'ENG',1),(N'URD',2),(N'MTH',3),(N'SCI',4),(N'PHY',4),(N'ISL',5),(N'SST',5),(N'CSC',5);

DECLARE @Period TABLE (Shift INT, Period INT, StartTime TIME, EndTime TIME, PRIMARY KEY (Shift, Period));
INSERT INTO @Period VALUES
 (1,1,'08:00','08:40'),(1,2,'08:45','09:25'),(1,3,'09:30','10:10'),(1,4,'10:30','11:10'),(1,5,'11:15','11:55'),
 (2,1,'12:30','13:10'),(2,2,'13:15','13:55'),(2,3,'14:00','14:40'),(2,4,'15:00','15:40'),(2,5,'15:45','16:25');

-- The lessons script 01 added: one of its subjects, at one of its times.
DECLARE @Lesson TABLE (Id UNIQUEIDENTIFIER PRIMARY KEY, Campus NVARCHAR(20), Lvl INT, Slot INT, DayOfWeek INT, StartTime TIME, Teacher UNIQUEIDENTIFIER);
INSERT INTO @Lesson
SELECT e.Id, c.Code, CAST(RIGHT(x.Code, 2) AS INT), s.Slot, e.DayOfWeek, e.StartTime, e.FacultyUserId
FROM timetable_entries e
JOIN timetables t ON t.Id = e.TimetableId AND t.IsDeleted = 0
JOIN courses x ON x.Id = e.CourseId AND x.IsDeleted = 0
JOIN @Campus c ON x.Code LIKE c.Code + N'-[A-Z][A-Z][A-Z][0-9][0-9]'
JOIN @Slot s ON s.Code = SUBSTRING(x.Code, LEN(c.Code) + 2, 3)
WHERE e.StartTime IN (SELECT StartTime FROM @Period WHERE Shift = 1);

DELETE l FROM @Lesson l
WHERE NOT EXISTS (SELECT 1 FROM @Lesson a JOIN @Lesson b ON b.Campus = a.Campus AND b.Teacher = a.Teacher AND b.DayOfWeek = a.DayOfWeek AND b.StartTime = a.StartTime AND b.Id <> a.Id
                  WHERE a.Campus = l.Campus);

UPDATE e SET StartTime = p.StartTime, EndTime = p.EndTime, UpdatedAt = SYSUTCDATETIME()
FROM timetable_entries e
JOIN @Lesson l ON l.Id = e.Id
JOIN @Period p ON p.Shift = CASE WHEN l.Lvl >= 6 THEN 1 ELSE 2 END AND p.Period = (l.Slot - l.DayOfWeek - l.Lvl + 20) % 5 + 1;
PRINT CONCAT(N'Lessons moved: ', @@ROWCOUNT);
