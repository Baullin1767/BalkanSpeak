using System;
using System.Collections.Generic;
using System.IO;
using BalkanSpeak.Archive;
using BalkanSpeak.Topics;
using NUnit.Framework;
using UnityEngine;

public sealed class ReviewSchedulingTests
{
    private static readonly DateTime Now = new DateTime(
        2026,
        7,
        29,
        12,
        0,
        0,
        DateTimeKind.Utc);

    private readonly List<string> temporaryPaths = new List<string>();
    private readonly IReviewRandom firstRandom = new FirstRandom();

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < temporaryPaths.Count; i++)
        {
            DeleteIfExists(temporaryPaths[i]);
            DeleteIfExists(temporaryPaths[i] + ".bak");
            DeleteIfExists(temporaryPaths[i] + ".tmp");
        }

        temporaryPaths.Clear();
    }

    [Test]
    public void CorrectSeries_IncreasesCooldownAndMakesStrongItemLessFrequent()
    {
        ReviewScheduleState first = ReviewSchedulingPolicy.CreateNew(
            "quiz:strong",
            ReviewItemKind.Sentence);
        first = ReviewSchedulingPolicy.RegisterCorrect(first, Now);
        ReviewScheduleState second = ReviewSchedulingPolicy.RegisterCorrect(
            first,
            Now.AddMinutes(first.IntervalMinutes));

        Assert.That(first.IntervalMinutes, Is.EqualTo(5));
        Assert.That(second.IntervalMinutes, Is.EqualTo(30));
        Assert.That(second.NextReviewUtcTicks, Is.GreaterThan(first.NextReviewUtcTicks));

        ReviewScheduleState weak = ReviewSchedulingPolicy.CreateNew(
            "quiz:weak",
            ReviewItemKind.Sentence);
        List<ReviewSelectionCandidate> candidates = new List<ReviewSelectionCandidate>
        {
            new ReviewSelectionCandidate(0, false, second),
            new ReviewSelectionCandidate(1, false, weak)
        };

        int selected = ReviewSchedulingPolicy.SelectNext(
            candidates,
            Now,
            0,
            firstRandom);

        Assert.That(selected, Is.EqualTo(1));
    }

    [Test]
    public void Mastery_BecomesDueAndReturnsOnReviewCadence()
    {
        ReviewScheduleState mastered = CorrectTimes(
            ReviewSchedulingPolicy.CreateNew("quiz:mastered", ReviewItemKind.Sentence),
            ReviewSchedulingPolicy.MasteryCorrectAnswers,
            Now);
        ReviewScheduleState active = ReviewSchedulingPolicy.CreateNew(
            "quiz:active",
            ReviewItemKind.Sentence);
        List<ReviewSelectionCandidate> candidates = new List<ReviewSelectionCandidate>
        {
            new ReviewSelectionCandidate(0, false, mastered),
            new ReviewSelectionCandidate(1, false, active)
        };

        Assert.That(mastered.IsMastered, Is.True);
        Assert.That(mastered.IntervalMinutes, Is.EqualTo(1440));
        Assert.That(
            ReviewSchedulingPolicy.SelectNext(candidates, Now, 4, firstRandom),
            Is.EqualTo(1));
        Assert.That(
            ReviewSchedulingPolicy.SelectNext(
                candidates,
                new DateTime(mastered.NextReviewUtcTicks, DateTimeKind.Utc),
                4,
                firstRandom),
            Is.EqualTo(0));
    }

    [Test]
    public void LargeArchive_SelectsOldestDueItemFirst()
    {
        List<ReviewSelectionCandidate> candidates = new List<ReviewSelectionCandidate>();
        for (int i = 0; i < 100; i++)
        {
            ReviewScheduleState state = MasteredState(
                "quiz:archive-" + i,
                Now.AddHours(-i - 1),
                Now.AddHours(-i - 2));
            candidates.Add(new ReviewSelectionCandidate(i, false, state));
        }

        int selected = ReviewSchedulingPolicy.SelectNext(
            candidates,
            Now,
            0,
            firstRandom);

        Assert.That(selected, Is.EqualTo(99));
    }

    [Test]
    public void AllMasteredBeforeDue_FallsBackToEarliestWaitingItem()
    {
        List<ReviewSelectionCandidate> candidates = new List<ReviewSelectionCandidate>
        {
            new ReviewSelectionCandidate(
                0,
                false,
                MasteredState("quiz:later", Now.AddDays(3), Now.AddDays(-1))),
            new ReviewSelectionCandidate(
                1,
                false,
                MasteredState("quiz:first", Now.AddDays(1), Now.AddDays(-3))),
            new ReviewSelectionCandidate(
                2,
                false,
                MasteredState("quiz:middle", Now.AddDays(2), Now.AddDays(-2)))
        };

        int selected = ReviewSchedulingPolicy.SelectNext(
            candidates,
            Now,
            0,
            firstRandom);

        Assert.That(selected, Is.EqualTo(1));
    }

    [Test]
    public void DueReviews_DoNotStarveActiveMaterial()
    {
        ReviewScheduleState due = MasteredState(
            "quiz:due",
            Now.AddDays(-2),
            Now.AddDays(-3));
        ReviewScheduleState active = ReviewSchedulingPolicy.CreateNew(
            "quiz:active",
            ReviewItemKind.Sentence);
        List<ReviewSelectionCandidate> candidates = new List<ReviewSelectionCandidate>
        {
            new ReviewSelectionCandidate(0, false, due),
            new ReviewSelectionCandidate(1, false, active)
        };

        int reviewSelections = 0;
        int activeSelections = 0;
        for (int ordinal = 0; ordinal < 20; ordinal++)
        {
            int selected = ReviewSchedulingPolicy.SelectNext(
                candidates,
                Now,
                ordinal,
                firstRandom);
            if (selected == 0)
            {
                reviewSelections++;
            }
            else if (selected == 1)
            {
                activeSelections++;
            }
        }

        Assert.That(reviewSelections, Is.EqualTo(4));
        Assert.That(activeSelections, Is.EqualTo(16));
    }

    [Test]
    public void MostlyMasteredPool_UsesControlledEarlyReminder()
    {
        List<ReviewSelectionCandidate> candidates = new List<ReviewSelectionCandidate>
        {
            new ReviewSelectionCandidate(
                0,
                false,
                ReviewSchedulingPolicy.CreateNew("quiz:active", ReviewItemKind.Sentence)),
            new ReviewSelectionCandidate(
                1,
                false,
                MasteredState("quiz:review-1", Now.AddDays(4), Now.AddDays(-10))),
            new ReviewSelectionCandidate(
                2,
                false,
                MasteredState("quiz:review-2", Now.AddDays(2), Now.AddDays(-8))),
            new ReviewSelectionCandidate(
                3,
                false,
                MasteredState("quiz:review-3", Now.AddDays(3), Now.AddDays(-9))),
            new ReviewSelectionCandidate(
                4,
                false,
                MasteredState("quiz:review-4", Now.AddDays(1), Now.AddDays(-7)))
        };

        Assert.That(
            ReviewSchedulingPolicy.SelectNext(candidates, Now, 3, firstRandom),
            Is.EqualTo(0));
        Assert.That(
            ReviewSchedulingPolicy.SelectNext(candidates, Now, 4, firstRandom),
            Is.EqualTo(4));
    }

    [Test]
    public void LegacyJson_MigratesWithoutLosingArchiveOrCorrectCounts()
    {
        string path = NewTemporaryPath("archive-migration");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(
            path,
            "{\n"
            + "  \"archivedWords\": [{\"serbian\":\"zdravo\",\"russian\":\"hello\"}],\n"
            + "  \"archivedSentences\": [{\"serbian\":\"Dobar dan\",\"russian\":\"\"}],\n"
            + "  \"progress\": [\n"
            + "    {\"key\":\"quiz:q1\",\"correctCount\":6},\n"
            + "    {\"key\":\"compare:p1\",\"correctCount\":2}\n"
            + "  ]\n"
            + "}");

        ReviewProgressStore store = new ReviewProgressStore(path, new FixedClock(Now));
        ReviewScheduleState quiz = store.GetState(
            new ReviewSelectionItem(
                "quiz:q1",
                ReviewItemKind.Sentence,
                "Dobar dan",
                string.Empty,
                false),
            false);
        ReviewScheduleState compare = store.GetState(
            new ReviewSelectionItem(
                "compare:p1",
                ReviewItemKind.Word,
                "drugo",
                "second",
                false),
            false);
        ReviewScheduleState manualWord = store.GetState(
            new ReviewSelectionItem(
                "wordcards:w1",
                ReviewItemKind.Word,
                "zdravo",
                "hello",
                false),
            true);

        Assert.That(store.FormatVersion, Is.EqualTo(ReviewProgressStore.CurrentVersion));
        Assert.That(store.LegacyArchivedWordCount, Is.EqualTo(1));
        Assert.That(store.LegacyArchivedSentenceCount, Is.EqualTo(1));
        Assert.That(quiz.CorrectCount, Is.EqualTo(6));
        Assert.That(quiz.IsMastered, Is.True);
        Assert.That(compare.CorrectCount, Is.EqualTo(2));
        Assert.That(compare.IsMastered, Is.False);
        Assert.That(manualWord.IsMastered, Is.True);
        StringAssert.Contains("\"version\": 2", File.ReadAllText(path));

        ReviewProgressStore reloaded = new ReviewProgressStore(path, new FixedClock(Now));
        Assert.That(
            reloaded.GetState(
                new ReviewSelectionItem(
                    "wordcards:w1",
                    ReviewItemKind.Word,
                    "zdravo",
                    "hello",
                    false),
                false).IsMastered,
            Is.True);
        Assert.That(
            reloaded.GetState(
                new ReviewSelectionItem(
                    "compare:p1",
                    ReviewItemKind.Word,
                    "drugo",
                    "second",
                    false),
                false).CorrectCount,
            Is.EqualTo(2));
    }

    [Test]
    public void IncorrectAnswer_ResetsIntervalAndReturnsMasteredItemToActivePool()
    {
        ReviewScheduleState mastered = CorrectTimes(
            ReviewSchedulingPolicy.CreateNew("quiz:lapse", ReviewItemKind.Sentence),
            ReviewSchedulingPolicy.MasteryCorrectAnswers + 2,
            Now);
        ReviewScheduleState lapsed = ReviewSchedulingPolicy.RegisterIncorrect(
            mastered,
            Now.AddDays(10));

        Assert.That(lapsed.IsMastered, Is.False);
        Assert.That(lapsed.CorrectCount, Is.LessThan(ReviewSchedulingPolicy.MasteryCorrectAnswers));
        Assert.That(lapsed.IntervalMinutes, Is.Zero);
        Assert.That(lapsed.NextReviewUtcTicks, Is.EqualTo(Now.AddDays(10).Ticks));
        Assert.That(lapsed.LapseCount, Is.EqualTo(1));
    }

    [Test]
    public void PendingSequentialProgress_OutranksArchiveAndCanUnlockNextTopic()
    {
        ReviewScheduleState overdue = MasteredState(
            "quiz:old-review",
            Now.AddDays(-10),
            Now.AddDays(-20));
        ReviewScheduleState pendingMastered = MasteredState(
            "quiz:new-topic-item",
            Now.AddDays(10),
            Now.AddDays(-1));
        List<ReviewSelectionCandidate> candidates = new List<ReviewSelectionCandidate>
        {
            new ReviewSelectionCandidate(0, false, overdue),
            new ReviewSelectionCandidate(1, true, pendingMastered)
        };

        Assert.That(
            ReviewSchedulingPolicy.SelectNext(candidates, Now, 4, firstRandom),
            Is.EqualTo(1));

        TopicRegistry registry = Resources.Load<TopicRegistry>("Topics/topic_registry");
        Assert.That(registry, Is.Not.Null);
        string path = NewTemporaryPath("topic-progress");
        TopicProgressTracker tracker = new TopicProgressTracker(registry.Topics, path);
        for (int i = 0; i < 4; i++)
        {
            tracker.RecordActivity(
                "podo-day-01",
                TopicActivity.Quiz,
                "review-compatible-" + i,
                4);
        }

        Assert.That(tracker.IsCompleted("podo-day-01"), Is.True);
        Assert.That(tracker.IsUnlocked("podo-day-02"), Is.True);
        Assert.That(tracker.IsUnlocked("podo-day-03"), Is.False);
    }

    [Test]
    public void SameContentInDifferentGames_HasIndependentStableKeys()
    {
        string quizKey = ReviewItemKey.Quiz("shared-id");
        string sentenceKey = ReviewItemKey.MakeSentence("shared-id");
        Assert.That(quizKey, Is.Not.EqualTo(sentenceKey));

        string path = NewTemporaryPath("independent-keys");
        ReviewProgressStore store = new ReviewProgressStore(path, new FixedClock(Now));
        ReviewSelectionItem quiz = new ReviewSelectionItem(
            quizKey,
            ReviewItemKind.Sentence,
            "Isti sadržaj",
            string.Empty,
            false);
        ReviewSelectionItem makeSentence = new ReviewSelectionItem(
            sentenceKey,
            ReviewItemKind.Sentence,
            "Isti sadržaj",
            string.Empty,
            false);

        for (int i = 0; i < ReviewSchedulingPolicy.MasteryCorrectAnswers; i++)
        {
            store.RegisterCorrect(quiz);
        }

        Assert.That(store.GetState(quiz, false).IsMastered, Is.True);
        Assert.That(store.GetState(makeSentence, true).IsMastered, Is.False);
    }

    private string NewTemporaryPath(string prefix)
    {
        string path = Path.Combine(
            Application.temporaryCachePath,
            "BalkanSpeakTests",
            prefix + "-" + Guid.NewGuid().ToString("N") + ".json");
        temporaryPaths.Add(path);
        return path;
    }

    private static ReviewScheduleState CorrectTimes(
        ReviewScheduleState state,
        int count,
        DateTime start)
    {
        ReviewScheduleState current = state;
        DateTime answerTime = start;
        for (int i = 0; i < count; i++)
        {
            current = ReviewSchedulingPolicy.RegisterCorrect(current, answerTime);
            answerTime = answerTime.AddMinutes(Math.Max(1, current.IntervalMinutes));
        }

        return current;
    }

    private static ReviewScheduleState MasteredState(
        string key,
        DateTime nextReview,
        DateTime lastReviewed)
    {
        return new ReviewScheduleState(
            key,
            ReviewItemKind.Sentence,
            ReviewSchedulingPolicy.MasteryCorrectAnswers,
            true,
            lastReviewed.Ticks,
            lastReviewed.Ticks,
            nextReview.Ticks,
            1440,
            0);
    }

    private static void DeleteIfExists(string path)
    {
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private sealed class FixedClock : IReviewClock
    {
        public FixedClock(DateTime now)
        {
            UtcNow = now;
        }

        public DateTime UtcNow { get; }
    }

    private sealed class FirstRandom : IReviewRandom
    {
        public int Range(int minInclusive, int maxExclusive)
        {
            return minInclusive;
        }
    }
}
