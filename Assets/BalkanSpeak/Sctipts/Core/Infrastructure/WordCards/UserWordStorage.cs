using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace BalkanSpeak.WordCards
{
    public sealed class UserWordStorage
    {
        private readonly string filePath;

        public UserWordStorage(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                this.filePath = Path.Combine(Application.persistentDataPath, "wordcards_user_words.json");
                return;
            }

            this.filePath = filePath;
        }

        public string FilePath => filePath;

        public List<WordRecord> Load()
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    return new List<WordRecord>();
                }

                string json = File.ReadAllText(filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new List<WordRecord>();
                }

                WordFileData fileData = JsonUtility.FromJson<WordFileData>(json);
                return SeedWordConfigLoader.Normalize(fileData == null ? null : fileData.words, WordSource.User);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[WordCards] Failed to load user words from '{filePath}'. {exception.Message}");
                return new List<WordRecord>();
            }
        }

        public bool Save(IReadOnlyList<WordRecord> words)
        {
            try
            {
                string directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                WordFileData fileData = new WordFileData();
                if (words != null)
                {
                    for (int i = 0; i < words.Count; i++)
                    {
                        WordRecord word = words[i];
                        if (word == null || !word.IsValid())
                        {
                            continue;
                        }

                        fileData.words.Add(new WordRecord(word.Id, word.Serbian, word.Russian, WordSource.User));
                    }
                }

                string json = JsonUtility.ToJson(fileData, true);
                File.WriteAllText(filePath, json, new UTF8Encoding(false));
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[WordCards] Failed to save user words to '{filePath}'. {exception.Message}");
                return false;
            }
        }
    }
}
