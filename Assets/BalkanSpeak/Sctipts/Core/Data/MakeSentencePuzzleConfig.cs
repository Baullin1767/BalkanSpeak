using System.Collections.Generic;
using UnityEngine;

namespace BalkanSpeak.MakeSentence
{
    [CreateAssetMenu(
        fileName = "puzzles",
        menuName = "BalkanSpeak/Make Sentence/Puzzle Config")]
    public sealed class MakeSentencePuzzleConfig : ScriptableObject
    {
        [SerializeField] private List<MakeSentencePuzzleRecord> puzzles = new List<MakeSentencePuzzleRecord>();

        public IList<MakeSentencePuzzleRecord> Puzzles => puzzles;
    }
}
