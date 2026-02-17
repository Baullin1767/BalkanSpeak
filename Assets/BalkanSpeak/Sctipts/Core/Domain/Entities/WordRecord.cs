using System;
using UnityEngine;

namespace BalkanSpeak.WordCards
{
    [Serializable]
    public sealed class WordRecord
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string serbian = string.Empty;
        [SerializeField] private string russian = string.Empty;
        [SerializeField] private WordSource source = WordSource.Seed;

        public string Id => id;
        public string Serbian => serbian;
        public string Russian => russian;
        public WordSource Source => source;

        public WordRecord()
        {
        }

        public WordRecord(string id, string serbian, string russian, WordSource source)
        {
            this.id = id ?? string.Empty;
            this.serbian = serbian ?? string.Empty;
            this.russian = russian ?? string.Empty;
            this.source = source;
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(serbian) && !string.IsNullOrWhiteSpace(russian);
        }
    }
}
