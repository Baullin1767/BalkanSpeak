using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace BalkanSpeak.Archive
{
    public static class UserArchiveService
    {
        private const int RequiredCorrectAnswers = 6;
        private const string ArchiveFileName = "balkanspeak_archive.json";

        private static readonly string archiveFilePath = Path.Combine(Application.persistentDataPath, ArchiveFileName);
        private static ArchiveFileData cache;
        private static bool loaded;

        public static ArchiveUpdateResult RegisterCorrectWord(string progressKey, string serbian, string russian)
        {
            EnsureLoaded();

            string normalizedSerbian = Normalize(serbian);
            string normalizedRussian = Normalize(russian);
            if (string.IsNullOrWhiteSpace(progressKey) || string.IsNullOrWhiteSpace(normalizedSerbian) || string.IsNullOrWhiteSpace(normalizedRussian))
            {
                return ArchiveUpdateResult.InvalidInput();
            }

            int correctCount = IncrementProgress(progressKey);
            bool addedToArchive = false;
            bool alreadyArchived = ContainsWord(normalizedSerbian, normalizedRussian);

            if (correctCount >= RequiredCorrectAnswers && !alreadyArchived)
            {
                cache.archivedWords.Add(new ArchivedWord(normalizedSerbian, normalizedRussian));
                addedToArchive = true;
                Save();
            }

            return new ArchiveUpdateResult(correctCount, addedToArchive, alreadyArchived || addedToArchive);
        }

        public static ArchiveUpdateResult RegisterCorrectSentence(string progressKey, string serbianSentence, string russianSentence = "")
        {
            EnsureLoaded();

            string normalizedSerbian = Normalize(serbianSentence);
            string normalizedRussian = Normalize(russianSentence);
            if (string.IsNullOrWhiteSpace(progressKey) || string.IsNullOrWhiteSpace(normalizedSerbian))
            {
                return ArchiveUpdateResult.InvalidInput();
            }

            int correctCount = IncrementProgress(progressKey);
            bool addedToArchive = false;
            bool alreadyArchived = ContainsSentence(normalizedSerbian, normalizedRussian);

            if (correctCount >= RequiredCorrectAnswers && !alreadyArchived)
            {
                cache.archivedSentences.Add(new ArchivedSentence(normalizedSerbian, normalizedRussian));
                addedToArchive = true;
                Save();
            }

            return new ArchiveUpdateResult(correctCount, addedToArchive, alreadyArchived || addedToArchive);
        }

        public static bool AddWordToArchive(string serbian, string russian)
        {
            EnsureLoaded();

            string normalizedSerbian = Normalize(serbian);
            string normalizedRussian = Normalize(russian);
            if (string.IsNullOrWhiteSpace(normalizedSerbian) || string.IsNullOrWhiteSpace(normalizedRussian))
            {
                return false;
            }

            if (ContainsWord(normalizedSerbian, normalizedRussian))
            {
                return false;
            }

            cache.archivedWords.Add(new ArchivedWord(normalizedSerbian, normalizedRussian));
            Save();
            return true;
        }

        public static bool IsWordArchived(string serbian, string russian)
        {
            EnsureLoaded();

            string normalizedSerbian = Normalize(serbian);
            string normalizedRussian = Normalize(russian);
            if (string.IsNullOrWhiteSpace(normalizedSerbian) || string.IsNullOrWhiteSpace(normalizedRussian))
            {
                return false;
            }

            return ContainsWord(normalizedSerbian, normalizedRussian);
        }

        public static bool IsSentenceArchived(string serbianSentence, string russianSentence = "")
        {
            EnsureLoaded();

            string normalizedSerbian = Normalize(serbianSentence);
            if (string.IsNullOrWhiteSpace(normalizedSerbian))
            {
                return false;
            }

            string normalizedRussian = Normalize(russianSentence);
            return ContainsSentence(normalizedSerbian, normalizedRussian);
        }

        public static bool IsSerbianWordArchived(string serbian)
        {
            EnsureLoaded();

            string normalizedSerbian = Normalize(serbian);
            if (string.IsNullOrWhiteSpace(normalizedSerbian))
            {
                return false;
            }

            for (int i = 0; i < cache.archivedWords.Count; i++)
            {
                ArchivedWord item = cache.archivedWords[i];
                if (item == null)
                {
                    continue;
                }

                if (string.Equals(item.serbian, normalizedSerbian, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static int IncrementProgress(string progressKey)
        {
            ArchiveProgressRecord record = FindProgressRecord(progressKey);
            if (record == null)
            {
                record = new ArchiveProgressRecord(progressKey, 0);
                cache.progress.Add(record);
            }

            record.correctCount++;
            Save();
            return record.correctCount;
        }

        private static ArchiveProgressRecord FindProgressRecord(string progressKey)
        {
            for (int i = 0; i < cache.progress.Count; i++)
            {
                ArchiveProgressRecord item = cache.progress[i];
                if (item != null && string.Equals(item.key, progressKey, StringComparison.Ordinal))
                {
                    return item;
                }
            }

            return null;
        }

        private static bool ContainsWord(string serbian, string russian)
        {
            for (int i = 0; i < cache.archivedWords.Count; i++)
            {
                ArchivedWord item = cache.archivedWords[i];
                if (item == null)
                {
                    continue;
                }

                if (string.Equals(item.serbian, serbian, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(item.russian, russian, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsSentence(string serbian, string russian)
        {
            for (int i = 0; i < cache.archivedSentences.Count; i++)
            {
                ArchivedSentence item = cache.archivedSentences[i];
                if (item == null)
                {
                    continue;
                }

                if (string.Equals(item.serbian, serbian, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(item.russian, russian, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string Normalize(string value)
        {
            return (value ?? string.Empty).Trim();
        }

        private static void EnsureLoaded()
        {
            if (loaded)
            {
                return;
            }

            loaded = true;
            cache = new ArchiveFileData();

            try
            {
                if (!File.Exists(archiveFilePath))
                {
                    return;
                }

                string json = File.ReadAllText(archiveFilePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return;
                }

                ArchiveFileData fromDisk = JsonUtility.FromJson<ArchiveFileData>(json);
                if (fromDisk == null)
                {
                    return;
                }

                cache = fromDisk;
                if (cache.archivedWords == null)
                {
                    cache.archivedWords = new List<ArchivedWord>();
                }

                if (cache.archivedSentences == null)
                {
                    cache.archivedSentences = new List<ArchivedSentence>();
                }

                if (cache.progress == null)
                {
                    cache.progress = new List<ArchiveProgressRecord>();
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Archive] Failed to load archive data from '{archiveFilePath}'. {exception.Message}");
                cache = new ArchiveFileData();
            }
        }

        private static void Save()
        {
            try
            {
                string directory = Path.GetDirectoryName(archiveFilePath);
                if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(cache, true);
                File.WriteAllText(archiveFilePath, json, new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Archive] Failed to save archive data to '{archiveFilePath}'. {exception.Message}");
            }
        }

        [Serializable]
        private sealed class ArchiveFileData
        {
            public List<ArchivedWord> archivedWords = new List<ArchivedWord>();
            public List<ArchivedSentence> archivedSentences = new List<ArchivedSentence>();
            public List<ArchiveProgressRecord> progress = new List<ArchiveProgressRecord>();
        }

        [Serializable]
        private sealed class ArchivedWord
        {
            public string serbian;
            public string russian;

            public ArchivedWord(string serbian, string russian)
            {
                this.serbian = serbian;
                this.russian = russian;
            }
        }

        [Serializable]
        private sealed class ArchivedSentence
        {
            public string serbian;
            public string russian;

            public ArchivedSentence(string serbian, string russian)
            {
                this.serbian = serbian;
                this.russian = russian;
            }
        }

        [Serializable]
        private sealed class ArchiveProgressRecord
        {
            public string key;
            public int correctCount;

            public ArchiveProgressRecord(string key, int correctCount)
            {
                this.key = key;
                this.correctCount = correctCount;
            }
        }
    }

    public readonly struct ArchiveUpdateResult
    {
        public ArchiveUpdateResult(int correctCount, bool addedToArchive, bool alreadyArchived)
        {
            CorrectCount = correctCount;
            AddedToArchive = addedToArchive;
            AlreadyArchived = alreadyArchived;
            IsValid = true;
        }

        public int CorrectCount { get; }
        public bool AddedToArchive { get; }
        public bool AlreadyArchived { get; }
        public bool IsValid { get; }

        public static ArchiveUpdateResult InvalidInput()
        {
            return default;
        }
    }
}
