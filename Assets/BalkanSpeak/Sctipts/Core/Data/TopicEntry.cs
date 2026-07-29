using System;
using UnityEngine;

namespace BalkanSpeak.Topics
{
    public enum TopicCategory
    {
        Everyday = 0,
        Podology = 1
    }

    public enum TopicUnlockMode
    {
        AlwaysUnlocked = 0,
        Sequential = 1
    }

    [Serializable]
    public sealed class TopicEntry
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string nameRussian = string.Empty;
        [SerializeField] private string resourceFolder = string.Empty;
        [SerializeField] private TopicCategory category = TopicCategory.Everyday;
        [SerializeField] private int order;
        [SerializeField] private TopicUnlockMode unlockMode = TopicUnlockMode.AlwaysUnlocked;

        public string Id => id;
        public string NameRussian => nameRussian;
        public string ResourceFolder => resourceFolder;
        public TopicCategory Category => category;
        public int Order => order;
        public TopicUnlockMode UnlockMode => unlockMode;
        public string CategoryNameRussian => GetCategoryNameRussian(category);

        public TopicEntry()
        {
        }

        public TopicEntry(string id, string nameRussian, string resourceFolder)
            : this(id, nameRussian, resourceFolder, TopicCategory.Everyday, 0, TopicUnlockMode.AlwaysUnlocked)
        {
        }

        public TopicEntry(
            string id,
            string nameRussian,
            string resourceFolder,
            TopicCategory category,
            int order,
            TopicUnlockMode unlockMode)
        {
            this.id = id ?? string.Empty;
            this.nameRussian = nameRussian ?? string.Empty;
            this.resourceFolder = resourceFolder ?? string.Empty;
            this.category = category;
            this.order = order;
            this.unlockMode = unlockMode;
        }

        public static string GetCategoryNameRussian(TopicCategory value)
        {
            return value == TopicCategory.Podology
                ? "\u041F\u043E\u0434\u043E\u043B\u043E\u0433\u0438\u0447\u0435\u0441\u043A\u0430\u044F \u043B\u0435\u043A\u0441\u0438\u043A\u0430"
                : "\u041F\u043E\u0432\u0441\u0435\u0434\u043D\u0435\u0432\u043D\u0430\u044F \u043B\u0435\u043A\u0441\u0438\u043A\u0430";
        }
    }
}
