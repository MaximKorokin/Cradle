using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Interactions;
using Assets._Game.Scripts.Entities.Interactions.Action;
using Assets._Game.Scripts.Entities.Interactions.Steps;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Traits;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class ActionSystemTests
    {
        private static readonly EquipmentSlotKey UtilitySlot = new(EquipmentSlotType.Utility, 0);

        private ItemTestContext _items;
        private ActionDefinition _throwAction;
        private ActionSystem _system;
        private ActionModule _actions;
        private RestrictionStateModule _restrictions;
        private EquipmentModel _equipment;
        private ItemDefinition _bombs;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestContext();
            _throwAction = ScriptableObject.CreateInstance<ActionDefinition>();
            var specialActionTrait = new SpecialActionTrait();
            ItemTestContext.SetAutoProperty(specialActionTrait, nameof(SpecialActionTrait.Triggers), ItemTrigger.WhileEquipped);
            ItemTestContext.SetAutoProperty(specialActionTrait, nameof(SpecialActionTrait.Kind), SpecialActionKind.Attack);
            ItemTestContext.SetAutoProperty(specialActionTrait, nameof(SpecialActionTrait.Action), _throwAction);
            _bombs = _items.CreateItem("bombs", 10, ItemTestContext.CreateEquippableTrait(EquipmentSlotType.Utility), specialActionTrait);

            var entities = new EntityRepository();
            _system = new ActionSystem(new GlobalEventBus(), entities, null);

            var entity = new Entity(null);
            _actions = new ActionModule(new List<ActionInstance>(), new Dictionary<SpecialActionKind, ActionInstance>());
            _equipment = _items.CreateEquipmentModel(EquipmentSlotType.Utility);
            _restrictions = new RestrictionStateModule();
            entity.AddModule(_restrictions);
            entity.AddModule(_actions);
            entity.AddModule(new StatModule(new StatsController(new[] { (StatId.PhysicalActionDelay, 0f) }, new StatRegulator())));
            entity.AddModule(new IntentModule());
            entity.AddModule(new EquipmentModule(_equipment, default));
            entities.Add(entity);
            entity.MarkCreated();
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            Object.DestroyImmediate(_throwAction);
            _items.Dispose();
        }

        [TestCase(RestrictionState.Stunned)]
        [TestCase(RestrictionState.Feared)]
        [TestCase(RestrictionState.Dead)]
        public void RestrictionAdded_DuringPreparation_InterruptsAction(RestrictionState state)
        {
            _actions.ActiveAction = new ActionInstance(_throwAction);
            _actions.IsPreparing = true;

            _restrictions.Add(state);

            Assert.IsNull(_actions.ActiveAction);
            Assert.IsFalse(_actions.IsPreparing);
        }

        [Test]
        public void RestrictionAdded_DuringChanneling_EndsChannelAsCompleted()
        {
            var action = new ActionInstance(_throwAction);
            var completed = new List<ActionInstance>();
            _actions.Entity.Subscribe<ActionCompletedEvent>(e => completed.Add(e.ActionInstance));
            _actions.ActiveAction = action;
            _actions.IsChanneling = true;

            _restrictions.Add(RestrictionState.Stunned);

            // Same as any other interrupt: a started channel counts as used
            Assert.IsNull(_actions.ActiveAction);
            Assert.IsFalse(_actions.IsChanneling);
            CollectionAssert.AreEqual(new[] { action }, completed);
        }

        [Test]
        public void RestrictionAdded_DuringChanneling_CancelsInteraction()
        {
            var action = new ActionInstance(_throwAction);
            var step = new CancelTrackingStep();
            ItemTestContext.SetField(action, "_interactionInstance", new InteractionInstance(step, default));
            _actions.ActiveAction = action;
            _actions.IsChanneling = true;

            _restrictions.Add(RestrictionState.Stunned);

            Assert.AreEqual(1, step.CancelCount);
        }

        [Test]
        public void EquipmentChanged_ItemWithSpecialActionEquipped_GrantsAction()
        {
            _equipment.AddToSlot(UtilitySlot, ItemTestContext.CreateSnapshot(_bombs, 3));

            Assert.IsTrue(_actions.TryGetSpecialAction(SpecialActionKind.Attack, out var action));
            Assert.AreSame(_throwAction, action.Definition);
        }

        [Test]
        public void EquipmentChanged_PartOfStackSpent_KeepsAction()
        {
            _equipment.AddToSlot(UtilitySlot, ItemTestContext.CreateSnapshot(_bombs, 3));

            _equipment.RemoveFromSlot(UtilitySlot, 1);

            Assert.IsTrue(_actions.TryGetSpecialAction(SpecialActionKind.Attack, out _));
        }

        [Test]
        public void EquipmentChanged_StackToppedUp_KeepsAction()
        {
            _equipment.AddToSlot(UtilitySlot, ItemTestContext.CreateSnapshot(_bombs, 3));

            _equipment.AddToSlot(UtilitySlot, ItemTestContext.CreateSnapshot(_bombs, 2));

            Assert.IsTrue(_actions.TryGetSpecialAction(SpecialActionKind.Attack, out _));
        }

        [Test]
        public void EquipmentChanged_WholeStackSpent_RevokesAction()
        {
            _equipment.AddToSlot(UtilitySlot, ItemTestContext.CreateSnapshot(_bombs, 3));

            _equipment.RemoveFromSlot(UtilitySlot, 3);

            Assert.IsFalse(_actions.TryGetSpecialAction(SpecialActionKind.Attack, out _));
        }

        private sealed class CancelTrackingStep : IInteractionStep
        {
            public int CancelCount { get; private set; }

            public void Start(in InteractionContext context)
            {
            }

            public StepStatus Tick(in InteractionContext context, float delta)
            {
                return StepStatus.Running;
            }

            public void Cancel(in InteractionContext context)
            {
                CancelCount++;
            }
        }
    }
}
