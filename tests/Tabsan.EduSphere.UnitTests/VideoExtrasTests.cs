using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>Video captions (.srt turned into WebVTT, other files refused) and in-video questions' rules.</summary>
public class VideoExtrasTests
{
    [Fact]
    public void Captions_AcceptWebVttAndSubRip_Only()
    {
        var vtt = new VideoCaption(Guid.NewGuid(), "EN", "English", "﻿WEBVTT\r\n\r\n00:00:01.000 --> 00:00:02.000\r\nHello", true);
        Assert.Equal(("en", "WEBVTT\n\n00:00:01.000 --> 00:00:02.000\nHello\n"), (vtt.Language, vtt.Vtt));

        var srt = VideoCaption.ToVtt("1\n00:00:01,000 --> 00:00:02,500\nRivers flow.\n\n2\n00:00:03,000 --> 00:00:04,000\nTo the sea.\n");
        Assert.Equal("WEBVTT\n\n00:00:01.000 --> 00:00:02.500\nRivers flow.\n\n00:00:03.000 --> 00:00:04.000\nTo the sea.\n\n", srt);

        Assert.Throws<ArgumentException>(() => VideoCaption.ToVtt("<script>alert(1)</script>"));
        Assert.Throws<ArgumentException>(() => new VideoCaption(Guid.NewGuid(), "english!", "English", "WEBVTT", false));
        Assert.Throws<ArgumentException>(() => VideoCaption.ToVtt("WEBVTT\n" + new string('x', VideoCaption.MaxBytes)));
        Assert.Equal("ur-pk", new VideoCaption(Guid.NewGuid(), "ur-PK", "اردو", "WEBVTT", false).Language);
    }

    [Fact]
    public void Questions_NeedTwoAnswersAndARightOne()
    {
        var q = new VideoQuestion(Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => q.Update(10, "Which?", [new VideoChoice("A", true)], null));
        Assert.Throws<ArgumentException>(() => q.Update(10, "Which?", [new VideoChoice("A", false), new VideoChoice("B", false)], null));
        Assert.Throws<ArgumentException>(() => q.Update(-1, "Which?", [new VideoChoice("A", true), new VideoChoice("B", false)], null));
        q.Update(90, " Which river? ", [new VideoChoice(" Indus ", true), new VideoChoice("Ravi", false), new VideoChoice(" ", false)], " Longest. ");
        Assert.Equal((90, "Which river?", "Longest."), (q.AtSeconds, q.Question, q.Explanation));
        Assert.Equal(["Indus", "Ravi"], q.Choices().Select(c => c.Text));
    }
}
