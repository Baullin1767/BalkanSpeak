using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BalkanSpeak.Topics
{
    public static class TopicProgressService
    {
        private const string RegistryResourcePath = "Topics/topic_registry";
        private const string ProgressFileName = "balkanspeak_topic_progress.json";
        private const int WordCardsRequirement = 6;
        private const int QuizRequirement = 4;
        private const int MakeSentenceRequirement = 4;
        private const int CompareTranslationRequirement = 4;

        private static TopicRegistry registry;
        private static TopicProgressTracker tracker;

        public static event Action ProgressChanged;

        public static bool TryGetTopic(string topicId, out TopicEntry topic)
        {
            EnsureInitialized();
            if (registry != null)
            {
                return registry.TryGetById(topicId, out topic);
            }

            topic = null;
            return false;
        }

        public static bool IsUnlocked(TopicEntry topic)
        {
            EnsureInitialized();
            return topic != null && tracker != null && tracker.IsUnlocked(topic.Id);
        }

        public static bool IsCompleted(TopicEntry topic)
        {
            EnsureInitialized();
            return topic != null && tracker != null && tracker.IsCompleted(topic.Id);
        }

        public static bool AreAllUnlocked(IEnumerable<TopicEntry> topics)
        {
            EnsureInitialized();
            if (topics == null || tracker == null)
            {
                return false;
            }

            bool any = false;
            foreach (TopicEntry topic in topics)
            {
                any = true;
                if (topic == null || !tracker.IsUnlocked(topic.Id))
                {
                    return false;
                }
            }

            return any;
        }

        public static bool IsSelectedActivityItemRecorded(TopicActivity activity, string itemId)
        {
            EnsureInitialized();
            if (tracker == null
                || !TopicContentLoader.TryResolveSelectedActivityItem(activity, itemId, out TopicEntry topic, out _))
            {
                return false;
            }

            return tracker.HasRecordedItem(topic.Id, activity, itemId);
        }

        public static TopicActivityUpdateResult RecordSelectedActivity(TopicActivity activity, string itemId)
        {
            EnsureInitialized();
            if (tracker == null
                || !TopicContentLoader.TryResolveSelectedActivityItem(activity, itemId, out TopicEntry topic, out int itemCount)
                || topic.UnlockMode != TopicUnlockMode.Sequential)
            {
                return TopicActivityUpdateResult.Rejected();
            }

            int requiredCount = Mathf.Min(GetRequirement(activity), itemCount);
            TopicActivityUpdateResult result = tracker.RecordActivity(topic.Id, activity, itemId, requiredCount);
            if (result.AddedUniqueItem || result.TopicCompleted)
            {
                ProgressChanged?.Invoke();
            }

            return result;
        }

        public static string FormatProgressFeedback(TopicActivityUpdateResult result)
        {
            if (!result.Accepted)
            {
                return string.Empty;
            }

            if (result.UnlockedNextTopic)
            {
                return $"\n\u0422\u0435\u043C\u0430 \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043D\u0430! \u041E\u0442\u043A\u0440\u044B\u0442 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u0434\u0435\u043D\u044C.";
            }

            if (result.TopicCompleted)
            {
                return "\n\u0422\u0435\u043C\u0430 \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043D\u0430!";
            }

            return $"\n\u041F\u0440\u043E\u0433\u0440\u0435\u0441\u0441 \u0442\u0435\u043C\u044B: {Mathf.Min(result.UniqueCount, result.RequiredCount)}/{result.RequiredCount}.";
        }

        public static int GetRequirement(TopicActivity activity)
        {
            switch (activity)
            {
                case TopicActivity.WordCards:
                    return WordCardsRequirement;
                case TopicActivity.Quiz:
                    return QuizRequirement;
                case TopicActivity.MakeSentence:
                    return MakeSentenceRequirement;
                case TopicActivity.CompareTranslation:
                    return CompareTranslationRequirement;
                default:
                    return int.MaxValue;
            }
        }

        private static void EnsureInitialized()
        {
            if (tracker != null)
            {
                return;
            }

            registry = Resources.Load<TopicRegistry>(RegistryResourcePath);
            if (registry == null)
            {
                Debug.LogError($"[TopicProgress] Registry not found at '{RegistryResourcePath}'.");
                return;
            }

            string path = Path.Combine(Application.persistentDataPath, ProgressFileName);
            tracker = new TopicProgressTracker(registry.Topics, path);
        }
    }
}
