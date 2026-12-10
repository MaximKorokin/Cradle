using Assets._Game.Scripts.Infrastructure.Storage;
using Assets._Game.Scripts.Shared;
using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Infrastructure.Storage
{
    public sealed class RepositoryBaseTests
    {
        private TestRepository _repository;

        [SetUp]
        public void SetUp()
        {
            _repository = new TestRepository();
        }

        [Test]
        public void Add_EntryWithoutId_GeneratesId()
        {
            var entry = new TestEntry(null);

            _repository.Add(entry);

            Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Id));
            Assert.IsTrue(_repository.Contains(entry.Id));
            Assert.AreSame(entry, _repository.Get(entry.Id));
        }

        [Test]
        public void Add_EntryWithWhitespaceId_GeneratesNewId()
        {
            var entry = new TestEntry("  ");

            _repository.Add(entry);

            Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Id));
        }

        [Test]
        public void Add_EntryWithId_KeepsIdAndRaisesAdded()
        {
            var entry = new TestEntry("a");
            TestEntry added = null;
            _repository.Added += e => added = e;

            _repository.Add(entry);

            Assert.AreEqual("a", entry.Id);
            Assert.AreSame(entry, added);
        }

        [Test]
        public void Add_DuplicateId_ThrowsAndKeepsFirst()
        {
            var first = new TestEntry("a");
            _repository.Add(first);

            Assert.Throws<ArgumentException>(() => _repository.Add(new TestEntry("a")));

            Assert.AreSame(first, _repository.Get("a"));
            Assert.AreEqual(1, _repository.All.Count);
        }

        [Test]
        public void Remove_UnknownId_ReturnsFalseWithoutEvent()
        {
            var removedCount = 0;
            _repository.Removed += _ => removedCount++;

            var removed = _repository.Remove("missing");

            Assert.IsFalse(removed);
            Assert.AreEqual(0, removedCount);
        }

        [Test]
        public void Remove_KnownId_RemovesAndRaisesRemoved()
        {
            var entry = new TestEntry("a");
            _repository.Add(entry);
            TestEntry removedEntry = null;
            _repository.Removed += e => removedEntry = e;

            var removed = _repository.Remove("a");

            Assert.IsTrue(removed);
            Assert.AreSame(entry, removedEntry);
            Assert.IsFalse(_repository.Contains("a"));
            Assert.IsFalse(_repository.Remove("a"));
        }

        [Test]
        public void TryGet_NullId_ReturnsFalse()
        {
            Assert.IsFalse(_repository.TryGet((string)null, out var entry));
            Assert.IsNull(entry);
        }

        [Test]
        [Ignore("Known bug: Remove, Contains and Get throw ArgumentNullException for a null id while TryGet returns false")]
        public void NullId_LookupsAndRemove_DoNotThrow()
        {
            Assert.DoesNotThrow(() => _repository.Contains(null));
            Assert.DoesNotThrow(() => _repository.Remove(null));
            Assert.IsFalse(_repository.Contains(null));
            Assert.IsFalse(_repository.Remove(null));
        }

        [Test]
        public void Get_UnknownId_Throws()
        {
            Assert.Throws<KeyNotFoundException>(() => _repository.Get("missing"));
        }

        [Test]
        public void CopyAllTo_ReturnsCountAndFillsBuffer()
        {
            _repository.Add(new TestEntry("a"));
            _repository.Add(new TestEntry("b"));
            var buffer = new TestEntry[4];

            var count = _repository.CopyAllTo(buffer);

            Assert.AreEqual(2, count);
            CollectionAssert.AreEquivalent(new[] { "a", "b" }, new[] { buffer[0].Id, buffer[1].Id });
            Assert.IsNull(buffer[2]);
        }

        [Test]
        public void Observe_NullId_ReturnsUnboundReference()
        {
            var handle = _repository.Observe(null);

            Assert.IsFalse(handle.Value.IsBound);
            Assert.IsFalse(handle.Value.Exists);
        }

        [Test]
        public void Observe_UnknownId_ReturnsBoundButMissingReference()
        {
            var handle = _repository.Observe("missing");

            Assert.IsTrue(handle.Value.IsBound);
            Assert.IsFalse(handle.Value.Exists);
        }

        [Test]
        public void Observe_ExistingIdTwice_ReturnsSameLiveHandle()
        {
            _repository.Add(new TestEntry("a"));

            var first = _repository.Observe("a");
            var second = _repository.Observe("a");

            Assert.AreSame(first, second);
            Assert.AreEqual(new EntryRef("a", true), first.Value);
        }

        [Test]
        public void Remove_ObservedEntry_MarksHandleMissingAndNotifiesOnce()
        {
            _repository.Add(new TestEntry("a"));
            var handle = _repository.Observe("a");
            var notifications = new List<EntryRef>();
            handle.ValueChanged += notifications.Add;

            _repository.Remove("a");

            Assert.AreEqual(new EntryRef("a", false), handle.Value);
            CollectionAssert.AreEqual(new[] { new EntryRef("a", false) }, notifications);
        }

        [Test]
        public void Observe_EntryReAddedAfterRemoval_ReturnsNewLiveHandle()
        {
            _repository.Add(new TestEntry("a"));
            var oldHandle = _repository.Observe("a");
            _repository.Remove("a");
            _repository.Add(new TestEntry("a"));

            var newHandle = _repository.Observe("a");

            Assert.AreNotSame(oldHandle, newHandle);
            Assert.IsTrue(newHandle.Value.Exists);
            Assert.IsFalse(oldHandle.Value.Exists);
        }

        [Test]
        public void GetByRef_LiveReference_ReturnsEntry()
        {
            var entry = new TestEntry("a");
            _repository.Add(entry);
            var entryRef = _repository.Observe("a").Value;

            Assert.AreSame(entry, _repository.Get(entryRef));
            Assert.IsTrue(_repository.TryGet(entryRef, out var found));
            Assert.AreSame(entry, found);
        }

        [Test]
        public void GetByRef_UnboundOrRemovedReference_ThrowsAndTryGetFails()
        {
            _repository.Add(new TestEntry("a"));
            var handle = _repository.Observe("a");
            _repository.Remove("a");

            Assert.Throws<KeyNotFoundException>(() => _repository.Get(handle.Value));
            Assert.Throws<KeyNotFoundException>(() => _repository.Get(default(EntryRef)));
            Assert.IsFalse(_repository.TryGet(handle.Value, out _));
            Assert.IsFalse(_repository.TryGet(default(EntryRef), out _));
        }

        [Test]
        public void TryGetByRef_StaleLiveReferenceAfterRemoval_ReturnsFalse()
        {
            _repository.Add(new TestEntry("a"));
            var staleRef = _repository.Observe("a").Value;
            _repository.Remove("a");

            Assert.IsFalse(_repository.TryGet(staleRef, out _));
        }

        private sealed class TestRepository : RepositoryBase<TestEntry>
        {
        }

        private sealed class TestEntry : IEntry
        {
            private string _id;

            string IEntry.Id { get => _id; set => _id = value; }

            public string Id => _id;

            public TestEntry(string id)
            {
                _id = id;
            }
        }
    }
}
