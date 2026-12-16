using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Shared.Extensions;
using NUnit.Framework;
using System;

namespace Assets._Game.Tests.EditMode.Shared
{
    public sealed class GlobalEventBusExtensionsTests
    {
        private GlobalEventBus _bus;

        [SetUp]
        public void SetUp()
        {
            _bus = new GlobalEventBus();
        }

        [Test]
        public void PublishAndWaitAsync_AnsweredInsidePublish_ReturnsCompletedTask()
        {
            _bus.Subscribe<DoubleRequest>(request => request.OnAnswered(request.Value * 2));

            var answer = _bus.PublishAndWaitAsync<DoubleRequest, int>(onAnswered => new DoubleRequest(21, onAnswered));

            Assert.IsTrue(answer.IsCompleted);
            Assert.AreEqual(42, answer.Result);
        }

        [Test]
        public void PublishAndWaitAsync_AnsweredLater_CompletesWhenAnswered()
        {
            DoubleRequest heldRequest = default;
            _bus.Subscribe<DoubleRequest>(request => heldRequest = request);

            var answer = _bus.PublishAndWaitAsync<DoubleRequest, int>(onAnswered => new DoubleRequest(21, onAnswered));
            var completedBeforeAnswer = answer.IsCompleted;
            heldRequest.OnAnswered(heldRequest.Value * 2);

            Assert.IsFalse(completedBeforeAnswer);
            Assert.IsTrue(answer.IsCompleted);
            Assert.AreEqual(42, answer.Result);
        }

        [Test]
        public void PublishAndWaitAsync_AnsweredTwice_KeepsFirstAnswer()
        {
            _bus.Subscribe<DoubleRequest>(request =>
            {
                request.OnAnswered(request.Value * 2);
                request.OnAnswered(0);
            });

            var answer = _bus.PublishAndWaitAsync<DoubleRequest, int>(onAnswered => new DoubleRequest(21, onAnswered));

            Assert.AreEqual(42, answer.Result);
        }

        private readonly struct DoubleRequest : IGlobalEvent
        {
            public readonly int Value;
            public readonly Action<int> OnAnswered;

            public DoubleRequest(int value, Action<int> onAnswered)
            {
                Value = value;
                OnAnswered = onAnswered;
            }
        }
    }
}
