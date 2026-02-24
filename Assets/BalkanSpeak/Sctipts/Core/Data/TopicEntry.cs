using System;
using UnityEngine;

namespace BalkanSpeak.Topics
{
    [Serializable]
    public sealed class TopicEntry
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string nameRussian = string.Empty;
        [SerializeField] private string resourceFolder = string.Empty;

        public string Id => id;
        public string NameRussian => nameRussian;
        public string ResourceFolder => resourceFolder;

        public TopicEntry()
        {
        }

        public TopicEntry(string id, string nameRussian, string resourceFolder)
        {
            this.id = id ?? string.Empty;
            this.nameRussian = nameRussian ?? string.Empty;
            this.resourceFolder = resourceFolder ?? string.Empty;
        }
    }
}
