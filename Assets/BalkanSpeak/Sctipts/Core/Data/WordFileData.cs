using System;
using System.Collections.Generic;

namespace BalkanSpeak.WordCards
{
    [Serializable]
    public sealed class WordFileData
    {
        public List<WordRecord> words = new List<WordRecord>();
    }
}
