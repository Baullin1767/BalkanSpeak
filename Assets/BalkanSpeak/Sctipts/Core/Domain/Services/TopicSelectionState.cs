using System.Collections.Generic;
using BalkanSpeak.Topics;

namespace BalkanSpeak.Topics
{
    public static class TopicSelectionState
    {
        private static readonly List<TopicEntry> selectedTopics = new List<TopicEntry>();

        public static IReadOnlyList<TopicEntry> SelectedTopics => selectedTopics;

        public static bool HasSelection => selectedTopics.Count > 0;

        public static void SetSelection(IEnumerable<TopicEntry> topics)
        {
            selectedTopics.Clear();
            if (topics == null)
            {
                return;
            }

            HashSet<string> selectedIds = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (TopicEntry requestedTopic in topics)
            {
                if (requestedTopic == null
                    || !TopicProgressService.TryGetTopic(requestedTopic.Id, out TopicEntry canonicalTopic)
                    || !TopicProgressService.IsUnlocked(canonicalTopic)
                    || !selectedIds.Add(canonicalTopic.Id))
                {
                    continue;
                }

                selectedTopics.Add(canonicalTopic);
            }
        }

        public static void Clear()
        {
            selectedTopics.Clear();
        }
    }
}
