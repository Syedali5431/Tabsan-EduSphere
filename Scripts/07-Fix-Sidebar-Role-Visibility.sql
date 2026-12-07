-- =============================================================================
-- Fix sidebar menu role visibility per user specification
-- Run against: Tabsan-EduSphere on localhost\SQLEXPRESS
-- =============================================================================

-- Step 1: Ensure all 5 roles exist for every active menu item
INSERT INTO sidebar_menu_role_accesses (Id, SidebarMenuItemId, RoleName, IsAllowed, CreatedAt)
SELECT NEWID(), smi.Id, r.RoleName, 0, SYSUTCDATETIME()
FROM sidebar_menu_items smi
CROSS JOIN (VALUES ('SuperAdmin'),('Admin'),('Faculty'),('Student'),('Finance')) AS r(RoleName)
WHERE smi.IsDeleted = 0
  AND NOT EXISTS (
    SELECT 1 FROM sidebar_menu_role_accesses ra
    WHERE ra.SidebarMenuItemId = smi.Id AND ra.RoleName = r.RoleName
  );

-- Step 2: DISABLE everything for all roles first (then selectively enable)
UPDATE ra
SET ra.IsAllowed = 0
FROM sidebar_menu_role_accesses ra
JOIN sidebar_menu_items smi ON smi.Id = ra.SidebarMenuItemId
WHERE smi.IsDeleted = 0;

-- =============================================================================
-- Step 3: ENABLE specific menus per role
-- =============================================================================

-- ── SUPERADMIN (all menus) ──────────────────────────────────────────────────
UPDATE ra SET ra.IsAllowed = 1
FROM sidebar_menu_role_accesses ra
JOIN sidebar_menu_items smi ON smi.Id = ra.SidebarMenuItemId
WHERE smi.IsDeleted = 0
  AND ra.RoleName = 'SuperAdmin';

-- ── ALL ROLES (common menus) ─────────────────────────────────────────────────
UPDATE ra SET ra.IsAllowed = 1
FROM sidebar_menu_role_accesses ra
JOIN sidebar_menu_items smi ON smi.Id = ra.SidebarMenuItemId
WHERE smi.[Key] IN ('notifications','helpdesk','user_settings','theme_settings')
  AND ra.RoleName IN ('SuperAdmin','Admin','Faculty','Student','Finance');

-- ── ADMIN ────────────────────────────────────────────────────────────────────
UPDATE ra SET ra.IsAllowed = 1
FROM sidebar_menu_role_accesses ra
JOIN sidebar_menu_items smi ON smi.Id = ra.SidebarMenuItemId
WHERE smi.[Key] IN (
    -- Overview
    'dashboard',
    -- Setup Flow
    'departments','programs','courses','enrollments','students',
    -- Timetable
    'timetable_admin','timetable_teacher','timetable_student',
    -- Faculty Related
    'lookups','assignments','attendance','enter_attendance','enter_results',
    'gradebook','rubric_manage','lms_manage','course_material','discussion','announcements',
    -- Student Related
    'results','quizzes','student_lifecycle',
    -- Academic Related
    'result_calculation','prerequisites','generate_certificates','grading_config','study_plan',
    'degree_audit','graduation_eligibility','degree_rules','graduation_applications',  -- graduation_apply is student-only
    -- University
    'fyp',
    -- Settings Related
    'user_import','buildings','rooms','analytics','report_center','library_config','accreditation',
    -- Financial
    'payments',
    -- Features
    'ai_chat'
) AND ra.RoleName = 'Admin';

