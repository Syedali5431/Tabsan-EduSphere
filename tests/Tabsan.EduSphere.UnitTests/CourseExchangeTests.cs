using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Application.Lms.CourseExchange;
using Tabsan.EduSphere.Application.Quizzes.Grading;
using Tabsan.EduSphere.Domain.Assignments;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.Quizzes;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Moving courses between systems: QTI quizzes (Canvas's question kinds, read and written back), Common Cartridge packages
/// as Canvas exports them (pages with pictures, links, assignments, quizzes, external tools left out), Moodle backups
/// (sections, activities, Moodle 4 question references, pictures), and a course exported and imported again with its
/// pictures, assignments and questions; imports refused for courses the person cannot change and for unknown files.
/// </summary>
public class CourseExchangeTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];

    private const string CanvasQti = """
        <?xml version="1.0" encoding="UTF-8"?>
        <questestinterop xmlns="http://www.imsglobal.org/xsd/ims_qtiasiv1p2">
          <assessment ident="a1" title="Fractions check">
            <qtimetadata><qtimetadatafield><fieldlabel>cc_maxattempts</fieldlabel><fieldentry>2</fieldentry></qtimetadatafield>
              <qtimetadatafield><fieldlabel>qmd_timelimit</fieldlabel><fieldentry>20</fieldentry></qtimetadatafield></qtimetadata>
            <section ident="root_section">
              <item ident="q1" title="Half">
                <itemmetadata><qtimetadata><qtimetadatafield><fieldlabel>question_type</fieldlabel><fieldentry>multiple_choice_question</fieldentry></qtimetadatafield>
                  <qtimetadatafield><fieldlabel>points_possible</fieldlabel><fieldentry>2.0</fieldentry></qtimetadatafield></qtimetadata></itemmetadata>
                <presentation><material><mattext texttype="text/html">&lt;p&gt;Which is half?&lt;/p&gt;</mattext></material>
                  <response_lid ident="response1" rcardinality="Single"><render_choice>
                    <response_label ident="1"><material><mattext texttype="text/plain">1/2</mattext></material></response_label>
                    <response_label ident="2"><material><mattext texttype="text/plain">1/3</mattext></material></response_label>
                  </render_choice></response_lid></presentation>
                <resprocessing><respcondition continue="No"><conditionvar><varequal respident="response1">1</varequal></conditionvar><setvar action="Set" varname="SCORE">100</setvar></respcondition></resprocessing>
              </item>
              <item ident="q2" title="Primes">
                <itemmetadata><qtimetadata><qtimetadatafield><fieldlabel>question_type</fieldlabel><fieldentry>multiple_answers_question</fieldentry></qtimetadatafield></qtimetadata></itemmetadata>
                <presentation><material><mattext texttype="text/html">Pick the primes</mattext></material>
                  <response_lid ident="response1" rcardinality="Multiple"><render_choice>
                    <response_label ident="a"><material><mattext>2</mattext></material></response_label>
                    <response_label ident="b"><material><mattext>4</mattext></material></response_label>
                    <response_label ident="c"><material><mattext>5</mattext></material></response_label>
                  </render_choice></response_lid></presentation>
                <resprocessing><respcondition continue="No"><conditionvar><and><varequal respident="response1">a</varequal><not><varequal respident="response1">b</varequal></not><varequal respident="response1">c</varequal></and></conditionvar><setvar action="Set" varname="SCORE">100</setvar></respcondition></resprocessing>
              </item>
              <item ident="q3" title="Capital">
                <itemmetadata><qtimetadata><qtimetadatafield><fieldlabel>question_type</fieldlabel><fieldentry>short_answer_question</fieldentry></qtimetadatafield></qtimetadata></itemmetadata>
                <presentation><material><mattext>Capital of Pakistan?</mattext></material><response_str ident="response1" rcardinality="Single"><render_fib><response_label ident="answer1"/></render_fib></response_str></presentation>
                <resprocessing><respcondition continue="No"><conditionvar><varequal respident="response1">Islamabad</varequal><varequal respident="response1">islamabad</varequal></conditionvar><setvar action="Set" varname="SCORE">100</setvar></respcondition></resprocessing>
              </item>
              <item ident="q4" title="Pi">
                <itemmetadata><qtimetadata><qtimetadatafield><fieldlabel>question_type</fieldlabel><fieldentry>numerical_question</fieldentry></qtimetadatafield></qtimetadata></itemmetadata>
                <presentation><material><mattext>Pi to two places</mattext></material><response_str ident="response1" rcardinality="Single"><render_fib fibtype="Decimal"><response_label ident="answer1"/></render_fib></response_str></presentation>
                <resprocessing><respcondition continue="No"><conditionvar><vargte respident="response1">3.13</vargte><varlte respident="response1">3.15</varlte></conditionvar><setvar action="Set" varname="SCORE">100</setvar></respcondition></resprocessing>
              </item>
              <item ident="q5" title="Explain">
                <itemmetadata><qtimetadata><qtimetadatafield><fieldlabel>question_type</fieldlabel><fieldentry>essay_question</fieldentry></qtimetadatafield></qtimetadata></itemmetadata>
                <presentation><material><mattext>Explain why.</mattext></material><response_str ident="response1" rcardinality="Single"><render_fib><response_label ident="answer1"/></render_fib></response_str></presentation>
              </item>
              <item ident="q6" title="Match capitals">
                <itemmetadata><qtimetadata><qtimetadatafield><fieldlabel>question_type</fieldlabel><fieldentry>matching_question</fieldentry></qtimetadatafield></qtimetadata></itemmetadata>
                <presentation><material><mattext>Match</mattext></material>
                  <response_lid ident="response_1"><material><mattext>France</mattext></material><render_choice><response_label ident="10"><material><mattext>Paris</mattext></material></response_label><response_label ident="11"><material><mattext>Rome</mattext></material></response_label></render_choice></response_lid>
                  <response_lid ident="response_2"><material><mattext>Italy</mattext></material><render_choice><response_label ident="10"><material><mattext>Paris</mattext></material></response_label><response_label ident="11"><material><mattext>Rome</mattext></material></response_label></render_choice></response_lid>
                </presentation>
                <resprocessing><respcondition><conditionvar><varequal respident="response_1">10</varequal></conditionvar><setvar varname="SCORE" action="Add">50</setvar></respcondition>
                  <respcondition><conditionvar><varequal respident="response_2">11</varequal></conditionvar><setvar varname="SCORE" action="Add">50</setvar></respcondition></resprocessing>
              </item>
              <item ident="q7" title="Upload your work">
                <itemmetadata><qtimetadata><qtimetadatafield><fieldlabel>question_type</fieldlabel><fieldentry>file_upload_question</fieldentry></qtimetadatafield></qtimetadata></itemmetadata>
                <presentation><material><mattext>Upload it</mattext></material></presentation>
              </item>
            </section>
          </assessment>
        </questestinterop>
        """;

    [Fact]
    public void Qti_from_canvas_is_read_and_written_back()
    {
        var quiz = Assert.Single(Qti.Read(XDocument.Parse(CanvasQti), "Quiz"));
        Assert.Equal(("Fractions check", 2, 20), (quiz.Title, quiz.Attempts, quiz.TimeLimitMinutes!.Value));
        Assert.Equal(["Upload your work"], quiz.Skipped);
        AssertQuestions(quiz);

        // Written out and read again, nothing is lost.
        var again = Assert.Single(Qti.Read(Qti.Write(quiz, "x1"), "Quiz"));
        Assert.Equal((quiz.Title, quiz.Attempts, quiz.TimeLimitMinutes), (again.Title, again.Attempts, again.TimeLimitMinutes));
        AssertQuestions(again);
    }

    private static void AssertQuestions(ExchangeQuiz quiz)
    {
        Assert.Equal([QuestionType.MultipleChoice, QuestionType.MultipleAnswers, QuestionType.ShortAnswer, QuestionType.Numeric, QuestionType.Essay, QuestionType.Matching],
            quiz.Questions.Select(q => q.Type));
        var half = quiz.Questions[0];
        Assert.Equal(2, half.Points);
        Assert.Contains("Which is half?", half.Text);
        Assert.Equal([("1/2", true), ("1/3", false)], half.Choices);
        Assert.Equal([("2", true), ("4", false), ("5", true)], quiz.Questions[1].Choices);
        Assert.Equal(["Islamabad"], quiz.Questions[2].Accepted);
        Assert.Equal(3.14, quiz.Questions[3].Answer!.Value, 6);
        Assert.Equal(0.01, quiz.Questions[3].Tolerance, 6);
        Assert.Equal([("France", "Paris"), ("Italy", "Rome")], quiz.Questions[5].Pairs);
    }

    private static byte[] Zip(params (string Path, byte[] Bytes)[] files)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var (path, bytes) in files)
            {
                using var s = zip.CreateEntry(path).Open();
                s.Write(bytes);
            }
        return buffer.ToArray();
    }

    private static byte[] U(string text) => Encoding.UTF8.GetBytes(text);

    private static string Read(ZipArchiveEntry entry)
    {
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }

    [Fact]
    public void Common_cartridge_from_canvas_brings_pages_pictures_links_assignments_and_quizzes()
    {
        const string manifest = """
            <?xml version="1.0" encoding="UTF-8"?>
            <manifest identifier="m1" xmlns="http://www.imsglobal.org/xsd/imsccv1p1/imscp_v1p1" xmlns:lomimscc="http://ltsc.ieee.org/xsd/imsccv1p1/LOM/manifest">
              <metadata><schema>IMS Common Cartridge</schema><schemaversion>1.1.0</schemaversion>
                <lomimscc:lom><lomimscc:general><lomimscc:title><lomimscc:string>Maths 7</lomimscc:string></lomimscc:title></lomimscc:general></lomimscc:lom></metadata>
              <organizations><organization identifier="org_1" structure="rooted-hierarchy"><item identifier="LearningModules">
                <item identifier="mod1"><title>Week 1: Fractions</title>
                  <item identifier="i1" identifierref="page1"><title>What is a fraction?</title></item>
                  <item identifier="h1"><title>Practice</title>
                    <item identifier="i2" identifierref="link1"><title>Fraction games</title></item>
                    <item identifier="i3" identifierref="asg1"><title>Homework 1</title></item>
                    <item identifier="i4" identifierref="quiz1"><title>Fractions check</title></item>
                    <item identifier="i5" identifierref="lti1"><title>Practice lab</title></item>
                  </item>
                </item>
              </item></organization></organizations>
              <resources>
                <resource identifier="page1" type="webcontent" href="wiki_content/what-is-a-fraction.html"><file href="wiki_content/what-is-a-fraction.html"/></resource>
                <resource identifier="page2" type="webcontent" href="wiki_content/glossary.html"><file href="wiki_content/glossary.html"/></resource>
                <resource identifier="pic" type="webcontent" href="web_resources/images/pie.png"><file href="web_resources/images/pie.png"/></resource>
                <resource identifier="link1" type="imswl_xmlv1p1"><file href="link1.xml"/></resource>
                <resource identifier="asg1" type="associatedcontent/imscc_xmlv1p1/learning-application-resource" href="asg1/homework-1.html">
                  <file href="asg1/homework-1.html"/><file href="asg1/assignment_settings.xml"/></resource>
                <resource identifier="quiz1" type="imsqti_xmlv1p2/imscc_xmlv1p1/assessment"><file href="quiz1/assessment_qti.xml"/></resource>
                <resource identifier="lti1" type="imsbasiclti_xmlv1p0"><file href="lti1.xml"/></resource>
              </resources>
            </manifest>
            """;
        var package = Zip(
            ("imsmanifest.xml", U(manifest)),
            ("wiki_content/what-is-a-fraction.html", U("<html><head><title>What is a fraction?</title></head><body><h2>Parts of a whole</h2><p><img src=\"$IMS-CC-FILEBASE$/images/pie.png\" alt=\"A pie\"></p></body></html>")),
            ("wiki_content/glossary.html", U("<html><body><p>Numerator, denominator.</p></body></html>")),
            ("web_resources/images/pie.png", Png),
            ("link1.xml", U("<webLink xmlns=\"http://www.imsglobal.org/xsd/imsccv1p1/imswl_v1p1\"><title>Games</title><url href=\"https://example.org/games\"/></webLink>")),
            ("asg1/homework-1.html", U("<html><body><p>Do exercises 1–5.</p></body></html>")),
            ("asg1/assignment_settings.xml", U("<assignment xmlns=\"http://canvas.instructure.com/xsd/cccv1p0\"><title>Homework 1</title><points_possible>20.0</points_possible><due_at>2026-12-01T18:00:00</due_at></assignment>")),
            ("quiz1/assessment_qti.xml", U(CanvasQti)),
            ("lti1.xml", U("<cartridge_basiclti_link/>")));

        using var zip = new ZipArchive(new MemoryStream(package));
        var course = CommonCartridge.Read(zip);
        Assert.Equal("Maths 7", course.Title);
        var week = course.Modules[0];
        Assert.Equal("Week 1: Fractions", week.Title);
        Assert.Equal([ExchangeItemKind.Page, ExchangeItemKind.Header, ExchangeItemKind.Link, ExchangeItemKind.Assignment, ExchangeItemKind.Quiz],
            week.Items.Select(i => i.Kind));
        Assert.Contains("src=\"pkg:web_resources/images/pie.png\"", week.Items[0].Html);
        Assert.Equal(Png, course.Files["web_resources/images/pie.png"]);
        Assert.Equal(1, week.Items[2].Indent);
        Assert.Equal("https://example.org/games", week.Items[2].Url);
        var homework = week.Items[3].Assignment!;
        Assert.Equal((20m, new DateTime(2026, 12, 1, 18, 0, 0, DateTimeKind.Utc)), (homework.Points, homework.DueAt!.Value));
        Assert.Contains("exercises 1–5", homework.Html);
        Assert.Equal(6, week.Items[4].Quiz!.Questions.Count);
        Assert.Contains("External tool: Practice lab", course.Skipped);
        Assert.Equal("Other content", course.Modules[1].Title);
        Assert.Equal("glossary", Assert.Single(course.Modules[1].Items).Title);
    }

    private static byte[] Mbz(params (string Path, byte[] Bytes)[] files)
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gzip, TarEntryFormat.Pax, leaveOpen: false))
            foreach (var (path, bytes) in files)
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, path) { DataStream = new MemoryStream(bytes) });
        return buffer.ToArray();
    }

    private static byte[] MoodleSample()
    {
        const string hash = "ab3f00000000000000000000000000000000beef";
        return Mbz(
            ("moodle_backup.xml", U("""
                <moodle_backup><information><original_course_fullname>Science 8</original_course_fullname><contents>
                  <activities>
                    <activity><moduleid>11</moduleid><sectionid>2</sectionid><modulename>page</modulename><title>Cells</title><directory>activities/page_11</directory></activity>
                    <activity><moduleid>12</moduleid><sectionid>2</sectionid><modulename>url</modulename><title>Microscope video</title><directory>activities/url_12</directory></activity>
                    <activity><moduleid>13</moduleid><sectionid>2</sectionid><modulename>assign</modulename><title>Lab report</title><directory>activities/assign_13</directory></activity>
                    <activity><moduleid>14</moduleid><sectionid>2</sectionid><modulename>quiz</modulename><title>Cells quiz</title><directory>activities/quiz_14</directory></activity>
                    <activity><moduleid>15</moduleid><sectionid>2</sectionid><modulename>wiki</modulename><title>Class wiki</title><directory>activities/wiki_15</directory></activity>
                  </activities>
                  <sections><section><sectionid>2</sectionid><title>1</title><directory>sections/section_2</directory></section></sections>
                </contents></information></moodle_backup>
                """)),
            ("sections/section_2/section.xml", U("<section id=\"2\"><number>1</number><name>Topic 1: Cells</name><summary>&lt;p&gt;All about cells.&lt;/p&gt;</summary><sequence>12,11,13,14,15</sequence></section>")),
            ("activities/page_11/page.xml", U("<activity id=\"5\" moduleid=\"11\" modulename=\"page\" contextid=\"77\"><page id=\"5\"><name>Cells</name><content>&lt;p&gt;A cell: &lt;img src=\"@@PLUGINFILE@@/cell.png\" alt=\"A cell\"&gt;&lt;/p&gt;</content></page></activity>")),
            ("activities/url_12/url.xml", U("<activity contextid=\"78\"><url><name>Microscope video</name><externalurl>https://example.org/microscope</externalurl></url></activity>")),
            ("activities/assign_13/assign.xml", U("<activity contextid=\"79\"><assign><name>Lab report</name><intro>&lt;p&gt;Write it up.&lt;/p&gt;</intro><duedate>1796083200</duedate><grade>50</grade></assign></activity>")),
            ("activities/quiz_14/quiz.xml", U("""
                <activity contextid="80"><quiz><name>Cells quiz</name><intro></intro><timelimit>900</timelimit><attempts_number>0</attempts_number>
                  <question_instances>
                    <question_instance><slot>1</slot><maxmark>2.0000000</maxmark><question_reference><questionbankentryid>301</questionbankentryid></question_reference></question_instance>
                    <question_instance><slot>2</slot><maxmark>1.0000000</maxmark><question_reference><questionbankentryid>302</questionbankentryid></question_reference></question_instance>
                    <question_instance><slot>3</slot><maxmark>1.0000000</maxmark><question_reference><questionbankentryid>303</questionbankentryid></question_reference></question_instance>
                    <question_instance><slot>4</slot><maxmark>1.0000000</maxmark><question_reference><questionbankentryid>304</questionbankentryid></question_reference></question_instance>
                  </question_instances></quiz></activity>
                """)),
            ("questions.xml", U("""
                <question_categories><question_category id="9"><name>Default</name><question_bank_entries>
                  <question_bank_entry id="301"><question_version><question_versions><questions><question id="401"><name>Nucleus</name><questiontext>&lt;p&gt;What controls the cell?&lt;/p&gt;</questiontext><qtype>multichoice</qtype><defaultmark>1</defaultmark>
                    <plugin_qtype_multichoice_question><answers><answer id="1"><answertext>Nucleus</answertext><fraction>1.0000000</fraction></answer><answer id="2"><answertext>Wall</answertext><fraction>0.0000000</fraction></answer></answers><multichoice><single>1</single></multichoice></plugin_qtype_multichoice_question></question></questions></question_versions></question_version></question_bank_entry>
                  <question_bank_entry id="302"><question_version><question_versions><questions><question id="402"><name>Plants</name><questiontext>Plants have cell walls.</questiontext><qtype>truefalse</qtype><defaultmark>1</defaultmark>
                    <plugin_qtype_truefalse_question><answers><answer id="3"><answertext>True</answertext><fraction>1.0000000</fraction></answer><answer id="4"><answertext>False</answertext><fraction>0.0000000</fraction></answer></answers></plugin_qtype_truefalse_question></question></questions></question_versions></question_version></question_bank_entry>
                  <question_bank_entry id="303"><question_version><question_versions><questions><question id="403"><name>Organelle</name><questiontext>Powerhouse of the cell?</questiontext><qtype>shortanswer</qtype><defaultmark>1</defaultmark>
                    <plugin_qtype_shortanswer_question><answers><answer id="5"><answertext>mitochondria</answertext><fraction>1.0000000</fraction></answer></answers></plugin_qtype_shortanswer_question></question></questions></question_versions></question_version></question_bank_entry>
                  <question_bank_entry id="304"><question_version><question_versions><questions><question id="404"><name>Calc</name><questiontext>x?</questiontext><qtype>calculated</qtype><defaultmark>1</defaultmark></question></questions></question_versions></question_version></question_bank_entry>
                </question_bank_entries></question_category></question_categories>
                """)),
            ("files.xml", U($"<files><file id=\"1\"><contenthash>{hash}</contenthash><contextid>77</contextid><component>mod_page</component><filearea>content</filearea><filename>cell.png</filename></file></files>")),
            ($"files/ab/{hash}", Png));
    }

    [Fact]
    public void Moodle_backup_brings_sections_activities_questions_and_pictures()
    {
        var course = MoodleBackup.Read(MoodleBackup.Unpack(new MemoryStream(MoodleSample())));
        Assert.Equal("Science 8", course.Title);
        var topic = Assert.Single(course.Modules);
        Assert.Equal("Topic 1: Cells", topic.Title);
        Assert.Contains("All about cells.", topic.Html);
        Assert.Equal([ExchangeItemKind.Link, ExchangeItemKind.Page, ExchangeItemKind.Assignment, ExchangeItemKind.Quiz], topic.Items.Select(i => i.Kind)); // Moodle's order
        var page = topic.Items[1];
        var picture = Assert.Single(course.Files);
        Assert.Contains($"pkg:{picture.Key}", page.Html);
        Assert.Equal(Png, picture.Value);
        var lab = topic.Items[2].Assignment!;
        Assert.Equal((50m, DateTimeOffset.FromUnixTimeSeconds(1796083200).UtcDateTime), (lab.Points, lab.DueAt!.Value));
        var quiz = topic.Items[3].Quiz!;
        Assert.Equal((15, 0), (quiz.TimeLimitMinutes!.Value, quiz.Attempts));
        Assert.Equal([QuestionType.MultipleChoice, QuestionType.TrueFalse, QuestionType.ShortAnswer], quiz.Questions.Select(q => q.Type));
        Assert.Equal(2, quiz.Questions[0].Points); // the quiz's mark for the slot
        Assert.Equal(["mitochondria"], quiz.Questions[2].Accepted);
        Assert.Contains("Question 4", quiz.Skipped);
        Assert.Contains(course.Skipped, s => s.Contains("Class wiki"));
    }

    // ── Exporting and importing through the service ──

    private sealed class Media : IMediaStorageService
    {
        public readonly Dictionary<string, (byte[] Bytes, string Type, string? Name)> Stored = [];
        public Task<MediaStorageSaveResult> SaveAsync(Stream content, string category, string fileExtension, string? contentType = null, string? downloadFileName = null, CancellationToken ct = default)
        {
            using var m = new MemoryStream();
            content.CopyTo(m);
            var key = $"{category}/{Guid.NewGuid():N}{fileExtension}";
            Stored[key] = (m.ToArray(), contentType ?? "application/octet-stream", downloadFileName);
            return Task.FromResult(new MediaStorageSaveResult(key, key, contentType ?? "", m.Length, null, downloadFileName));
        }
        public Task<byte[]?> ReadAsBytesAsync(string storageKey, CancellationToken ct = default) => Task.FromResult(Stored.TryGetValue(storageKey, out var s) ? s.Bytes : null);
        public Task<MediaStorageObjectMetadata?> GetMetadataAsync(string storageKey, CancellationToken ct = default) => Task.FromResult<MediaStorageObjectMetadata?>(null);
        public Task<string?> GenerateTemporaryReadUrlAsync(string storageKey, TimeSpan ttl, CancellationToken ct = default) => Task.FromResult<string?>(null);
        public Task DeleteAsync(string storageKey, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Store : ICourseCopyStore
    {
        public readonly List<CourseCopyOffering> Offerings = [];
        public readonly Dictionary<Guid, CourseContent> Content = [];
        public readonly List<EditorImage> Files = [];
        public readonly List<CourseContent> Imported = [];
        public Task<CourseCopyOffering?> OfferingAsync(Guid offeringId, CancellationToken ct = default) => Task.FromResult(Offerings.FirstOrDefault(o => o.OfferingId == offeringId));
        public Task<IReadOnlyList<CourseCopyOffering>> OfferingsAsync(Guid? tenantId, IReadOnlyCollection<Guid>? departmentIds, Guid? teacherUserId, int limit, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Guid>>(userId == Teacher ? [Dept] : []);
        public Task<CourseTemplate?> TemplateAsync(Guid offeringId, CancellationToken ct = default) => Task.FromResult<CourseTemplate?>(null);
        public Task<IReadOnlyList<(CourseTemplate Template, CourseCopyOffering Offering)>> TemplatesAsync(Guid? tenantId, CancellationToken ct = default) => throw new NotSupportedException();
        public void AddTemplate(CourseTemplate template) => throw new NotSupportedException();
        public void RemoveTemplate(CourseTemplate template) => throw new NotSupportedException();
        public Task<CourseContent> ReadAsync(CourseCopyOffering offering, CancellationToken ct = default) => Task.FromResult(Content.GetValueOrDefault(offering.OfferingId) ?? new CourseContent());
        public Task SaveCopyAsync(CourseContent copy, CourseCopyRun run, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<(CourseCopyRun Run, string CopiedBy)>> RunsAsync(Guid targetOfferingId, int limit, CancellationToken ct = default) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyDictionary<Guid, EditorImage>> EditorFilesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, EditorImage>>(Files.Where(f => ids.Contains(f.Id)).ToDictionary(f => f.Id));
        public Task<int> LastWeekAsync(Guid offeringId, CancellationToken ct = default) => Task.FromResult(Offerings.Any(o => o.OfferingId == offeringId) ? 3 : 0);
        public Task SaveImportAsync(CourseContent content, IReadOnlyList<EditorImage> files, CancellationToken ct = default)
        {
            Imported.Add(content);
            Files.AddRange(files);
            return Task.CompletedTask;
        }

        // Following templates is not part of import and export.
        public Task<CourseTemplateFollower?> FollowerAsync(Guid templateOfferingId, Guid offeringId, CancellationToken ct = default) => Task.FromResult<CourseTemplateFollower?>(null);
        public Task<IReadOnlyList<CourseTemplateFollower>> FollowersAsync(Guid templateOfferingId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CourseTemplateFollower>>([]);
        public Task<IReadOnlyList<CourseTemplateFollower>> FollowedAsync(Guid offeringId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CourseTemplateFollower>>([]);
        public void AddFollower(CourseTemplateFollower follower) { }
        public Task<List<CourseCopyLink>> LinksAsync(Guid followerId, CancellationToken ct = default) => Task.FromResult(new List<CourseCopyLink>());
        public void AddLinks(IEnumerable<CourseCopyLink> links) { }
        public void RemoveLinks(IEnumerable<CourseCopyLink> links) { }
        public Task<CourseContent> ReadForUpdateAsync(CourseCopyOffering offering, CancellationToken ct = default) => Task.FromResult(new CourseContent());
        public Task<IReadOnlySet<Guid>> QuizzesWithAttemptsAsync(IReadOnlyCollection<Guid> quizIds, CancellationToken ct = default) => Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>());
        public Task<IReadOnlySet<Guid>> AssignmentsWithSubmissionsAsync(IReadOnlyCollection<Guid> assignmentIds, CancellationToken ct = default) => Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>());
        public Task SaveSyncAsync(CourseContent added, CourseCopyRun run, CancellationToken ct = default) => Task.CompletedTask;
        public void DiscardChanges() { }
    }

    private static readonly Guid Dept = Guid.NewGuid(), Teacher = Guid.NewGuid(), Tenant = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);

    private static CourseCopyOffering Offering(Guid? teacher = null, Guid? dept = null)
        => new(Guid.NewGuid(), Guid.NewGuid(), "MTH07", "Mathematics", dept ?? Dept, Tenant, null, Guid.NewGuid(), "Class 7 — 2026", new DateTime(2026, 8, 1), teacher ?? Teacher, "Mr Siddiqui");

    private static readonly CourseCopyActor Me = new(Teacher, "Faculty", Tenant);

    [Fact]
    public async Task A_course_exports_and_imports_again_with_its_pictures_assignments_and_questions()
    {
        var store = new Store();
        var media = new Media();
        var service = new CourseCopyService(store, null, media);
        var source = Offering();
        var target = Offering();
        store.Offerings.AddRange([source, target]);

        var picture = await media.SaveAsync(new MemoryStream(Png), "editor-images", ".png", "image/png");
        var image = new EditorImage(picture.StorageKey, "image/png", Png.Length, Teacher);
        store.Files.Add(image);
        var content = new CourseContent();
        var week = new CourseContentModule(source.OfferingId, "Week 1: Fractions", 1, "<p>This week: fractions.</p>");
        content.Modules.Add(week);
        var homework = new Assignment(source.OfferingId, "Homework 1", "<p>Exercises 1–5.</p>", Now.AddDays(5), 20);
        var extra = new Assignment(source.OfferingId, "Project", null, Now.AddDays(30), 50);
        content.Assignments.AddRange([homework, extra]);
        var quiz = new Quiz(source.OfferingId, "Fractions check", Teacher, "<p>No calculators.</p>", 20, 2);
        content.Quizzes.Add(quiz);
        var mc = new QuizQuestion(quiz.Id, "<p>Which is half?</p>", QuestionType.MultipleChoice, 2, 1);
        var blank = new QuizQuestion(quiz.Id, "Capital: [[b1]]", QuestionType.FillInBlank, 1, 2, QuizJson.Write(new FillInBlankConfig([new BlankDefinition("b1", ["Islamabad"])])));
        var number = new QuizQuestion(quiz.Id, "Pi?", QuestionType.Numeric, 1, 3, QuizJson.Write(new NumericConfig(3.14, 0.01)));
        var order = new QuizQuestion(quiz.Id, "Order these", QuestionType.Ordering, 1, 4, QuizJson.Write(new OrderingConfig([new OrderingItem("a", "1"), new OrderingItem("b", "2")])));
        content.Questions.AddRange([mc, blank, number, order]);
        content.Options.AddRange([new QuizOption(mc.Id, "1/2", true, 1), new QuizOption(mc.Id, "1/3", false, 2)]);
        content.Items.AddRange([
            new ModuleItem(week.Id, source.OfferingId, ModuleItemType.Page, null, "What is a fraction?", null, $"<h2>Parts</h2><p><img src=\"/Portal/EditorImage/{image.Id}\" alt=\"A pie\"></p>", 1, Teacher),
            new ModuleItem(week.Id, source.OfferingId, ModuleItemType.ExternalUrl, null, "Games", "https://example.org/games", null, 2, Teacher),
            new ModuleItem(week.Id, source.OfferingId, ModuleItemType.Assignment, homework.Id, "Homework 1", null, null, 3, Teacher),
            new ModuleItem(week.Id, source.OfferingId, ModuleItemType.Quiz, quiz.Id, "Fractions check", null, null, 4, Teacher)]);
        store.Content[source.OfferingId] = content;

        var exported = await service.ExportAsync(Me, source.OfferingId, default);
        Assert.True(exported.Ok, exported.Error);
        Assert.Equal("MTH07-Class-7---2026.imscc", exported.Value.FileName);
        using (var zip = new ZipArchive(new MemoryStream(exported.Value.Content)))
        {
            Assert.NotNull(zip.GetEntry($"web_resources/files/{image.Id:N}.png"));
            var page = Assert.Single(zip.Entries, e => e.FullName.StartsWith("wiki_content/") && Read(e).Contains("<h2>Parts</h2>"));
            Assert.Contains($"src=\"../web_resources/files/{image.Id:N}.png\"", Read(page));
        }

        var imported = await service.ImportAsync(Me, target.OfferingId, new MemoryStream(exported.Value.Content), "maths.imscc", Now, default);
        Assert.True(imported.Ok, imported.Error);
        var r = imported.Value!;
        Assert.Equal(("Common Cartridge", 2, 2, 1, 2, 1, 3), (r.Format, r.Modules, r.Pages, r.Links, r.Assignments, r.Quizzes, r.Questions));

        var copy = Assert.Single(store.Imported);
        Assert.Equal(["Week 1: Fractions", "Other content"], copy.Modules.Select(m => m.Title));
        Assert.Equal([4, 5], copy.Modules.Select(m => m.WeekNumber));           // after the course's own modules
        Assert.All(copy.Modules, m => Assert.Equal(target.OfferingId, m.OfferingId));
        Assert.False(copy.Assignments.Any(a => a.IsPublished) || copy.Quizzes.Any(q => q.IsPublished));
        var newPicture = Assert.Single(store.Files, f => f.Id != image.Id);
        var pageItem = copy.Items.Single(i => i.Title == "What is a fraction?");
        Assert.Contains($"<img src=\"/Portal/EditorImage/{newPicture.Id}\" alt=\"A pie\">", pageItem.Body);
        Assert.Equal(Png, media.Stored[newPicture.StorageKey].Bytes);
        Assert.Equal(20, copy.Assignments.Single(a => a.Title == "Homework 1").MaxMarks);
        var importedQuiz = copy.Quizzes.Single();
        Assert.Equal((20, 2), (importedQuiz.TimeLimitMinutes!.Value, importedQuiz.MaxAttempts));
        Assert.Equal([QuestionType.MultipleChoice, QuestionType.FillInBlank, QuestionType.Numeric], copy.Questions.OrderBy(q => q.OrderIndex).Select(q => q.Type));
        Assert.Equal(["Islamabad"], QuizJson.Read<FillInBlankConfig>(copy.Questions.Single(q => q.Type == QuestionType.FillInBlank).ConfigJson)!.Blanks[0].Answers);
        Assert.Equal(2, copy.Options.Count(o => copy.Questions.Any(q => q.Id == o.QuizQuestionId)));
        Assert.Equal([ModuleItemType.Page, ModuleItemType.Page, ModuleItemType.ExternalUrl, ModuleItemType.Assignment, ModuleItemType.Quiz],
            copy.Items.Where(i => i.ModuleId == copy.Modules[0].Id).OrderBy(i => i.Position).Select(i => i.ItemType)); // the module's introduction first
    }

    [Fact]
    public async Task A_moodle_backup_and_a_qti_file_import_and_unknown_files_and_other_courses_are_refused()
    {
        var store = new Store();
        var media = new Media();
        var service = new CourseCopyService(store, null, media);
        var mine = Offering();
        var theirs = Offering(teacher: Guid.NewGuid(), dept: Guid.NewGuid());
        store.Offerings.AddRange([mine, theirs]);

        var moodle = await service.ImportAsync(Me, mine.OfferingId, new MemoryStream(MoodleSample()), "science.mbz", Now, default);
        Assert.True(moodle.Ok, moodle.Error);
        Assert.Equal(("Moodle backup", 1, 1, 1, 1, 1, 3), (moodle.Value!.Format, moodle.Value.Modules, moodle.Value.Pages, moodle.Value.Links, moodle.Value.Assignments,
            moodle.Value.Quizzes, moodle.Value.Questions));
        Assert.Contains(store.Imported[0].Items, i => i.Body?.Contains("/Portal/EditorImage/") == true);

        var qti = await service.ImportAsync(Me, mine.OfferingId, new MemoryStream(U(CanvasQti)), "quiz.xml", Now, default);
        Assert.True(qti.Ok, qti.Error);
        Assert.Equal(("QTI", 1, 6), (qti.Value!.Format, qti.Value.Quizzes, qti.Value.Questions));
        Assert.Contains(store.Imported[1].Questions, q => q.Type == QuestionType.Matching);

        Assert.Equal(403, (await service.ImportAsync(Me, theirs.OfferingId, new MemoryStream(U(CanvasQti)), "quiz.xml", Now, default)).Status);
        Assert.Equal(403, (await service.ExportAsync(Me, theirs.OfferingId, default)).Status);
        var junk = await service.ImportAsync(Me, mine.OfferingId, new MemoryStream(U("<html>not a course</html>")), "x.html", Now, default);
        Assert.Equal((400, "The file is not a Common Cartridge, a Moodle backup or a QTI quiz."), (junk.Status, junk.Error));
        var empty = await service.ImportAsync(Me, mine.OfferingId, new MemoryStream(Zip(("readme.txt", U("hi")))), "x.zip", Now, default);
        Assert.Equal(400, empty.Status);
        Assert.Equal(2, store.Imported.Count);
    }
}
