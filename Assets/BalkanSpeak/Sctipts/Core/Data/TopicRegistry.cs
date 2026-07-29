using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalkanSpeak.Topics
{
    [CreateAssetMenu(
        fileName = "topic_registry",
        menuName = "BalkanSpeak/Topics/Topic Registry")]
    public sealed class TopicRegistry : ScriptableObject
    {
        [SerializeField] private List<TopicEntry> topics = new List<TopicEntry>();

        public IList<TopicEntry> Topics => topics;

        public bool TryGetById(string topicId, out TopicEntry topic)
        {
            topic = null;
            if (string.IsNullOrWhiteSpace(topicId))
            {
                return false;
            }

            for (int i = 0; i < topics.Count; i++)
            {
                TopicEntry candidate = topics[i];
                if (candidate != null && string.Equals(candidate.Id, topicId, StringComparison.Ordinal))
                {
                    topic = candidate;
                    return true;
                }
            }

            return false;
        }

        public List<TopicEntry> GetTopics(TopicCategory category)
        {
            List<TopicEntry> result = new List<TopicEntry>();
            for (int i = 0; i < topics.Count; i++)
            {
                TopicEntry topic = topics[i];
                if (topic != null && topic.Category == category)
                {
                    result.Add(topic);
                }
            }

            result.Sort((left, right) =>
            {
                int orderComparison = left.Order.CompareTo(right.Order);
                return orderComparison != 0
                    ? orderComparison
                    : string.Compare(left.Id, right.Id, StringComparison.Ordinal);
            });
            return result;
        }
    }
}