-- ── FACULTY ──────────────────────────────────────────────────────────────────
UPDATE ra SET ra.IsAllowed = 1
FROM sidebar_menu_role_accesses ra
JOIN sidebar_menu_items smi ON smi.Id = ra.SidebarMenuItemId
WHERE smi.[Key] IN (
    -- Overview
    'dashboard',
    -- Timetable
    'timetable_admin','timetable_teacher',
    -- Faculty Related
    'students','courses','assignments','attendance','enter_attendance','enter_results',
    'gradebook','rubric_manage','lms_manage','course_material','discussion','announcements',
    -- Student Related
    'results','quizzes','student_lifecycle',
    -- Academic Related
    'study_plan','prerequisites',
    -- University
    'fyp',
    -- Settings Related
    -- 'user_import' intentionally excluded: it creates/modifies user accounts in bulk,
    -- an Admin/SuperAdmin-only capability. The web layer's ImportUsersCsv POST handler
    -- already hard-blocks non-Admin submissions, and _Layout.cshtml already hides the
    -- sidebar link for Faculty — granting it here just meant Faculty could still open
    -- the page directly by URL (GET) and hit a dead-end "Only Admin or SuperAdmin can
    -- import users" message. Keeping this list consistent with those other two layers.
    'analytics','report_center','library_config','accreditation','programs',
    -- Financial
    'payments',
    -- Enrollments
    'enrollments',
    -- Features
    'ai_chat',
    -- Degree features
    'degree_audit','graduation_eligibility','degree_rules'
) AND ra.RoleName = 'Faculty';

-- ── STUDENT ──────────────────────────────────────────────────────────────────
UPDATE ra SET ra.IsAllowed = 1
FROM sidebar_menu_role_accesses ra
JOIN sidebar_menu_items smi ON smi.Id = ra.SidebarMenuItemId
WHERE smi.[Key] IN (
    -- Overview
    'dashboard',
    -- Timetable
    'timetable_student',
    -- Faculty Related
    'assignments','attendance','course_material','discussion','announcements',
    -- Student Related
    'results','quizzes',
    -- Academic Related
    'generate_certificates',  -- study_plan excluded: Faculty/Admin only
    -- University
    'fyp',
    -- Settings Related
    'analytics','accreditation',  -- report_center excluded: reports are not available to students
    -- Financial
    -- payments excluded: managed by Admin/Finance only
    -- Enrollments
    'enrollments',
    -- Features
    -- 'gradebook' intentionally excluded: it's the faculty-facing whole-class grade
    -- entry/review grid (GradebookController's underlying API rejects students with a
    -- 403 already), not a student-facing view. Students see their own marks via 'results'.
    'ai_chat',
    -- Degree features
    'degree_audit'
) AND ra.RoleName = 'Student';

-- ── FINANCE ──────────────────────────────────────────────────────────────────
UPDATE ra SET ra.IsAllowed = 1
FROM sidebar_menu_role_accesses ra
JOIN sidebar_menu_items smi ON smi.Id = ra.SidebarMenuItemId
WHERE smi.[Key] IN (
    -- Settings Related
    'analytics','report_center',
    -- Financial
    'payments'
) AND ra.RoleName = 'Finance';

-- ── MENUS ADDED SINCE (Plans M1 to M20: calendar, messages, school life, health, reports and more) ──
-- Step 2 switches off every menu, so each new menu must be listed here too, as the API's DatabaseSeeder gives it out.
-- The API creates the menus at its first start: run this script after that. Menus that are not listed stay SuperAdmin's.
UPDATE ra SET ra.IsAllowed = 1
FROM sidebar_menu_role_accesses ra
JOIN sidebar_menu_items smi ON smi.Id = ra.SidebarMenuItemId
JOIN (VALUES
    -- Admin
    ('Admin','absences'), ('Admin','ai_use'), ('Admin','api_tokens'), ('Admin','at_risk'),
    ('Admin','badges'), ('Admin','bookings'), ('Admin','calendar'), ('Admin','class_builder'),
    ('Admin','events'), ('Admin','excursions'), ('Admin','forms'), ('Admin','house_points'),
    ('Admin','lesson_planner'), ('Admin','live_classes'), ('Admin','medical_alerts'), ('Admin','medical_records'),
    ('Admin','message_safeguarding'), ('Admin','messages'), ('Admin','news'), ('Admin','outcomes'),
    ('Admin','parent_links'), ('Admin','pastoral'), ('Admin','polls'), ('Admin','portfolio'),
    ('Admin','report_builder'), ('Admin','room_bookings'), ('Admin','school_reports'), ('Admin','sign_in_cards'),
    ('Admin','sports'),
    -- Faculty
    ('Faculty','absences'), ('Faculty','ai_use'), ('Faculty','at_risk'), ('Faculty','badges'),
    ('Faculty','bookings'), ('Faculty','calendar'), ('Faculty','class_requests'), ('Faculty','events'),
    ('Faculty','excursions'), ('Faculty','forms'), ('Faculty','house_points'), ('Faculty','lesson_planner'),
    ('Faculty','live_classes'), ('Faculty','medical_alerts'), ('Faculty','messages'), ('Faculty','news'),
    ('Faculty','outcomes'), ('Faculty','pastoral'), ('Faculty','polls'), ('Faculty','portfolio'),
    ('Faculty','report_builder'), ('Faculty','room_bookings'), ('Faculty','school_reports'), ('Faculty','sign_in_cards'),
    ('Faculty','sports'),
    -- Student
    ('Student','bookings'), ('Student','calendar'), ('Student','class_requests'), ('Student','course_catalog'),
    ('Student','course_content'), ('Student','events'), ('Student','forms'), ('Student','graduation_apply'),
    ('Student','house_points'), ('Student','live_classes'), ('Student','messages'), ('Student','my_badges'),
    ('Student','my_outcomes'), ('Student','news'), ('Student','notebook'), ('Student','polls'),
    ('Student','portfolio'), ('Student','school_reports'), ('Student','sports'), ('Student','wellbeing'),
    -- Finance
    ('Finance','events'), ('Finance','forms'), ('Finance','messages'), ('Finance','news'),
    ('Finance','polls'), ('Finance','room_bookings')
) AS added(RoleName, MenuKey) ON added.RoleName = ra.RoleName AND added.MenuKey = smi.[Key]
WHERE smi.IsDeleted = 0;

