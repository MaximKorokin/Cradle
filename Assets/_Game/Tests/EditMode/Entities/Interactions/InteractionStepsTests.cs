using Assets._Game.Scripts.Entities.Interactions;
using Assets._Game.Scripts.Entities.Interactions.Steps;
using NUnit.Framework;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Entities.Interactions
{
    public sealed class InteractionStepsTests
    {
        private readonly InteractionContext _context = new(null, null, null);

        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _log = new List<string>();
        }

        [Test]
        public void SequenceTick_EmptySequence_Completes()
        {
            var sequence = new SequenceStep();
            sequence.Start(_context);

            var status = sequence.Tick(_context, 0.1f);

            Assert.AreEqual(StepStatus.Completed, status);
        }

        [Test]
        public void SequenceTick_FirstStepRunning_DoesNotStartSecond()
        {
            var sequence = new SequenceStep(Step("a", StepStatus.Running), Step("b", StepStatus.Completed));
            sequence.Start(_context);

            var status = sequence.Tick(_context, 0.1f);

            Assert.AreEqual(StepStatus.Running, status);
            CollectionAssert.AreEqual(new[] { "a.Start", "a.Tick" }, _log);
        }

        [Test]
        public void SequenceTick_StepsCompleteInOneTick_RunsAllInOrderAndCleansUpEach()
        {
            var sequence = new SequenceStep(Step("a", StepStatus.Completed), Step("b", StepStatus.Completed));
            sequence.Start(_context);

            var status = sequence.Tick(_context, 0.1f);

            Assert.AreEqual(StepStatus.Completed, status);
            CollectionAssert.AreEqual(new[] { "a.Start", "a.Tick", "a.Cancel", "b.Start", "b.Tick", "b.Cancel" }, _log);
        }

        [Test]
        public void SequenceTick_StepFails_FailsWithoutStartingNext()
        {
            var sequence = new SequenceStep(Step("a", StepStatus.Failed), Step("b", StepStatus.Completed));
            sequence.Start(_context);

            var status = sequence.Tick(_context, 0.1f);

            Assert.AreEqual(StepStatus.Failed, status);
            CollectionAssert.DoesNotContain(_log, "b.Start");
        }

        [Test]
        public void SequenceCancel_WhileRunning_CancelsOnlyCurrentStep()
        {
            var sequence = new SequenceStep(Step("a", StepStatus.Completed), Step("b", StepStatus.Running), Step("c", StepStatus.Completed));
            sequence.Start(_context);
            sequence.Tick(_context, 0.1f);
            _log.Clear();

            sequence.Cancel(_context);

            CollectionAssert.AreEqual(new[] { "b.Cancel" }, _log);
        }

        [Test]
        public void SequenceCancel_AfterCompletion_DoesNothing()
        {
            var sequence = new SequenceStep(Step("a", StepStatus.Completed));
            sequence.Start(_context);
            sequence.Tick(_context, 0.1f);
            _log.Clear();

            sequence.Cancel(_context);

            CollectionAssert.IsEmpty(_log);
        }

        [Test]
        public void SequenceStart_Restarted_RunsFromFirstStep()
        {
            var sequence = new SequenceStep(Step("a", StepStatus.Completed), Step("b", StepStatus.Completed));
            sequence.Start(_context);
            sequence.Tick(_context, 0.1f);
            _log.Clear();

            sequence.Start(_context);
            sequence.Tick(_context, 0.1f);

            Assert.AreEqual("a.Start", _log[0]);
            CollectionAssert.Contains(_log, "b.Tick");
        }

        [Test]
        public void SequenceTick_WaitsInOneLongTick_DoNotCompleteEarly()
        {
            var sequence = new SequenceStep(new WaitStep(1f), new WaitStep(1f));
            sequence.Start(_context);

            var afterLongTick = sequence.Tick(_context, 1.5f);
            var beforeSecondWaitEnds = sequence.Tick(_context, 0.75f);
            var afterSecondWaitEnds = sequence.Tick(_context, 0.25f);

            Assert.AreEqual(StepStatus.Running, afterLongTick);
            Assert.AreEqual(StepStatus.Running, beforeSecondWaitEnds);
            Assert.AreEqual(StepStatus.Completed, afterSecondWaitEnds);
        }

        [Test]
        public void ParallelTick_OneStepRunning_KeepsRunningAndSkipsFinishedSteps()
        {
            var parallel = new ParallelStep(Step("a", StepStatus.Completed), Step("b", StepStatus.Running, StepStatus.Completed));
            parallel.Start(_context);

            var first = parallel.Tick(_context, 0.1f);
            var second = parallel.Tick(_context, 0.1f);

            Assert.AreEqual(StepStatus.Running, first);
            Assert.AreEqual(StepStatus.Completed, second);
            Assert.AreEqual(1, _log.FindAll(entry => entry == "a.Tick").Count);
        }

        [Test]
        public void ParallelTick_OneStepFails_Fails()
        {
            var parallel = new ParallelStep(Step("a", StepStatus.Running), Step("b", StepStatus.Failed));
            parallel.Start(_context);

            var status = parallel.Tick(_context, 0.1f);

            Assert.AreEqual(StepStatus.Failed, status);
        }

        [Test]
        public void ParallelCancel_AfterPartialCompletion_CancelsOnlyUnfinishedSteps()
        {
            var parallel = new ParallelStep(Step("a", StepStatus.Completed), Step("b", StepStatus.Running));
            parallel.Start(_context);
            parallel.Tick(_context, 0.1f);
            _log.Clear();

            parallel.Cancel(_context);

            CollectionAssert.AreEqual(new[] { "b.Cancel" }, _log);
        }

        [Test]
        public void ParallelCancel_BeforeStart_CancelsNothing()
        {
            var parallel = new ParallelStep(Step("a", StepStatus.Running));

            parallel.Cancel(_context);

            CollectionAssert.IsEmpty(_log);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void WaitTick_NonPositiveDuration_CompletesImmediately(float seconds)
        {
            var wait = new WaitStep(seconds);
            wait.Start(_context);

            var status = wait.Tick(_context, 0f);

            Assert.AreEqual(StepStatus.Completed, status);
        }

        [Test]
        public void WaitTick_UntilDurationPasses_CompletesExactlyAtDuration()
        {
            var wait = new WaitStep(0.5f);
            wait.Start(_context);

            var beforeEnd = wait.Tick(_context, 0.25f);
            var atEnd = wait.Tick(_context, 0.25f);

            Assert.AreEqual(StepStatus.Running, beforeEnd);
            Assert.AreEqual(StepStatus.Completed, atEnd);
        }

        [Test]
        public void WaitStart_Restarted_ResetsTimer()
        {
            var wait = new WaitStep(0.5f);
            wait.Start(_context);
            wait.Tick(_context, 0.4f);

            wait.Start(_context);
            var status = wait.Tick(_context, 0.4f);

            Assert.AreEqual(StepStatus.Running, status);
        }

        [Test]
        public void InstanceTick_NotStarted_StartsRootOnce()
        {
            var instance = new InteractionInstance(Step("root", StepStatus.Running), _context);

            instance.Tick(0.1f);
            instance.Start();
            instance.Tick(0.1f);

            Assert.AreEqual(1, _log.FindAll(entry => entry == "root.Start").Count);
        }

        [TestCase(StepStatus.Running, false)]
        [TestCase(StepStatus.Completed, true)]
        [TestCase(StepStatus.Failed, true)]
        public void InstanceTick_RootStatus_ReportsFinished(StepStatus rootStatus, bool expectedFinished)
        {
            var instance = new InteractionInstance(Step("root", rootStatus), _context);

            var finished = instance.Tick(0.1f);

            Assert.AreEqual(expectedFinished, finished);
        }

        private RecordingStep Step(string name, params StepStatus[] statuses)
        {
            return new RecordingStep(name, _log, statuses);
        }
    }
}
