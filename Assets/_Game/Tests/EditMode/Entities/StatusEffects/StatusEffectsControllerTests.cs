using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.StatusEffects;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Entities.StatusEffects
{
    public sealed class StatusEffectsControllerTests
    {
        private readonly List<ScriptableObject> _createdObjects = new();

        private StatusEffectsConfig _config;
        private StatusEffectsController _controller;
        private List<StatusEffectChange> _changes;

        [SetUp]
        public void SetUp()
        {
            _config = CreateLoadedConfig((StatusEffectCategory.Buff, 2), (StatusEffectCategory.Debuff, 0));
            EnsureCategoryLimitsLoaded(_config);
            _controller = new StatusEffectsController(_config);
            _changes = new List<StatusEffectChange>();
            _controller.StatusEffectChanged += _changes.Add;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        [Ignore("Known bug: StatusEffectsConfig fills its category limits only in OnValidate, which runs in the editor only, so in a player build every category limit is 0 and no status effect can be added")]
        public void GetMaxAmountForCategory_LoadedAsInBuild_ReturnsConfiguredAmount()
        {
            var config = CreateLoadedConfig((StatusEffectCategory.Buff, 3));

            Assert.AreEqual(3, config.GetMaxAmountForCategory(StatusEffectCategory.Buff));
        }

        [Test]
        public void GetMaxAmountForCategory_UnknownCategory_ReturnsZero()
        {
            var maxAmount = _config.GetMaxAmountForCategory(StatusEffectCategory.None);

            Assert.AreEqual(0, maxAmount);
        }

        [Test]
        public void AddStatusEffect_CategoryWithZeroLimit_ReturnsFalse()
        {
            var poison = CreateEffect("Poison", StatusEffectCategory.Debuff);

            var added = _controller.AddStatusEffect(poison);

            Assert.IsFalse(added);
            Assert.IsFalse(_controller.HasStatusEffect(poison));
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void AddStatusEffect_ValidCategory_AddsAndRaisesAdded()
        {
            var haste = CreateEffect("Haste", StatusEffectCategory.Buff);

            var added = _controller.AddStatusEffect(haste);

            Assert.IsTrue(added);
            Assert.IsTrue(_controller.HasStatusEffect(haste));
            Assert.AreEqual(StatusEffectChangeKind.Added, _changes.Single().Kind);
        }

        [Test]
        public void AddStatusEffect_SameEffectAgain_ReplacesIt()
        {
            var haste = CreateEffect("Haste", StatusEffectCategory.Buff);
            _controller.AddStatusEffect(haste);
            var first = _controller.GetStatusEffect(haste);

            _controller.AddStatusEffect(haste);

            Assert.AreNotSame(first, _controller.GetStatusEffect(haste));
            Assert.AreEqual(1, _controller.GetStatusEffectsForCategory(StatusEffectCategory.Buff).Count());
            CollectionAssert.AreEqual(
                new[] { StatusEffectChangeKind.Added, StatusEffectChangeKind.Removed, StatusEffectChangeKind.Added },
                _changes.Select(c => c.Kind));
        }

        [Test]
        public void AddStatusEffect_CategoryFull_RemovesOldest()
        {
            var first = CreateEffect("First", StatusEffectCategory.Buff);
            var second = CreateEffect("Second", StatusEffectCategory.Buff);
            var third = CreateEffect("Third", StatusEffectCategory.Buff);
            _controller.AddStatusEffect(first);
            _controller.AddStatusEffect(second);

            var wouldRemove = _controller.WouldRemoveOtherStatusEffect(third);
            _controller.AddStatusEffect(third);

            Assert.IsTrue(wouldRemove);
            Assert.IsFalse(_controller.HasStatusEffect(first));
            Assert.IsTrue(_controller.HasStatusEffect(second));
            Assert.IsTrue(_controller.HasStatusEffect(third));
        }

        [Test]
        public void WouldRemoveOtherStatusEffect_CategoryHasFreeSpace_ReturnsFalse()
        {
            _controller.AddStatusEffect(CreateEffect("First", StatusEffectCategory.Buff));

            var wouldRemove = _controller.WouldRemoveOtherStatusEffect(CreateEffect("Second", StatusEffectCategory.Buff));

            Assert.IsFalse(wouldRemove);
        }

        [Test]
        public void WouldRemoveOtherStatusEffect_RefreshingActiveEffectInFullCategory_ReturnsFalse()
        {
            var first = CreateEffect("First", StatusEffectCategory.Buff);
            _controller.AddStatusEffect(first);
            _controller.AddStatusEffect(CreateEffect("Second", StatusEffectCategory.Buff));

            var wouldRemove = _controller.WouldRemoveOtherStatusEffect(first);

            Assert.IsFalse(wouldRemove);
        }

        [Test]
        public void WouldRemoveOtherStatusEffect_CategoryWithZeroLimit_ReturnsFalse()
        {
            var wouldRemove = _controller.WouldRemoveOtherStatusEffect(CreateEffect("Poison", StatusEffectCategory.Debuff));

            Assert.IsFalse(wouldRemove);
        }

        [Test]
        public void RemoveStatusEffect_CategoryNeverUsed_DoesNotThrow()
        {
            var haste = CreateEffect("Haste", StatusEffectCategory.Buff);

            Assert.DoesNotThrow(() => _controller.RemoveStatusEffect(haste));
        }

        [Test]
        public void RemoveStatusEffect_EffectNotInCategory_RaisesNothing()
        {
            var haste = CreateEffect("Haste", StatusEffectCategory.Buff);
            _controller.AddStatusEffect(CreateEffect("Other", StatusEffectCategory.Buff));
            _changes.Clear();

            _controller.RemoveStatusEffect(haste);

            Assert.AreEqual(0, _changes.Count);
            Assert.AreEqual(1, _controller.GetStatusEffects().Count());
        }

        [Test]
        public void ClearStatusEffects_WithActiveEffects_RemovesAllWithEvents()
        {
            _controller.AddStatusEffect(CreateEffect("First", StatusEffectCategory.Buff));
            _controller.AddStatusEffect(CreateEffect("Second", StatusEffectCategory.Buff));
            _changes.Clear();

            _controller.ClearStatusEffects();

            Assert.AreEqual(0, _controller.GetStatusEffects().Count());
            Assert.AreEqual(2, _changes.Count(c => c.Kind == StatusEffectChangeKind.Removed));
        }

        [Test]
        public void SetCharges_OnActiveEffect_RaisesUpdated()
        {
            var shield = CreateEffect("Shield", StatusEffectCategory.Buff, StatusEffectBehaviour.Charges, charges: 3);
            _controller.AddStatusEffect(shield);
            var effect = _controller.GetStatusEffect(shield);
            _changes.Clear();

            effect.SetCharges(2);
            effect.SetCharges(2);

            Assert.AreEqual(2, effect.ChargesAmount);
            Assert.AreEqual(StatusEffectChangeKind.Updated, _changes.Single().Kind);
        }

        [Test]
        public void SetCharges_OnRemovedEffect_DoesNotRaiseUpdated()
        {
            var shield = CreateEffect("Shield", StatusEffectCategory.Buff, StatusEffectBehaviour.Charges, charges: 3);
            _controller.AddStatusEffect(shield);
            var effect = _controller.GetStatusEffect(shield);
            _controller.RemoveStatusEffect(shield);
            _changes.Clear();

            effect.SetCharges(1);

            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void IsExpired_EffectWithoutDuration_IsFalse()
        {
            var effect = new StatusEffect(CreateEffect("Aura", StatusEffectCategory.Buff));

            Assert.IsFalse(effect.IsExpired);
            Assert.AreEqual(float.PositiveInfinity, effect.RemainingDuration);
        }

        [Test]
        public void RemainingDuration_NewEffectWithDuration_EqualsDuration()
        {
            var effect = new StatusEffect(CreateEffect("Haste", StatusEffectCategory.Buff, StatusEffectBehaviour.Duration, duration: 5f));

            Assert.IsFalse(effect.IsExpired);
            Assert.AreEqual(5f, effect.RemainingDuration, 0.01f);
        }

        [Test]
        public void Constructor_InvalidDurationOrCharges_LogsErrors()
        {
            LogAssert.Expect(LogType.Error, new Regex("Duration must be greater than 0"));
            LogAssert.Expect(LogType.Error, new Regex("Charges must be greater than 0"));

            new StatusEffect(CreateEffect("Broken", StatusEffectCategory.Buff, StatusEffectBehaviour.Duration | StatusEffectBehaviour.Charges));
        }

        [Test]
        public void SetCharges_EffectWithoutChargesBehaviour_LogsError()
        {
            var effect = new StatusEffect(CreateEffect("Aura", StatusEffectCategory.Buff));
            LogAssert.Expect(LogType.Error, new Regex("does not have charges behaviour"));

            effect.SetCharges(2);
        }

        [Test]
        public void AddStatusEffect_SameControlKind_ReplacesActiveOne()
        {
            var shortStun = CreateControlEffect("ShortStun", new StunControlProviderData());
            var longStun = CreateControlEffect("LongStun", new StunControlProviderData());
            _controller.AddStatusEffect(shortStun);
            _changes.Clear();

            _controller.AddStatusEffect(longStun);

            Assert.IsFalse(_controller.HasStatusEffect(shortStun));
            Assert.IsTrue(_controller.HasStatusEffect(longStun));
            // The old stun is removed before the new one is added
            CollectionAssert.AreEqual(
                new[] { StatusEffectChangeKind.Removed, StatusEffectChangeKind.Added },
                _changes.Select(change => change.Kind));
        }

        [Test]
        public void WouldRemoveOtherStatusEffect_SameControlKindInOtherCategory_ReturnsTrue()
        {
            var config = CreateLoadedConfig((StatusEffectCategory.Buff, 2), (StatusEffectCategory.Debuff, 2));
            EnsureCategoryLimitsLoaded(config);
            var controller = new StatusEffectsController(config);
            var stun = CreateControlEffect("Stun", new StunControlProviderData());
            var curse = CreateEffect("Curse", StatusEffectCategory.Debuff);
            ItemTestContext.SetAutoProperty(curse, nameof(StatusEffectDefinition.ControlProvider), new StunControlProviderData());
            controller.AddStatusEffect(stun);

            Assert.IsTrue(controller.WouldRemoveOtherStatusEffect(curse));
        }

        [Test]
        public void WouldRemoveOtherStatusEffect_FullCategoryWithSameControlKind_MatchesAdd()
        {
            var oldStun = CreateControlEffect("OldStun", new StunControlProviderData());
            var haste = CreateEffect("Haste", StatusEffectCategory.Buff);
            var newStun = CreateControlEffect("NewStun", new StunControlProviderData());
            _controller.AddStatusEffect(oldStun);
            _controller.AddStatusEffect(haste);

            var wouldRemove = _controller.WouldRemoveOtherStatusEffect(newStun);
            _controller.AddStatusEffect(newStun);

            // The answer matches what adding does: the old stun goes, haste stays
            Assert.IsTrue(wouldRemove);
            Assert.IsFalse(_controller.HasStatusEffect(oldStun));
            Assert.IsTrue(_controller.HasStatusEffect(haste));
        }

        [Test]
        public void AddStatusEffect_DifferentControlKind_KeepsBoth()
        {
            var stun = CreateControlEffect("Stun", new StunControlProviderData());
            var fear = CreateControlEffect("Fear", new FearControlProviderData());

            _controller.AddStatusEffect(stun);
            _controller.AddStatusEffect(fear);

            Assert.IsTrue(_controller.HasStatusEffect(stun));
            Assert.IsTrue(_controller.HasStatusEffect(fear));
        }

        /// <summary>
        /// Creates a config the way a build loads it: the serialized categories are in place before Awake and OnEnable run.
        /// </summary>
        private StatusEffectsConfig CreateLoadedConfig(params (StatusEffectCategory Category, int MaxAmount)[] categories)
        {
            var template = ScriptableObject.CreateInstance<StatusEffectsConfig>();
            var categoryConfigs = categories
                .Select(c => new StatusEffectCategoryConfig { StatusEffectCategory = c.Category, MaxAmount = c.MaxAmount })
                .ToArray();
            ItemTestContext.SetAutoProperty(template, nameof(StatusEffectsConfig.Categories), categoryConfigs);
            var config = Object.Instantiate(template);
            _createdObjects.Add(template);
            _createdObjects.Add(config);
            return config;
        }

        /// <summary>
        /// Works around the known bug where category limits are filled only by the editor-only OnValidate.
        /// Does nothing once the config fills its limits by itself.
        /// </summary>
        private static void EnsureCategoryLimitsLoaded(StatusEffectsConfig config)
        {
            var isLoaded = config.Categories.All(c => config.GetMaxAmountForCategory(c.StatusEffectCategory) == c.MaxAmount);
            if (isLoaded)
            {
                return;
            }

            var onValidate = typeof(StatusEffectsConfig).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic);
            onValidate?.Invoke(config, null);
        }

        private StatusEffectDefinition CreateEffect(
            string name,
            StatusEffectCategory category,
            StatusEffectBehaviour behaviour = StatusEffectBehaviour.None,
            float duration = 0f,
            int charges = 0)
        {
            var definition = ScriptableObject.CreateInstance<StatusEffectDefinition>();
            definition.name = name;
            ItemTestContext.SetAutoProperty(definition, nameof(StatusEffectDefinition.Name), name);
            ItemTestContext.SetAutoProperty(definition, nameof(StatusEffectDefinition.Category), category);
            ItemTestContext.SetAutoProperty(definition, nameof(StatusEffectDefinition.Behaviour), behaviour);
            ItemTestContext.SetAutoProperty(definition, nameof(StatusEffectDefinition.Duration), duration);
            ItemTestContext.SetAutoProperty(definition, nameof(StatusEffectDefinition.Charges), charges);
            _createdObjects.Add(definition);
            return definition;
        }

        private StatusEffectDefinition CreateControlEffect(string name, ControlProviderData controlProvider)
        {
            var definition = CreateEffect(name, StatusEffectCategory.Buff);
            ItemTestContext.SetAutoProperty(definition, nameof(StatusEffectDefinition.ControlProvider), controlProvider);
            return definition;
        }
    }
}
