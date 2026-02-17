using System.Collections.Generic;
using UnityEngine;

namespace BalkanSpeak.WordCards
{
    [CreateAssetMenu(
        fileName = "seed_words",
        menuName = "BalkanSpeak/WordCards/Seed Config")]
    public sealed class WordSeedConfig : ScriptableObject
    {
        [SerializeField] private List<WordRecord> words = new List<WordRecord>();

        public IList<WordRecord> Words => words;
    }
}
