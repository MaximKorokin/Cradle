using Assets._Game.Scripts.Infrastructure.Game;
using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Infrastructure.Game
{
    public sealed class EventBusCoreTests
    {
        private EventBusCore _bus;
        private List<string> _calls;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBusCore();
            _calls = new List<string>();
        }

        [Test]
        public void Publish_NoSubscribers_DoesNothing()
        {
            Assert.DoesNotThrow(() => _bus.Publish(new TestEvent(1)));
        }

        [Test]
        public void Publish_Subscriber_ReceivesEventValue()
        {
            var received = 0;
            _bus.Subscribe<TestEvent>(e => received = e.Value);

            _bus.Publish(new TestEvent(7));

            Assert.AreEqual(7, received);
        }

        [Test]
        public void Publish_OtherEventType_IsNotDelivered()
        {
            _bus.Subscribe<OtherEvent>(_ => _calls.Add("other"));

            _bus.Publish(new TestEvent(1));

            CollectionAssert.IsEmpty(_calls);
        }

        [Test]
        public void Publish_DifferentPriorities_CallsHigherPriorityFirst()
        {
            _bus.Subscribe<TestEvent>(_ => _calls.Add("low"), -5);
            _bus.Subscribe<TestEvent>(_ => _calls.Add("high"), 10);
            _bus.Subscribe<TestEvent>(_ => _calls.Add("default"));

            _bus.Publish(new TestEvent(1));

            CollectionAssert.AreEqual(new[] { "high", "default", "low" }, _calls);
        }

        [Test]
        public void Publish_SamePriority_CallsInSubscriptionOrder()
        {
            for (int i = 0; i < 40; i++)
            {
                var index = i;
                _bus.Subscribe<TestEvent>(_ => _calls.Add(index.ToString()), 1);
            }

            _bus.Publish(new TestEvent(1));

            for (int i = 0; i < 40; i++)
            {
                Assert.AreEqual(i.ToString(), _calls[i]);
            }
        }

        [Test]
        public void Dispose_Subscription_StopsDeliveryAndIsIdempotent()
        {
            var subscription = _bus.Subscribe<TestEvent>(_ => _calls.Add("a"));

            subscription.Dispose();
            subscription.Dispose();
            _bus.Publish(new TestEvent(1));

            CollectionAssert.IsEmpty(_calls);
        }

        [Test]
        public void Dispose_OneOfTwoIdenticalHandlers_KeepsTheOther()
        {
            Action<TestEvent> handler = _ => _calls.Add("a");
            var first = _bus.Subscribe(handler);
            _bus.Subscribe(handler);

            first.Dispose();
            _bus.Publish(new TestEvent(1));

            Assert.AreEqual(1, _calls.Count);
        }

        [Test]
        public void Unsubscribe_Handler_RemovesOnlyOneSubscription()
        {
            Action<TestEvent> handler = _ => _calls.Add("a");
            _bus.Subscribe(handler);
            _bus.Subscribe(handler);

            _bus.Unsubscribe(handler);
            _bus.Publish(new TestEvent(1));

            Assert.AreEqual(1, _calls.Count);
        }

        [Test]
        public void Unsubscribe_UnknownHandler_DoesNothing()
        {
            _bus.Subscribe<TestEvent>(_ => _calls.Add("a"));

            Assert.DoesNotThrow(() => _bus.Unsubscribe<TestEvent>(_ => { }));
            Assert.DoesNotThrow(() => _bus.Unsubscribe<OtherEvent>(_ => { }));
            _bus.Publish(new TestEvent(1));

            Assert.AreEqual(1, _calls.Count);
        }

        [Test]
        public void Subscribe_NullHandler_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _bus.Subscribe<TestEvent>(null));
        }

        [Test]
        public void SubscribeOnce_PublishedTwice_CalledOnce()
        {
            _bus.SubscribeOnce<TestEvent>(_ => _calls.Add("once"));

            _bus.Publish(new TestEvent(1));
            _bus.Publish(new TestEvent(2));

            CollectionAssert.AreEqual(new[] { "once" }, _calls);
        }

        [Test]
        public void SubscribeOnce_HandlerThrows_StillUnsubscribes()
        {
            var calls = 0;
            _bus.SubscribeOnce<TestEvent>(_ =>
            {
                calls++;
                throw new InvalidOperationException();
            });

            Assert.Throws<InvalidOperationException>(() => _bus.Publish(new TestEvent(1)));
            _bus.Publish(new TestEvent(2));

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void SubscribeOnce_DisposedBeforePublish_IsNotCalled()
        {
            var subscription = _bus.SubscribeOnce<TestEvent>(_ => _calls.Add("once"));

            subscription.Dispose();
            _bus.Publish(new TestEvent(1));

            CollectionAssert.IsEmpty(_calls);
        }

        [Test]
        public void Publish_HandlerSubscribesAnother_NewHandlerWaitsForNextPublish()
        {
            var subscribed = false;
            _bus.Subscribe<TestEvent>(_ =>
            {
                _calls.Add("first");
                if (!subscribed)
                {
                    subscribed = true;
                    _bus.Subscribe<TestEvent>(_ => _calls.Add("second"));
                }
            });

            _bus.Publish(new TestEvent(1));
            _bus.Publish(new TestEvent(2));

            CollectionAssert.AreEqual(new[] { "first", "first", "second" }, _calls);
        }

        [Test]
        public void Publish_HandlerUnsubscribesItself_OthersStillCalled()
        {
            IDisposable subscription = null;
            subscription = _bus.Subscribe<TestEvent>(_ =>
            {
                _calls.Add("self");
                subscription.Dispose();
            }, 1);
            _bus.Subscribe<TestEvent>(_ => _calls.Add("other"));

            _bus.Publish(new TestEvent(1));
            _bus.Publish(new TestEvent(2));

            CollectionAssert.AreEqual(new[] { "self", "other", "other" }, _calls);
        }

        [Test]
        public void Clear_RemovesAllHandlersAndOldSubscriptionDisposeIsSafe()
        {
            var subscription = _bus.Subscribe<TestEvent>(_ => _calls.Add("old"));

            _bus.Clear();
            _bus.Subscribe<TestEvent>(_ => _calls.Add("new"));
            subscription.Dispose();
            _bus.Publish(new TestEvent(1));

            CollectionAssert.AreEqual(new[] { "new" }, _calls);
        }

        private readonly struct TestEvent
        {
            public readonly int Value;

            public TestEvent(int value)
            {
                Value = value;
            }
        }

        private readonly struct OtherEvent
        {
        }
    }
}
