using System;
using System.Collections.Generic;

namespace BalkanSpeak.Archive
{
    public enum ReviewItemKind
    {
        Word = 0,
        Sentence = 1
    }

    public interface IReviewClock
    {
        DateTime UtcNow { get; }
    }

    public interface IReviewRandom
    {
        int Range(int minInclusive, int maxExclusive);
    }

    public sealed class SystemReviewClock : IReviewClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    public sealed class UnityReviewRandom : IReviewRandom
    {
        public int Range(int minInclusive, int maxExclusive)
        {
            return UnityEngine.Random.Range(minInclusive, maxExclusive);
        }
    }

    public sealed class ReviewScheduleState
    {
        public ReviewScheduleState(
            string key,
            ReviewItemKind kind,
            int correctCount,
            bool isMastered,
            long lastSeenUtcTicks,
            long lastReviewedUtcTicks,
            long nextReviewUtcTicks,
            int intervalMinutes,
            int lapseCount)
        {
            Key = key ?? string.Empty;
            Kind = kind;
            CorrectCount = Math.Max(0, correctCount);
            IsMastered = isMastered;
            LastSeenUtcTicks = Math.Max(0L, lastSeenUtcTicks);
            LastReviewedUtcTicks = Math.Max(0L, lastReviewedUtcTicks);
            NextReviewUtcTicks = Math.Max(0L, nextReviewUtcTicks);
            IntervalMinutes = Math.Max(0, intervalMinutes);
            LapseCount = Math.Max(0, lapseCount);
        }

        public string Key { get; }
        public ReviewItemKind Kind { get; }
        public int CorrectCount { get; }
        public bool IsMastered { get; }
        public long LastSeenUtcTicks { get; }
        public long LastReviewedUtcTicks { get; }
        public long NextReviewUtcTicks { get; }
        public int IntervalMinutes { get; }
        public int LapseCount { get; }
    }

    public readonly struct ReviewSelectionCandidate
    {
        public ReviewSelectionCandidate(int sourceIndex, bool progressPending, ReviewScheduleState state)
        {
            SourceIndex = sourceIndex;
            ProgressPending = progressPending;
            State = state;
        }

        public int SourceIndex { get; }
        public bool ProgressPending { get; }
        public ReviewScheduleState State { get; }
    }

    public static class ReviewItemKey
    {
        public static string WordCards(string itemId)
        {
            return Create("wordcards", itemId);
        }

        public static string Quiz(string itemId)
        {
            return Create("quiz", itemId);
        }

        public static string MakeSentence(string itemId)
        {
            return Create("makesentence", itemId);
        }

        public static string CompareTranslation(string itemId)
        {
            return Create("compare", itemId);
        }

        public static string Create(string activity, string itemId)
        {
            string normalizedActivity = (activity ?? string.Empty).Trim().ToLowerInvariant();
            string normalizedItemId = (itemId ?? string.Empty).Trim();
            return string.IsNullOrWhiteSpace(normalizedActivity) || string.IsNullOrWhiteSpace(normalizedItemId)
                ? string.Empty
                : normalizedActivity + ":" + normalizedItemId;
        }

        public static string StableContentId(string prefix, params string[] values)
        {
            const ulong offset = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offset;

            if (values != null)
            {
                for (int valueIndex = 0; valueIndex < values.Length; valueIndex++)
                {
                    string normalized = (values[valueIndex] ?? string.Empty).Trim().ToLowerInvariant();
                    for (int charIndex = 0; charIndex < normalized.Length; charIndex++)
                    {
                        hash ^= normalized[charIndex];
                        hash *= prime;
                    }

                    hash ^= 0xff;
                    hash *= prime;
                }
            }

            string normalizedPrefix = string.IsNullOrWhiteSpace(prefix) ? "item" : prefix.Trim().ToLowerInvariant();
            return normalizedPrefix + "-" + hash.ToString("x16");
        }
    }

    public static class ReviewSchedulingPolicy
    {
        public const int MasteryCorrectAnswers = 6;
        public const int ReviewCadence = 5;

        private static readonly int[] ActiveIntervalsMinutes = { 0, 5, 30, 120, 480, 720 };
        private static readonly int[] MasteredIntervalsMinutes =
        {
            1440,
            4320,
            10080,
            20160,
            43200,
            86400
        };

        public static ReviewScheduleState CreateNew(string key, ReviewItemKind kind)
        {
            return new ReviewScheduleState(key, kind, 0, false, 0L, 0L, 0L, 0, 0);
        }

        public static ReviewScheduleState RegisterSeen(ReviewScheduleState state, DateTime nowUtc)
        {
            ReviewScheduleState current = state ?? CreateNew(string.Empty, ReviewItemKind.Word);
            return Copy(
                current,
                lastSeenUtcTicks: NormalizeUtc(nowUtc).Ticks);
        }

