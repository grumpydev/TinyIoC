using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TinyIoC.Tests
{
    [TestClass]
    public class SafeDictionaryTests
    {
        [TestMethod]
        public void TryGetValue_ExistingKey_ReturnsTrueAndValue()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, int>();
            dictionary["one"] = 1;

            // Act
            var found = dictionary.TryGetValue("one", out var value);

            // Assert
            Assert.IsTrue(found);
            Assert.AreEqual(1, value);
        }

        [TestMethod]
        public void TryGetValue_MissingKey_ReturnsFalseAndDefault()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, int>();

            // Act
            var found = dictionary.TryGetValue("missing", out var value);

            // Assert
            Assert.IsFalse(found);
            Assert.AreEqual(0, value);
        }

        [TestMethod]
        public void ContainsKey_ExistingAndMissingKeys_ReportsOnlyExisting()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, int>();
            dictionary["one"] = 1;

            // Act
            var containsExisting = dictionary.ContainsKey("one");
            var containsMissing = dictionary.ContainsKey("missing");

            // Assert
            Assert.IsTrue(containsExisting);
            Assert.IsFalse(containsMissing);
        }

        [TestMethod]
        public void Indexer_ExistingKey_ReplacesValue()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, int>();
            dictionary["one"] = 1;

            // Act
            dictionary["one"] = 2;

            // Assert
            dictionary.TryGetValue("one", out var value);
            Assert.AreEqual(2, value);
            Assert.AreEqual(1, dictionary.Keys.Count());
        }

        [TestMethod]
        public void Indexer_ExistingDisposableValue_DisposesOnlyTheReplacedValue()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, DisposableItem>();
            var replaced = new DisposableItem();
            var replacement = new DisposableItem();
            dictionary["item"] = replaced;

            // Act
            dictionary["item"] = replacement;

            // Assert
            Assert.AreEqual(1, replaced.DisposeCount);
            Assert.AreEqual(0, replacement.DisposeCount);
        }

        [TestMethod]
        public void Remove_ExistingKey_ReturnsTrueAndRemovesItem()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, int>();
            dictionary["one"] = 1;

            // Act
            var removed = dictionary.Remove("one");

            // Assert
            Assert.IsTrue(removed);
            Assert.IsFalse(dictionary.ContainsKey("one"));
        }

        [TestMethod]
        public void Remove_MissingKey_ReturnsFalse()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, int>();

            // Act
            var removed = dictionary.Remove("missing");

            // Assert
            Assert.IsFalse(removed);
        }

        [TestMethod]
        public void Clear_PopulatedDictionary_RemovesAllItems()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, int>();
            dictionary["one"] = 1;
            dictionary["two"] = 2;

            // Act
            dictionary.Clear();

            // Assert
            Assert.AreEqual(0, dictionary.Keys.Count());
        }

        [TestMethod]
        public void Keys_ItemAddedWhileEnumerating_EnumeratesSnapshot()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, int>();
            dictionary["one"] = 1;
            var enumerated = new List<string>();

            // Act
            foreach (var key in dictionary.Keys)
            {
                enumerated.Add(key);
                dictionary["two"] = 2;
            }

            // Assert
            CollectionAssert.AreEqual(new[] { "one" }, enumerated);
        }

        [TestMethod]
        public void Dispose_MixedValues_DisposesEachDisposableValueOnce()
        {
            // Arrange
            var dictionary = new SafeDictionary<string, object>();
            var first = new DisposableItem();
            var second = new DisposableItem();
            dictionary["first"] = first;
            dictionary["second"] = second;
            dictionary["not disposable"] = new object();

            // Act
            dictionary.Dispose();

            // Assert
            Assert.AreEqual(1, first.DisposeCount);
            Assert.AreEqual(1, second.DisposeCount);
        }

        private class DisposableItem : IDisposable
        {
            public int DisposeCount { get; private set; }

            public void Dispose()
            {
                DisposeCount++;
            }
        }
    }
}
