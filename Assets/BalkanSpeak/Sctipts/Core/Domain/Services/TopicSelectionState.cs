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
            if (topics != null)
            {
                selectedTopics.AddRange(topics);
            }
        }

        public static void Clear()
        {
            selectedTopics.Clear();
        }
    }
}
