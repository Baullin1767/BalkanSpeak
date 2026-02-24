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
    }
}
