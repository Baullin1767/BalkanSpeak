using System.Linq;
using BalkanSpeak.Topics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class TopicSelectionFlowTests
{
    private GameObject root;
    private EventSystem existingEventSystem;

    [SetUp]
    public void SetUp()
    {
        existingEventSystem = Object.FindFirstObjectByType<EventSystem>();
        root = new GameObject("TopicSelectionFlowTest");
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null)
        {
            Object.DestroyImmediate(root);
        }

        EventSystem currentEventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (existingEventSystem == null && currentEventSystem != null)
        {
            Object.DestroyImmediate(currentEventSystem.gameObject);
        }
    }

    [Test]
    public void InitialScreen_ShowsOnlyPodologyCategoryBeforeTopics()
    {
        TopicSelectionManager manager = root.AddComponent<TopicSelectionManager>();
        manager.InitializeModule();

        Assert.That(FindButton("TopicCategory_Everyday"), Is.Null);
        Assert.That(FindButton("TopicCategory_Podology"), Is.Not.Null);
        Assert.That(FindButtonsWithPrefix("TopicToggle_"), Is.Empty);
        Assert.That(FindButton("TopicConfirmButton").gameObject.activeSelf, Is.False);
        Assert.That(FindButton("BackToCategoriesButton").gameObject.activeSelf, Is.False);
    }

    [Test]
    public void PodologyCategoryClick_ShowsItsTopicsAndBackReturnsToSingleCategory()
    {
        TopicSelectionManager manager = root.AddComponent<TopicSelectionManager>();
        manager.InitializeModule();

        FindButton("TopicCategory_Podology").onClick.Invoke();

        Assert.That(FindButton("TopicCategory_Everyday"), Is.Null);
        Assert.That(FindButton("TopicCategory_Podology"), Is.Null);
        Assert.That(FindButtonsWithPrefix("TopicToggle_").Count(), Is.EqualTo(30));
        Assert.That(FindButton("TopicConfirmButton").gameObject.activeSelf, Is.True);
        Assert.That(FindButton("BackToCategoriesButton").gameObject.activeSelf, Is.True);

        FindButton("BackToCategoriesButton").onClick.Invoke();

        Assert.That(FindButton("TopicCategory_Everyday"), Is.Null);
        Assert.That(FindButton("TopicCategory_Podology"), Is.Not.Null);
        Assert.That(FindButtonsWithPrefix("TopicToggle_"), Is.Empty);
    }

    private Button FindButton(string objectName)
    {
        return root
            .GetComponentsInChildren<Button>(true)
            .FirstOrDefault(button => button.name == objectName);
    }

    private Button[] FindButtonsWithPrefix(string prefix)
    {
        return root
            .GetComponentsInChildren<Button>(true)
            .Where(button => button.name.StartsWith(prefix))
            .ToArray();
    }
}