        public static ReviewScheduleState RegisterCorrect(ReviewScheduleState state, DateTime nowUtc)
        {
            ReviewScheduleState current = state ?? CreateNew(string.Empty, ReviewItemKind.Word);
            DateTime now = NormalizeUtc(nowUtc);
            int correctCount = current.CorrectCount + 1;

            if (current.IsMastered)
            {
                int nextInterval = NextMasteredInterval(current.IntervalMinutes);
                return new ReviewScheduleState(
                    current.Key,
                    current.Kind,
                    correctCount,
                    true,
                    now.Ticks,
                    now.Ticks,
                    now.AddMinutes(nextInterval).Ticks,
                    nextInterval,
                    current.LapseCount);
            }

            if (correctCount >= MasteryCorrectAnswers)
            {
                int firstReviewInterval = MasteredIntervalsMinutes[0];
                return new ReviewScheduleState(
                    current.Key,
                    current.Kind,
                    correctCount,
                    true,
                    now.Ticks,
                    now.Ticks,
                    now.AddMinutes(firstReviewInterval).Ticks,
                    firstReviewInterval,
                    current.LapseCount);
            }

            int activeInterval = ActiveIntervalsMinutes[Math.Min(correctCount, ActiveIntervalsMinutes.Length - 1)];
            return new ReviewScheduleState(
                current.Key,
                current.Kind,
                correctCount,
                false,
                now.Ticks,
                current.LastReviewedUtcTicks,
                now.AddMinutes(activeInterval).Ticks,
                activeInterval,
                current.LapseCount);
        }

        public static ReviewScheduleState RegisterIncorrect(ReviewScheduleState state, DateTime nowUtc)
        {
            ReviewScheduleState current = state ?? CreateNew(string.Empty, ReviewItemKind.Word);
            DateTime now = NormalizeUtc(nowUtc);
            int reducedCorrectCount = Math.Min(
                MasteryCorrectAnswers - 2,
                current.CorrectCount / 2);

            return new ReviewScheduleState(
                current.Key,
                current.Kind,
                reducedCorrectCount,
                false,
                now.Ticks,
                current.LastReviewedUtcTicks,
                now.Ticks,
                0,
                current.LapseCount + 1);
        }

        public static ReviewScheduleState MarkMastered(ReviewScheduleState state, DateTime nowUtc)
        {
            ReviewScheduleState current = state ?? CreateNew(string.Empty, ReviewItemKind.Word);
            DateTime now = NormalizeUtc(nowUtc);
            int firstReviewInterval = MasteredIntervalsMinutes[0];
            return new ReviewScheduleState(
                current.Key,
                current.Kind,
                Math.Max(MasteryCorrectAnswers, current.CorrectCount),
                true,
                now.Ticks,
                now.Ticks,
                now.AddMinutes(firstReviewInterval).Ticks,
                firstReviewInterval,
                current.LapseCount);
        }

        public static int SelectNext(
            IReadOnlyList<ReviewSelectionCandidate> candidates,
            DateTime nowUtc,
            int selectionOrdinal,
            IReviewRandom random)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return -1;
            }

            IReviewRandom randomSource = random ?? new FirstReviewRandom();
            long nowTicks = NormalizeUtc(nowUtc).Ticks;
            List<int> progressPending = new List<int>();
            List<int> activeEligible = new List<int>();
            List<int> activeWaiting = new List<int>();
            List<int> reviewDue = new List<int>();
            List<int> reviewWaiting = new List<int>();

            for (int i = 0; i < candidates.Count; i++)
            {
                ReviewSelectionCandidate candidate = candidates[i];
                ReviewScheduleState state = candidate.State;
                if (state == null)
                {
                    continue;
                }

                if (candidate.ProgressPending)
                {
                    progressPending.Add(i);
                    continue;
                }

                if (!state.IsMastered)
                {
                    if (state.NextReviewUtcTicks <= nowTicks)
                    {
                        activeEligible.Add(i);
                    }
                    else
                    {
                        activeWaiting.Add(i);
                    }

                    continue;
                }

                if (state.NextReviewUtcTicks <= nowTicks)
                {
                    reviewDue.Add(i);
                }
                else
                {
                    reviewWaiting.Add(i);
                }
            }

            if (progressPending.Count > 0)
            {
                return candidates[Pick(
                    candidates,
                    progressPending,
                    CandidateOrder.Progress,
                    randomSource)].SourceIndex;
            }

