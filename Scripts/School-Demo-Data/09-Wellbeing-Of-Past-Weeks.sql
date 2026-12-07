/*
  09-Wellbeing-Of-Past-Weeks.sql - Tabsan EduSphere

  How the students of Class 9 (Tabsan Model School, Gulberg) felt in the past eight weeks, so that Pastoral care shows a trend
  and not one bar. The portal only accepts a check-in of today, so this writes them directly. Nobody is told about them.

  Run it after 01, 04 and 05. Safe to run again: a student who already has check-ins from before this week gets no more.
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @now datetime2 = SYSUTCDATETIME();

WITH weeks AS (SELECT n FROM (VALUES (1),(2),(3),(4),(5),(6),(7),(8)) v(n)),
     pupils AS (
         SELECT sp.Id, sp.UserId, d.TenantId, d.CampusId, ROW_NUMBER() OVER (ORDER BY sp.RegistrationNumber) AS r
         FROM student_profiles sp JOIN departments d ON d.Id = sp.DepartmentId
         WHERE sp.RegistrationNumber LIKE 'TMS-GUL-09-0%' AND sp.IsDeleted = 0
           AND NOT EXISTS (SELECT 1 FROM wellbeing_check_ins c WHERE c.StudentProfileId = sp.Id AND c.CheckedInAt < DATEADD(day, -10, @now)))
INSERT INTO wellbeing_check_ins (Id, TenantId, CampusId, StudentProfileId, StudentUserId, Mood, Note, WantsToTalk, CheckedInAt, AcknowledgedAt, AcknowledgedByUserId, AcknowledgeNote, AlertedAt, CreatedAt, UpdatedAt)
SELECT NEWID(), p.TenantId, p.CampusId, p.Id, p.UserId,
       CASE WHEN (p.r * 7 + w.n * 3) % 11 = 0 THEN 2 WHEN (p.r + w.n) % 3 = 0 THEN 5 WHEN (p.r + w.n) % 3 = 1 THEN 4 ELSE 3 END,
       NULL, 0, t.at_, t.at_, NULL, NULL, NULL, t.at_, t.at_
FROM pupils p CROSS JOIN weeks w CROSS APPLY (SELECT DATEADD(minute, p.r * 13, DATEADD(day, -7 * w.n - 3, @now)) AS at_) t;

PRINT CONCAT(@@ROWCOUNT, ' check-ins of past weeks added.');
