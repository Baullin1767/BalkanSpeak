using System.Collections.Generic;
using UnityEngine;

namespace BalkanSpeak.Quiz
{
    [CreateAssetMenu(
        fileName = "questions",
        menuName = "BalkanSpeak/Quiz/Question Config")]
    public sealed class QuizQuestionConfig : ScriptableObject
    {
        [SerializeField] private List<QuizQuestionRecord> questions = new List<QuizQuestionRecord>();

        public IList<QuizQuestionRecord> Questions => questions;
    }
}