            bool hasActive = activeEligible.Count > 0 || activeWaiting.Count > 0;
            bool reviewSlot = PositiveModulo(selectionOrdinal + 1, ReviewCadence) == 0;
            if (hasActive)
            {
                if (reviewSlot && reviewDue.Count > 0)
                {
                    return candidates[Pick(
                        candidates,
                        reviewDue,
                        CandidateOrder.Review,
                        randomSource)].SourceIndex;
                }

                int activeCount = activeEligible.Count + activeWaiting.Count;
                int masteredCount = reviewDue.Count + reviewWaiting.Count;
                bool mostlyMastered = masteredCount >= activeCount * (ReviewCadence - 1);
                if (reviewSlot && mostlyMastered && reviewWaiting.Count > 0)
                {
                    return candidates[Pick(
                        candidates,
                        reviewWaiting,
                        CandidateOrder.Review,
                        randomSource)].SourceIndex;
                }

                List<int> activePool = activeEligible.Count > 0 ? activeEligible : activeWaiting;
                return candidates[Pick(
                    candidates,
                    activePool,
                    CandidateOrder.Active,
                    randomSource)].SourceIndex;
            }

            if (reviewDue.Count > 0)
            {
                return candidates[Pick(
                    candidates,
                    reviewDue,
                    CandidateOrder.Review,
                    randomSource)].SourceIndex;
            }

            if (reviewWaiting.Count > 0)
            {
                return candidates[Pick(
                    candidates,
                    reviewWaiting,
                    CandidateOrder.Review,
                    randomSource)].SourceIndex;
            }

            return candidates[0].SourceIndex;
        }

        private static int Pick(
            IReadOnlyList<ReviewSelectionCandidate> candidates,
            IReadOnlyList<int> pool,
            CandidateOrder order,
            IReviewRandom random)
        {
            List<int> best = new List<int>();
            for (int i = 0; i < pool.Count; i++)
            {
                int candidateIndex = pool[i];
                if (best.Count == 0)
                {
                    best.Add(candidateIndex);
                    continue;
                }

                int comparison = Compare(
                    candidates[candidateIndex].State,
                    candidates[best[0]].State,
                    order);
                if (comparison < 0)
                {
                    best.Clear();
                    best.Add(candidateIndex);
                }
                else if (comparison == 0)
                {
                    best.Add(candidateIndex);
                }
            }

            int selectedTie = best.Count <= 1 ? 0 : random.Range(0, best.Count);
            if (selectedTie < 0 || selectedTie >= best.Count)
            {
                selectedTie = 0;
            }

            return best[selectedTie];
        }

        private static int Compare(ReviewScheduleState left, ReviewScheduleState right, CandidateOrder order)
        {
            if (order == CandidateOrder.Progress)
            {
                int seenComparison = left.LastSeenUtcTicks.CompareTo(right.LastSeenUtcTicks);
                if (seenComparison != 0)
                {
                    return seenComparison;
                }

                return left.CorrectCount.CompareTo(right.CorrectCount);
            }

            int dueComparison = left.NextReviewUtcTicks.CompareTo(right.NextReviewUtcTicks);
            if (dueComparison != 0)
            {
                return dueComparison;
            }

            if (order == CandidateOrder.Active)
            {
                int correctComparison = left.CorrectCount.CompareTo(right.CorrectCount);
                if (correctComparison != 0)
                {
                    return correctComparison;
                }
            }
            else
            {
                int reviewedComparison = left.LastReviewedUtcTicks.CompareTo(right.LastReviewedUtcTicks);
                if (reviewedComparison != 0)
                {
                    return reviewedComparison;
                }
            }

            return left.LastSeenUtcTicks.CompareTo(right.LastSeenUtcTicks);
        }

        private static ReviewScheduleState Copy(
            ReviewScheduleState state,
            long? lastSeenUtcTicks = null)
        {
            return new ReviewScheduleState(
                state.Key,
                state.Kind,
                state.CorrectCount,
                state.IsMastered,
                lastSeenUtcTicks ?? state.LastSeenUtcTicks,
                state.LastReviewedUtcTicks,
                state.NextReviewUtcTicks,
                state.IntervalMinutes,
                state.LapseCount);
        }

        private static int NextMasteredInterval(int currentInterval)
        {
            for (int i = 0; i < MasteredIntervalsMinutes.Length; i++)
            {
                if (MasteredIntervalsMinutes[i] > currentInterval)
                {
                    return MasteredIntervalsMinutes[i];
                }
            }

            return MasteredIntervalsMinutes[MasteredIntervalsMinutes.Length - 1];
        }

        private static int PositiveModulo(int value, int divisor)
        {
            int remainder = value % divisor;
            return remainder < 0 ? remainder + divisor : remainder;
        }

        private static DateTime NormalizeUtc(DateTime value)
        {
            if (value.Kind == DateTimeKind.Utc)
            {
                return value;
            }

            return value.Kind == DateTimeKind.Local
                ? value.ToUniversalTime()
                : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        private enum CandidateOrder
        {
            Progress,
            Active,
            Review
        }

        private sealed class FirstReviewRandom : IReviewRandom
        {
            public int Range(int minInclusive, int maxExclusive)
            {
                return minInclusive;
            }
        }
    }
}