-- =============================================================================
-- Verification queries
-- =============================================================================
PRINT '--- MENUS NOBODY BUT SUPERADMIN SEES (check that a new menu is not here by mistake) ---';
SELECT smi.[Key], smi.Name
FROM sidebar_menu_items smi
WHERE smi.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM sidebar_menu_role_accesses ra WHERE ra.SidebarMenuItemId = smi.Id AND ra.IsAllowed = 1 AND ra.RoleName <> 'SuperAdmin')
ORDER BY smi.[Key];

PRINT '--- SUPERADMIN visible menus ---';
SELECT smi.[Key], smi.Name
FROM sidebar_menu_items smi
JOIN sidebar_menu_role_accesses ra ON ra.SidebarMenuItemId = smi.Id
WHERE smi.IsDeleted = 0 AND smi.ParentId IS NULL AND ra.RoleName = 'SuperAdmin' AND ra.IsAllowed = 1
ORDER BY smi.DisplayOrder;

PRINT '--- ADMIN visible menus ---';
SELECT smi.[Key], smi.Name
FROM sidebar_menu_items smi
JOIN sidebar_menu_role_accesses ra ON ra.SidebarMenuItemId = smi.Id
WHERE smi.IsDeleted = 0 AND smi.ParentId IS NULL AND ra.RoleName = 'Admin' AND ra.IsAllowed = 1
ORDER BY smi.DisplayOrder;

PRINT '--- FACULTY visible menus ---';
SELECT smi.[Key], smi.Name
FROM sidebar_menu_items smi
JOIN sidebar_menu_role_accesses ra ON ra.SidebarMenuItemId = smi.Id
WHERE smi.IsDeleted = 0 AND smi.ParentId IS NULL AND ra.RoleName = 'Faculty' AND ra.IsAllowed = 1
ORDER BY smi.DisplayOrder;

PRINT '--- STUDENT visible menus ---';
SELECT smi.[Key], smi.Name
FROM sidebar_menu_items smi
JOIN sidebar_menu_role_accesses ra ON ra.SidebarMenuItemId = smi.Id
WHERE smi.IsDeleted = 0 AND smi.ParentId IS NULL AND ra.RoleName = 'Student' AND ra.IsAllowed = 1
ORDER BY smi.DisplayOrder;

PRINT '--- FINANCE visible menus ---';
SELECT smi.[Key], smi.Name
FROM sidebar_menu_items smi
JOIN sidebar_menu_role_accesses ra ON ra.SidebarMenuItemId = smi.Id
WHERE smi.IsDeleted = 0 AND smi.ParentId IS NULL AND ra.RoleName = 'Finance' AND ra.IsAllowed = 1
ORDER BY smi.DisplayOrder;
