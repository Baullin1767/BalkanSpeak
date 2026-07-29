using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace BalkanSpeak.Topics
{
    public enum TopicActivity
    {
        WordCards = 0,
        Quiz = 1,
        MakeSentence = 2,
        CompareTranslation = 3
    }

    public readonly struct TopicActivityUpdateResult
    {
        public TopicActivityUpdateResult(
            bool accepted,
            bool addedUniqueItem,
            int uniqueCount,
            int requiredCount,
            bool topicCompleted,
            string unlockedTopicId)
        {
            Accepted = accepted;
            AddedUniqueItem = addedUniqueItem;
            UniqueCount = uniqueCount;
            RequiredCount = requiredCount;
            TopicCompleted = topicCompleted;
            UnlockedTopicId = unlockedTopicId ?? string.Empty;
        }

        public bool Accepted { get; }
        public bool AddedUniqueItem { get; }
        public int UniqueCount { get; }
        public int RequiredCount { get; }
        public bool TopicCompleted { get; }
        public string UnlockedTopicId { get; }
        public bool UnlockedNextTopic => !string.IsNullOrWhiteSpace(UnlockedTopicId);

        public static TopicActivityUpdateResult Rejected()
        {
            return default;
        }
    }

    public sealed class TopicProgressTracker
    {
        private const int CurrentVersion = 1;

        private readonly List<TopicEntry> topics = new List<TopicEntry>();
        private readonly string filePath;
        private TopicProgressFileData data;

        public TopicProgressTracker(IEnumerable<TopicEntry> sourceTopics, string filePath)
        {
            this.filePath = filePath ?? string.Empty;
            if (sourceTopics != null)
            {
                HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (TopicEntry topic in sourceTopics)
                {
                    if (topic == null || string.IsNullOrWhiteSpace(topic.Id) || !seenIds.Add(topic.Id))
                    {
                        continue;
                    }

                    topics.Add(topic);
                }
            }

            data = Load();
            ReconcileDefaults();
        }

        public bool IsUnlocked(string topicId)
        {
            TopicEntry topic = FindTopic(topicId);
            if (topic == null)
            {
                return false;
            }

            return topic.UnlockMode == TopicUnlockMode.AlwaysUnlocked
                   || data.unlockedTopicIds.Contains(topic.Id);
        }

        public bool IsCompleted(string topicId)
        {
            return FindTopic(topicId) != null && data.completedTopicIds.Contains(topicId);
        }

        public bool HasRecordedItem(string topicId, TopicActivity activity, string itemId)
        {
            TopicActivityProgressRecord record = FindActivityRecord(topicId, activity);
            return record != null
                   && !string.IsNullOrWhiteSpace(itemId)
                   && record.uniqueItemIds.Contains(itemId);
        }

        public int GetRecordedCount(string topicId, TopicActivity activity)
        {
            TopicActivityProgressRecord record = FindActivityRecord(topicId, activity);
            return record == null ? 0 : record.uniqueItemIds.Count;
        }

        public TopicActivityUpdateResult RecordActivity(
            string topicId,
            TopicActivity activity,
            string itemId,
            int requiredUniqueItems)
        {
            TopicEntry topic = FindTopic(topicId);
            if (topic == null
                || topic.UnlockMode != TopicUnlockMode.Sequential
                || !IsUnlocked(topic.Id)
                || string.IsNullOrWhiteSpace(itemId)
                || requiredUniqueItems <= 0)
            {
                return TopicActivityUpdateResult.Rejected();
            }

            TopicActivityProgressRecord record = FindActivityRecord(topic.Id, activity);
            if (record == null)
            {
                record = new TopicActivityProgressRecord(topic.Id, activity);
                data.activities.Add(record);
            }

            bool addedUniqueItem = false;
            if (!record.uniqueItemIds.Contains(itemId))
            {
                record.uniqueItemIds.Add(itemId);
                addedUniqueItem = true;
            }

            bool completedNow = false;
            string unlockedTopicId = string.Empty;
            if (record.uniqueItemIds.Count >= requiredUniqueItems
                && !data.completedTopicIds.Contains(topic.Id))
            {
                data.completedTopicIds.Add(topic.Id);
                completedNow = true;

                TopicEntry nextTopic = FindNextSequentialTopic(topic);
                if (nextTopic != null && !data.unlockedTopicIds.Contains(nextTopic.Id))
                {
                    data.unlockedTopicIds.Add(nextTopic.Id);
                    unlockedTopicId = nextTopic.Id;
                }
            }

            if (addedUniqueItem || completedNow)
            {
                Save();
            }

            return new TopicActivityUpdateResult(
                true,
                addedUniqueItem,
                record.uniqueItemIds.Count,
                requiredUniqueItems,
                completedNow,
                unlockedTopicId);
        }

        private TopicEntry FindTopic(string topicId)
        {
            if (string.IsNullOrWhiteSpace(topicId))
            {
                return null;
            }

            for (int i = 0; i < topics.Count; i++)
            {
                if (string.Equals(topics[i].Id, topicId, StringComparison.Ordinal))
                {
                    return topics[i];
                }
            }

            return null;
        }

        private TopicEntry FindNextSequentialTopic(TopicEntry current)
        {
            TopicEntry next = null;
            for (int i = 0; i < topics.Count; i++)
            {
                TopicEntry candidate = topics[i];
                if (candidate.Category != current.Category
                    || candidate.UnlockMode != TopicUnlockMode.Sequential
                    || candidate.Order <= current.Order)
                {
                    continue;
                }

                if (next == null || candidate.Order < next.Order)
                {
                    next = candidate;
                }
            }

            return next;
        }

        private TopicActivityProgressRecord FindActivityRecord(string topicId, TopicActivity activity)
        {
            for (int i = 0; i < data.activities.Count; i++)
            {
                TopicActivityProgressRecord record = data.activities[i];
                if (record != null
                    && record.activity == activity
                    && string.Equals(record.topicId, topicId, StringComparison.Ordinal))
                {
                    return record;
                }
            }

            return null;
        }

        private void ReconcileDefaults()
        {
            bool changed = false;
            for (int i = 0; i < topics.Count; i++)
            {
                TopicEntry topic = topics[i];
                if (topic.UnlockMode == TopicUnlockMode.AlwaysUnlocked
                    && !data.unlockedTopicIds.Contains(topic.Id))
                {
                    data.unlockedTopicIds.Add(topic.Id);
                    changed = true;
                }
            }

            foreach (TopicCategory category in Enum.GetValues(typeof(TopicCategory)))
            {
                TopicEntry first = null;
                for (int i = 0; i < topics.Count; i++)
                {
                    TopicEntry candidate = topics[i];
                    if (candidate.Category != category || candidate.UnlockMode != TopicUnlockMode.Sequential)
                    {
                        continue;
                    }

                    if (first == null || candidate.Order < first.Order)
                    {
                        first = candidate;
                    }
                }

                if (first != null && !data.unlockedTopicIds.Contains(first.Id))
                {
                    data.unlockedTopicIds.Add(first.Id);
                    changed = true;
                }
            }

            if (changed)
            {
                Save();
            }
        }

        private TopicProgressFileData Load()
        {
            TopicProgressFileData loaded = TryLoadFile(filePath);
            if (loaded == null)
            {
                loaded = TryLoadFile(filePath + ".bak");
            }

            if (loaded == null)
            {
                loaded = new TopicProgressFileData();
            }

            loaded.version = CurrentVersion;
            loaded.unlockedTopicIds ??= new List<string>();
            loaded.completedTopicIds ??= new List<string>();
            loaded.activities ??= new List<TopicActivityProgressRecord>();
            RemoveInvalidAndDuplicateValues(loaded.unlockedTopicIds);
            RemoveInvalidAndDuplicateValues(loaded.completedTopicIds);

            for (int i = loaded.activities.Count - 1; i >= 0; i--)
            {
                TopicActivityProgressRecord record = loaded.activities[i];
                if (record == null || string.IsNullOrWhiteSpace(record.topicId))
                {
                    loaded.activities.RemoveAt(i);
                    continue;
                }

                record.uniqueItemIds ??= new List<string>();
                RemoveInvalidAndDuplicateValues(record.uniqueItemIds);
            }

            return loaded;
        }

        private static TopicProgressFileData TryLoadFile(string path)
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
                    : JsonUtility.FromJson<TopicProgressFileData>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[TopicProgress] Failed to load '{path}'. {exception.Message}");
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
                Debug.LogWarning($"[TopicProgress] Failed to save '{filePath}'. {exception.Message}");
                try
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
                catch
                {
                    // Keep the original persistence error as the actionable diagnostic.
                }
            }
        }

        private static void RemoveInvalidAndDuplicateValues(List<string> values)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = values.Count - 1; i >= 0; i--)
            {
                string value = values[i];
                if (string.IsNullOrWhiteSpace(value) || !seen.Add(value))
                {
                    values.RemoveAt(i);
                }
            }
        }

        [Serializable]
        private sealed class TopicProgressFileData
        {
            public int version = CurrentVersion;
            public List<string> unlockedTopicIds = new List<string>();
            public List<string> completedTopicIds = new List<string>();
            public List<TopicActivityProgressRecord> activities = new List<TopicActivityProgressRecord>();
        }

        [Serializable]
        private sealed class TopicActivityProgressRecord
        {
            public string topicId;
            public TopicActivity activity;
            public List<string> uniqueItemIds = new List<string>();

            public TopicActivityProgressRecord(string topicId, TopicActivity activity)
            {
                this.topicId = topicId;
                this.activity = activity;
            }
        }
    }
}
