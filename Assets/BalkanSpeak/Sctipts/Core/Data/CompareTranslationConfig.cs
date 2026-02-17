using System.Collections.Generic;
using UnityEngine;

namespace BalkanSpeak.CompareTranslation
{
    [CreateAssetMenu(
        fileName = "pairs",
        menuName = "BalkanSpeak/Compare Translation/Pairs Config")]
    public sealed class CompareTranslationConfig : ScriptableObject
    {
        [SerializeField] private List<CompareTranslationPairRecord> pairs = new List<CompareTranslationPairRecord>();

        public IList<CompareTranslationPairRecord> Pairs => pairs;
    }
}
