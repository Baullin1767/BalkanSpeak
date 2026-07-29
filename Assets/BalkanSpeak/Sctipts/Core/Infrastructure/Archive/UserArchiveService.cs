using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace BalkanSpeak.Archive
{
    public readonly struct ReviewSelectionItem
    {
        public ReviewSelectionItem(
            string key,
            ReviewItemKind kind,
            string primaryText,
            string secondaryText,
            bool progressPending)
        {
            Key = key ?? string.Empty;
            Kind = kind;
            PrimaryText = primaryText ?? string.Empty;
            SecondaryText = secondaryText ?? string.Empty;
            ProgressPending = progressPending;
        }

        public string Key { get; }
        public ReviewItemKind Kind { get; }
        public string PrimaryText { get; }
        public string SecondaryText { get; }
        public bool ProgressPending { get; }
    }

    public static class UserArchiveService
    {
        private const string ArchiveFileName = "balkanspeak_archive.json";

        private static readonly string ArchiveFilePath = Path.Combine(
            Application.persistentDataPath,
            ArchiveFileName);
        private static ReviewProgressStore store;
        private static readonly IReviewRandom Random = new UnityReviewRandom();

        public static int SelectNextIndex(
            IReadOnlyList<ReviewSelectionItem> items,
            string streamKey,
            string excludedKey = "")
        {
            if (items == null || items.Count == 0)
            {
                return -1;
            }

            ReviewProgressStore progressStore = Store;
            List<ReviewSelectionCandidate> candidates = new List<ReviewSelectionCandidate>(items.Count);
            bool canExclude = items.Count > 1 && !string.IsNullOrWhiteSpace(excludedKey);
            for (int i = 0; i < items.Count; i++)
            {
                ReviewSelectionItem item = items[i];
                if (string.IsNullOrWhiteSpace(item.Key)
                    || (canExclude && string.Equals(item.Key, excludedKey, StringComparison.Ordinal)))
                {
                    continue;
                }

                ReviewScheduleState state = progressStore.GetState(item, true, false);
                candidates.Add(new ReviewSelectionCandidate(i, item.ProgressPending, state));
            }

            if (candidates.Count == 0 && canExclude)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    ReviewSelectionItem item = items[i];
                    if (string.IsNullOrWhiteSpace(item.Key))
                    {
                        continue;
                    }

                    ReviewScheduleState state = progressStore.GetState(item, true, false);
                    candidates.Add(new ReviewSelectionCandidate(i, item.ProgressPending, state));
                }
            }

            int ordinal = progressStore.AdvanceSelectionOrdinal(streamKey);
            int selectedIndex = ReviewSchedulingPolicy.SelectNext(
                candidates,
                progressStore.UtcNow,
                ordinal,
                Random);
            if (selectedIndex >= 0 && selectedIndex < items.Count)
            {
                progressStore.RegisterSeen(items[selectedIndex]);
            }

            return selectedIndex;
        }

        public static ArchiveUpdateResult RegisterCorrectWord(
            string progressKey,
            string serbian,
            string russian)
        {
            return Store.RegisterCorrect(new ReviewSelectionItem(
                progressKey,
                ReviewItemKind.Word,
                serbian,
                russian,
                false));
        }

        public static ArchiveUpdateResult RegisterCorrectSentence(
            string progressKey,
            string serbianSentence,
            string russianSentence = "")
        {
            return Store.RegisterCorrect(new ReviewSelectionItem(
                progressKey,
                ReviewItemKind.Sentence,
                serbianSentence,
                russianSentence,
                false));
        }

        public static ArchiveUpdateResult RegisterIncorrectWord(
            string progressKey,
            string serbian,
            string russian)
        {
            return Store.RegisterIncorrect(new ReviewSelectionItem(
                progressKey,
                ReviewItemKind.Word,
                serbian,
                russian,
                false));
        }

        public static ArchiveUpdateResult RegisterIncorrectSentence(
            string progressKey,
            string serbianSentence,
            string russianSentence = "")
        {
            return Store.RegisterIncorrect(new ReviewSelectionItem(
                progressKey,
                ReviewItemKind.Sentence,
                serbianSentence,
                russianSentence,
                false));
        }

        public static bool AddWordToArchive(
            string progressKey,
            string serbian,
            string russian)
        {
            if (string.IsNullOrWhiteSpace(progressKey)
                || string.IsNullOrWhiteSpace(serbian)
                || string.IsNullOrWhiteSpace(russian))
            {
                return false;
            }

            ReviewSelectionItem item = new ReviewSelectionItem(
                progressKey,
                ReviewItemKind.Word,
                serbian,
                russian,
                false);
            ReviewScheduleState before = Store.GetState(item, true);
            Store.MarkMastered(item);
            return before != null && !before.IsMastered;
        }

        public static bool AddWordToArchive(string serbian, string russian)
        {
            string fallbackId = ReviewItemKey.StableContentId("word", serbian, russian);
            return AddWordToArchive(ReviewItemKey.WordCards(fallbackId), serbian, russian);
        }

        public static bool IsMastered(
            string progressKey,
            ReviewItemKind kind,
            string primaryText,
            string secondaryText = "")
        {
            ReviewScheduleState state = Store.GetState(
                new ReviewSelectionItem(
                    progressKey,
                    kind,
                    primaryText,
                    secondaryText,
                    false),
                false);
            return state != null && state.IsMastered;
        }

        public static bool IsWordArchived(string serbian, string russian)
        {
            return Store.ContainsMasteredContent(ReviewItemKind.Word, serbian, russian);
        }

        public static bool IsSentenceArchived(string serbianSentence, string russianSentence = "")
        {
            return Store.ContainsMasteredContent(
                ReviewItemKind.Sentence,
                serbianSentence,
                russianSentence);
        }

        public static bool IsSerbianWordArchived(string serbian)
        {
            return Store.ContainsMasteredPrimary(ReviewItemKind.Word, serbian);
        }

        private static ReviewProgressStore Store
        {
            get
            {
                store ??= new ReviewProgressStore(ArchiveFilePath, new SystemReviewClock());
                return store;
            }
        }
    }

    public sealed class ReviewProgressStore
    {
        public const int CurrentVersion = 2;

        private readonly string filePath;
        private readonly IReviewClock clock;
        private ArchiveFileData data;

        public ReviewProgressStore(string filePath, IReviewClock clock)
        {
            this.filePath = filePath ?? string.Empty;
            this.clock = clock ?? new SystemReviewClock();
            data = Load();
        }

        public int FormatVersion => data.version;
        public int LegacyArchivedWordCount => data.archivedWords.Count;
        public int LegacyArchivedSentenceCount => data.archivedSentences.Count;
        public DateTime UtcNow => NormalizeUtc(clock.UtcNow);

        public ReviewScheduleState GetState(
            ReviewSelectionItem item,
            bool createIfMissing,
            bool persistChanges = true)
        {
            if (string.IsNullOrWhiteSpace(item.Key))
            {
                return null;
            }

            ReviewProgressRecord record = FindRecord(item.Key);
            bool changed = false;
            if (record == null && createIfMissing)
            {
                record = new ReviewProgressRecord(item.Key, item.Kind);
                data.items.Add(record);
                changed = true;
            }

            if (record == null)
            {
                return null;
            }

            changed |= ReconcileContent(record, item);
            changed |= ClaimMatchingLegacyArchive(record, item);
            if (changed && persistChanges)
            {
                Save();
            }

            return record.ToState();
        }

        public int AdvanceSelectionOrdinal(string streamKey)
        {
            string normalizedKey = string.IsNullOrWhiteSpace(streamKey)
                ? "default"
                : streamKey.Trim();
            ReviewStreamRecord stream = FindStream(normalizedKey);
            if (stream == null)
            {
                stream = new ReviewStreamRecord(normalizedKey);
                data.streams.Add(stream);
            }

            int current = Math.Max(0, stream.selectionCount);
            stream.selectionCount = current == int.MaxValue ? 0 : current + 1;
            return current;
        }

        public void RegisterSeen(ReviewSelectionItem item)
        {
            ReviewProgressRecord record = ResolveRecord(item);
            if (record == null)
            {
                return;
            }

            record.Apply(ReviewSchedulingPolicy.RegisterSeen(record.ToState(), UtcNow));
            Save();
        }

        public ArchiveUpdateResult RegisterCorrect(ReviewSelectionItem item)
        {
            ReviewProgressRecord record = ResolveRecord(item);
            if (record == null)
            {
                return ArchiveUpdateResult.InvalidInput();
            }

            bool wasMastered = record.mastered;
            ReviewScheduleState next = ReviewSchedulingPolicy.RegisterCorrect(record.ToState(), UtcNow);
            record.Apply(next);
            ClaimMatchingLegacyArchive(record, item);
            Save();
            return new ArchiveUpdateResult(
                next.CorrectCount,
                !wasMastered && next.IsMastered,
                next.IsMastered,
                next.NextReviewUtcTicks);
        }

        public ArchiveUpdateResult RegisterIncorrect(ReviewSelectionItem item)
        {
            ReviewProgressRecord record = ResolveRecord(item);
            if (record == null)
            {
                return ArchiveUpdateResult.InvalidInput();
            }

            ReviewScheduleState next = ReviewSchedulingPolicy.RegisterIncorrect(record.ToState(), UtcNow);
            record.Apply(next);
            Save();
            return new ArchiveUpdateResult(
                next.CorrectCount,
                false,
                false,
                next.NextReviewUtcTicks);
        }

        public void MarkMastered(ReviewSelectionItem item)
        {
            ReviewProgressRecord record = ResolveRecord(item);
            if (record == null)
            {
                return;
            }

            record.Apply(ReviewSchedulingPolicy.MarkMastered(record.ToState(), UtcNow));
            ClaimOrCreateLegacyArchive(record, item);
            Save();
        }

        public bool ContainsMasteredContent(
            ReviewItemKind kind,
            string primaryText,
            string secondaryText)
        {
            string primary = Normalize(primaryText);
            string secondary = Normalize(secondaryText);
            if (string.IsNullOrWhiteSpace(primary))
            {
                return false;
            }

            for (int i = 0; i < data.items.Count; i++)
            {
                ReviewProgressRecord item = data.items[i];
                if (item != null
                    && item.mastered
                    && item.kind == kind
                    && ContentEquals(item.primaryText, primary)
                    && ContentEquals(item.secondaryText, secondary))
                {
                    return true;
                }
            }

            return kind == ReviewItemKind.Word
                ? FindLegacyWord(primary, secondary) != null
                : FindLegacySentence(primary, secondary) != null;
        }

        public bool ContainsMasteredPrimary(ReviewItemKind kind, string primaryText)
        {
            string primary = Normalize(primaryText);
            if (string.IsNullOrWhiteSpace(primary))
            {
                return false;
            }

            for (int i = 0; i < data.items.Count; i++)
            {
                ReviewProgressRecord item = data.items[i];
                if (item != null
                    && item.mastered
                    && item.kind == kind
                    && ContentEquals(item.primaryText, primary))
                {
                    return true;
                }
            }

            if (kind != ReviewItemKind.Word)
            {
                return false;
            }

            for (int i = 0; i < data.archivedWords.Count; i++)
            {
                ArchivedWord item = data.archivedWords[i];
                if (item != null && ContentEquals(item.serbian, primary))
                {
                    return true;
                }
            }

            return false;
        }

        private ReviewProgressRecord ResolveRecord(ReviewSelectionItem item)
        {
            if (string.IsNullOrWhiteSpace(item.Key)
                || string.IsNullOrWhiteSpace(Normalize(item.PrimaryText))
                || (item.Kind == ReviewItemKind.Word
                    && string.IsNullOrWhiteSpace(Normalize(item.SecondaryText))))
            {
                return null;
            }

            GetState(item, true);
            return FindRecord(item.Key);
        }

        private bool ReconcileContent(ReviewProgressRecord record, ReviewSelectionItem item)
        {
            bool changed = false;
            string primary = Normalize(item.PrimaryText);
            string secondary = Normalize(item.SecondaryText);
            if (string.IsNullOrWhiteSpace(record.primaryText)
                && !string.IsNullOrWhiteSpace(primary))
            {
                record.primaryText = primary;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(record.secondaryText)
                && !string.IsNullOrWhiteSpace(secondary))
            {
                record.secondaryText = secondary;
                changed = true;
            }

            if (record.kind != item.Kind)
            {
                record.kind = item.Kind;
                changed = true;
            }

            return changed;
        }

        private bool ClaimMatchingLegacyArchive(
            ReviewProgressRecord record,
            ReviewSelectionItem item)
        {
            string primary = Normalize(item.PrimaryText);
            string secondary = Normalize(item.SecondaryText);
            if (string.IsNullOrWhiteSpace(primary))
            {
                return false;
            }

            LegacyArchiveItem legacy = item.Kind == ReviewItemKind.Word
                ? FindLegacyWord(primary, secondary)
                : FindLegacySentence(primary, secondary);
            if (legacy == null)
            {
                return false;
            }

            bool changed = false;
            if (string.IsNullOrWhiteSpace(legacy.claimedKey))
            {
                legacy.claimedKey = record.key;
                changed = true;
            }

            if (!string.Equals(legacy.claimedKey, record.key, StringComparison.Ordinal))
            {
                return changed;
            }

            if (!record.mastered)
            {
                record.correctCount = Math.Max(
                    ReviewSchedulingPolicy.MasteryCorrectAnswers,
                    record.correctCount);
                record.mastered = true;
                record.intervalMinutes = 1440;
                record.nextReviewUtcTicks = 0L;
                changed = true;
            }

            return changed;
        }

        private void ClaimOrCreateLegacyArchive(
            ReviewProgressRecord record,
            ReviewSelectionItem item)
        {
            string primary = Normalize(item.PrimaryText);
            string secondary = Normalize(item.SecondaryText);
            LegacyArchiveItem legacy = item.Kind == ReviewItemKind.Word
                ? FindLegacyWord(primary, secondary)
                : FindLegacySentence(primary, secondary);
            if (legacy == null)
            {
                if (item.Kind == ReviewItemKind.Word)
                {
                    data.archivedWords.Add(new ArchivedWord(primary, secondary, record.key));
                }
                else
                {
                    data.archivedSentences.Add(new ArchivedSentence(primary, secondary, record.key));
                }

                return;
            }

            if (string.IsNullOrWhiteSpace(legacy.claimedKey))
            {
                legacy.claimedKey = record.key;
            }
        }

        private LegacyArchiveItem FindLegacyWord(string serbian, string russian)
        {
            for (int i = 0; i < data.archivedWords.Count; i++)
            {
                ArchivedWord item = data.archivedWords[i];
                if (item != null
                    && ContentEquals(item.serbian, serbian)
                    && ContentEquals(item.russian, russian))
                {
                    return item;
                }
            }

            return null;
        }

        private LegacyArchiveItem FindLegacySentence(string serbian, string russian)
        {
            for (int i = 0; i < data.archivedSentences.Count; i++)
            {
                ArchivedSentence item = data.archivedSentences[i];
                if (item != null
                    && ContentEquals(item.serbian, serbian)
                    && ContentEquals(item.russian, russian))
                {
                    return item;
                }
            }

            return null;
        }

        private ReviewProgressRecord FindRecord(string key)
        {
            for (int i = 0; i < data.items.Count; i++)
            {
                ReviewProgressRecord record = data.items[i];
                if (record != null && string.Equals(record.key, key, StringComparison.Ordinal))
                {
                    return record;
                }
            }

            return null;
        }

        private ReviewStreamRecord FindStream(string key)
        {
            for (int i = 0; i < data.streams.Count; i++)
            {
                ReviewStreamRecord stream = data.streams[i];
                if (stream != null && string.Equals(stream.key, key, StringComparison.Ordinal))
                {
                    return stream;
                }
            }

            return null;
        }

        private ArchiveFileData Load()
        {
            ArchiveFileData loaded = TryLoadFile(filePath);
            if (loaded == null)
            {
                loaded = TryLoadFile(filePath + ".bak");
            }

            loaded ??= new ArchiveFileData();
            bool changed = ReconcileAndMigrate(loaded);
            data = loaded;
            if (changed)
            {
                Save();
            }

            return loaded;
        }

        private bool ReconcileAndMigrate(ArchiveFileData loaded)
        {
            bool changed = loaded.version != CurrentVersion;
            loaded.archivedWords ??= new List<ArchivedWord>();
            loaded.archivedSentences ??= new List<ArchivedSentence>();
            loaded.progress ??= new List<ArchiveProgressRecord>();
            loaded.items ??= new List<ReviewProgressRecord>();
            loaded.streams ??= new List<ReviewStreamRecord>();

            for (int i = 0; i < loaded.progress.Count; i++)
            {
                ArchiveProgressRecord legacy = loaded.progress[i];
                if (legacy == null || string.IsNullOrWhiteSpace(legacy.key))
                {
                    continue;
                }

                ReviewProgressRecord existing = FindRecordIn(loaded.items, legacy.key);
                if (existing != null)
                {
                    continue;
                }

                ReviewItemKind kind = legacy.key.StartsWith("compare:", StringComparison.Ordinal)
                    ? ReviewItemKind.Word
                    : ReviewItemKind.Sentence;
                ReviewProgressRecord migrated = new ReviewProgressRecord(legacy.key, kind)
                {
                    correctCount = Math.Max(0, legacy.correctCount),
                    mastered = legacy.correctCount >= ReviewSchedulingPolicy.MasteryCorrectAnswers,
                    intervalMinutes = legacy.correctCount >= ReviewSchedulingPolicy.MasteryCorrectAnswers
                        ? 1440
                        : 0,
                    nextReviewUtcTicks = 0L
                };
                loaded.items.Add(migrated);
                changed = true;
            }

            for (int i = loaded.items.Count - 1; i >= 0; i--)
            {
                ReviewProgressRecord item = loaded.items[i];
                if (item == null || string.IsNullOrWhiteSpace(item.key))
                {
                    loaded.items.RemoveAt(i);
                    changed = true;
                    continue;
                }

                item.correctCount = Math.Max(0, item.correctCount);
                item.intervalMinutes = Math.Max(0, item.intervalMinutes);
                item.lapseCount = Math.Max(0, item.lapseCount);
                if (item.correctCount >= ReviewSchedulingPolicy.MasteryCorrectAnswers
                    && loaded.version < CurrentVersion)
                {
                    item.mastered = true;
                }
            }

            loaded.version = CurrentVersion;
            return changed;
        }

        private static ReviewProgressRecord FindRecordIn(
            IReadOnlyList<ReviewProgressRecord> records,
            string key)
        {
            for (int i = 0; i < records.Count; i++)
            {
                ReviewProgressRecord record = records[i];
                if (record != null && string.Equals(record.key, key, StringComparison.Ordinal))
                {
                    return record;
                }
            }

            return null;
        }

        private static ArchiveFileData TryLoadFile(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    return null;
                }

                string json = File.ReadAllText(path);
                return string.IsNullOrWhiteSpace(json)
                    ? null
                    : JsonUtility.FromJson<ArchiveFileData>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Archive] Failed to load archive data from '{path}'. {exception.Message}");
                return null;
            }
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            string temporaryPath = filePath + ".tmp";
            string backupPath = filePath + ".bak";
            try
            {
                string directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
                if (File.Exists(filePath))
                {
                    File.Replace(temporaryPath, filePath, backupPath, true);
                }
                else
                {
                    File.Move(temporaryPath, filePath);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Archive] Failed to save archive data to '{filePath}'. {exception.Message}");
                try
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
                catch
                {
                    // Preserve the original persistence error as the actionable diagnostic.
                }
            }
        }

        private static bool ContentEquals(string left, string right)
        {
            return string.Equals(
                Normalize(left),
                Normalize(right),
                StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string value)
        {
            return (value ?? string.Empty).Trim();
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

        [Serializable]
        private sealed class ArchiveFileData
        {
            public int version;
            public List<ArchivedWord> archivedWords = new List<ArchivedWord>();
            public List<ArchivedSentence> archivedSentences = new List<ArchivedSentence>();
            public List<ArchiveProgressRecord> progress = new List<ArchiveProgressRecord>();
            public List<ReviewProgressRecord> items = new List<ReviewProgressRecord>();
            public List<ReviewStreamRecord> streams = new List<ReviewStreamRecord>();
        }

        [Serializable]
        private abstract class LegacyArchiveItem
        {
            public string claimedKey;
        }

        [Serializable]
        private sealed class ArchivedWord : LegacyArchiveItem
        {
            public string serbian;
            public string russian;

            public ArchivedWord(string serbian, string russian, string claimedKey)
            {
                this.serbian = serbian;
                this.russian = russian;
                this.claimedKey = claimedKey;
            }
        }

        [Serializable]
        private sealed class ArchivedSentence : LegacyArchiveItem
        {
            public string serbian;
            public string russian;

            public ArchivedSentence(string serbian, string russian, string claimedKey)
            {
                this.serbian = serbian;
                this.russian = russian;
                this.claimedKey = claimedKey;
            }
        }

        [Serializable]
        private sealed class ArchiveProgressRecord
        {
            public string key;
            public int correctCount;
        }

        [Serializable]
        private sealed class ReviewProgressRecord
        {
            public string key;
            public ReviewItemKind kind;
            public string primaryText;
            public string secondaryText;
            public int correctCount;
            public bool mastered;
            public long lastSeenUtcTicks;
            public long lastReviewedUtcTicks;
            public long nextReviewUtcTicks;
            public int intervalMinutes;
            public int lapseCount;

            public ReviewProgressRecord(string key, ReviewItemKind kind)
            {
                this.key = key ?? string.Empty;
                this.kind = kind;
                primaryText = string.Empty;
                secondaryText = string.Empty;
            }

            public ReviewScheduleState ToState()
            {
                return new ReviewScheduleState(
                    key,
                    kind,
                    correctCount,
                    mastered,
                    lastSeenUtcTicks,
                    lastReviewedUtcTicks,
                    nextReviewUtcTicks,
                    intervalMinutes,
                    lapseCount);
            }

            public void Apply(ReviewScheduleState state)
            {
                if (state == null)
                {
                    return;
                }

                correctCount = state.CorrectCount;
                mastered = state.IsMastered;
                lastSeenUtcTicks = state.LastSeenUtcTicks;
                lastReviewedUtcTicks = state.LastReviewedUtcTicks;
                nextReviewUtcTicks = state.NextReviewUtcTicks;
                intervalMinutes = state.IntervalMinutes;
                lapseCount = state.LapseCount;
            }
        }

        [Serializable]
        private sealed class ReviewStreamRecord
        {
            public string key;
            public int selectionCount;

            public ReviewStreamRecord(string key)
            {
                this.key = key ?? string.Empty;
            }
        }
    }

    public readonly struct ArchiveUpdateResult
    {
        public ArchiveUpdateResult(
            int correctCount,
            bool addedToArchive,
            bool alreadyArchived,
            long nextReviewUtcTicks)
        {
            CorrectCount = correctCount;
            AddedToArchive = addedToArchive;
            AlreadyArchived = alreadyArchived;
            NextReviewUtcTicks = nextReviewUtcTicks;
            IsValid = true;
        }

        public int CorrectCount { get; }
        public bool AddedToArchive { get; }
        public bool AlreadyArchived { get; }
        public bool IsMastered => AlreadyArchived;
        public long NextReviewUtcTicks { get; }
        public bool IsValid { get; }

        public static ArchiveUpdateResult InvalidInput()
        {
            return default;
        }
    }
}
