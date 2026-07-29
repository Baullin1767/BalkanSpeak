using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BalkanSpeak.Topics;
using NUnit.Framework;
using UnityEngine;

public sealed class TopicProgressTests
{
    private string progressPath;

    [SetUp]
    public void SetUp()
    {
        progressPath = Path.Combine(
            Application.temporaryCachePath,
            "BalkanSpeakTests",
            $"topic-progress-{Guid.NewGuid():N}.json");
    }

    [TearDown]
    public void TearDown()
    {
        DeleteIfExists(progressPath);
        DeleteIfExists(progressPath + ".bak");
        DeleteIfExists(progressPath + ".tmp");
    }

    [Test]
    public void Registry_HasExplicitCategoriesAndOrderedUnlockRules()
    {
        TopicRegistry registry = LoadRegistry();
        List<TopicEntry> everyday = registry.GetTopics(TopicCategory.Everyday);
        List<TopicEntry> podology = registry.GetTopics(TopicCategory.Podology);

        Assert.That(everyday.Select(topic => topic.Id), Is.EqualTo(new[] { "tema1", "tema2", "tema3" }));
        Assert.That(everyday.All(topic => topic.UnlockMode == TopicUnlockMode.AlwaysUnlocked), Is.True);
        Assert.That(podology.Count, Is.EqualTo(30));
        Assert.That(podology.Select(topic => topic.Order), Is.EqualTo(Enumerable.Range(1, 30)));
        Assert.That(podology.All(topic => topic.UnlockMode == TopicUnlockMode.Sequential), Is.True);
    }

    [Test]
    public void FreshProfile_UnlocksLegacyAndOnlyFirstPodologyTopic()
    {
        TopicRegistry registry = LoadRegistry();
        TopicProgressTracker tracker = new TopicProgressTracker(registry.Topics, progressPath);

        Assert.That(tracker.IsUnlocked("tema1"), Is.True);
        Assert.That(tracker.IsUnlocked("tema2"), Is.True);
        Assert.That(tracker.IsUnlocked("tema3"), Is.True);
        Assert.That(tracker.IsUnlocked("podo-day-01"), Is.True);
        Assert.That(tracker.IsUnlocked("podo-day-02"), Is.False);
        Assert.That(tracker.IsUnlocked("podo-day-30"), Is.False);
    }

    [Test]
    public void Completion_UnlocksExactlyOneNextTopic()
    {
        TopicRegistry registry = LoadRegistry();
        TopicProgressTracker tracker = new TopicProgressTracker(registry.Topics, progressPath);

        for (int i = 1; i <= 3; i++)
        {
            TopicActivityUpdateResult partial = tracker.RecordActivity(
                "podo-day-01",
                TopicActivity.Quiz,
                $"quiz-test-{i}",
                4);
            Assert.That(partial.TopicCompleted, Is.False);
            Assert.That(tracker.IsUnlocked("podo-day-02"), Is.False);
        }

        TopicActivityUpdateResult completed = tracker.RecordActivity(
            "podo-day-01",
            TopicActivity.Quiz,
            "quiz-test-4",
            4);

        Assert.That(completed.TopicCompleted, Is.True);
        Assert.That(completed.UnlockedTopicId, Is.EqualTo("podo-day-02"));
        Assert.That(tracker.IsUnlocked("podo-day-02"), Is.True);
        Assert.That(tracker.IsUnlocked("podo-day-03"), Is.False);
    }

    [Test]
    public void Progress_PersistsAcrossTrackerReload()
    {
        TopicRegistry registry = LoadRegistry();
        TopicProgressTracker firstRun = new TopicProgressTracker(registry.Topics, progressPath);
        CompleteWithUniqueItems(firstRun, "podo-day-01", TopicActivity.WordCards, 6);

        TopicProgressTracker secondRun = new TopicProgressTracker(registry.Topics, progressPath);

        Assert.That(secondRun.IsCompleted("podo-day-01"), Is.True);
        Assert.That(secondRun.IsUnlocked("podo-day-02"), Is.True);
        Assert.That(secondRun.GetRecordedCount("podo-day-01", TopicActivity.WordCards), Is.EqualTo(6));
    }

    [Test]
    public void LockedTopic_CannotRecordProgressOrSkipSequence()
    {
        TopicRegistry registry = LoadRegistry();
        TopicProgressTracker tracker = new TopicProgressTracker(registry.Topics, progressPath);

        for (int i = 0; i < 10; i++)
        {
            TopicActivityUpdateResult result = tracker.RecordActivity(
                "podo-day-03",
                TopicActivity.CompareTranslation,
                $"pair-{i}",
                4);
            Assert.That(result.Accepted, Is.False);
        }

        Assert.That(tracker.IsCompleted("podo-day-03"), Is.False);
        Assert.That(tracker.IsUnlocked("podo-day-02"), Is.False);
        Assert.That(tracker.IsUnlocked("podo-day-03"), Is.False);
        Assert.That(tracker.IsUnlocked("podo-day-04"), Is.False);
    }

    [Test]
    public void StableTopicIds_PreserveProgressWhenContentMetadataChanges()
    {
        TopicRegistry registry = LoadRegistry();
        TopicProgressTracker original = new TopicProgressTracker(registry.Topics, progressPath);
        CompleteWithUniqueItems(original, "podo-day-01", TopicActivity.MakeSentence, 4);

        List<TopicEntry> updatedTopics = registry.Topics
            .Select(topic => new TopicEntry(
                topic.Id,
                topic.NameRussian + " updated",
                topic.ResourceFolder,
                topic.Category,
                topic.Order,
                topic.UnlockMode))
            .Reverse()
            .ToList();
        TopicProgressTracker afterContentUpdate = new TopicProgressTracker(updatedTopics, progressPath);

        Assert.That(afterContentUpdate.IsCompleted("podo-day-01"), Is.True);
        Assert.That(afterContentUpdate.IsUnlocked("podo-day-02"), Is.True);
        Assert.That(afterContentUpdate.IsUnlocked("podo-day-03"), Is.False);
    }

    private static TopicRegistry LoadRegistry()
    {
        TopicRegistry registry = Resources.Load<TopicRegistry>("Topics/topic_registry");
        Assert.That(registry, Is.Not.Null);
        return registry;
    }

    private static void CompleteWithUniqueItems(
        TopicProgressTracker tracker,
        string topicId,
        TopicActivity activity,
        int requirement)
    {
        for (int i = 0; i < requirement; i++)
        {
            tracker.RecordActivity(topicId, activity, $"item-{i}", requirement);
        }
    }

    private static void DeleteIfExists(string path)
    {
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
