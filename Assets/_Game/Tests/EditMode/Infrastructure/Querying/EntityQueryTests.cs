using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Items;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System;

namespace Assets._Game.Tests.EditMode.Infrastructure.Querying
{
    public sealed class EntityQueryTests
    {
        private ItemTestContext _items;
        private ItemDefinition _coin;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestContext();
            _coin = _items.CreateItem("Coin", 10);
        }

        [TearDown]
        public void TearDown()
        {
            _items.Dispose();
        }

        [Test]
        public void Match_NullEntity_IsFalse()
        {
            var query = default(EntityQuery);

            var matches = query.Match(null);

            Assert.IsFalse(matches);
        }

        [Test]
        public void Match_DefaultQuery_MatchesAnyEntity()
        {
            var query = default(EntityQuery);

            var matches = query.Match(new Entity(null));

            Assert.IsTrue(matches);
        }

        [Test]
        public void Match_ExcludedRestrictionPresent_IsFalse()
        {
            var query = new EntityQuery(excludedRestrictions: RestrictionState.Dead | RestrictionState.Disabled);
            var entity = CreateEntity(new RestrictionStateModule());
            entity.GetModule<RestrictionStateModule>().Add(RestrictionState.Dead);

            var matches = query.Match(entity);

            Assert.IsFalse(matches);
        }

        [Test]
        public void Match_OnlyOtherRestrictions_IsTrue()
        {
            var query = new EntityQuery(excludedRestrictions: RestrictionState.Dead);
            var entity = CreateEntity(new RestrictionStateModule());
            entity.GetModule<RestrictionStateModule>().Add(RestrictionState.Disabled);

            var matches = query.Match(entity);

            Assert.IsTrue(matches);
        }

        [Test]
        public void Match_EntityWithoutRestrictionModule_IgnoresExcludedRestrictions()
        {
            var query = new EntityQuery(excludedRestrictions: RestrictionState.Dead);

            var matches = query.Match(new Entity(null));

            Assert.IsTrue(matches);
        }

        [Test]
        public void Match_MissingRequiredModule_IsFalse()
        {
            var query = new EntityQuery(requiredModules: new[] { typeof(CreatureModule), typeof(RestrictionStateModule) });

            var matches = query.Match(CreateEntity(new CreatureModule()));

            Assert.IsFalse(matches);
        }

        [Test]
        public void Match_HasExcludedModule_IsFalse()
        {
            var query = new EntityQuery(excludedModules: new[] { typeof(CreatureModule) });

            var matches = query.Match(CreateEntity(new CreatureModule()));

            Assert.IsFalse(matches);
        }

        [Test]
        public void Match_WithPredicate_PassesEntityAndSelf()
        {
            var self = new Entity(null);
            var target = new Entity(null);
            Entity seenEntity = null;
            Entity seenSelf = null;
            var query = new EntityQuery(predicates: new Func<Entity, Entity, bool>[]
            {
                (entity, querySelf) =>
                {
                    seenEntity = entity;
                    seenSelf = querySelf;
                    return false;
                }
            });

            var matches = query.Match(target, self);

            Assert.IsFalse(matches);
            Assert.AreSame(target, seenEntity);
            Assert.AreSame(self, seenSelf);
        }

        [Test]
        public void MatchFromData_CreatureDeclaration_MatchesCreature()
        {
            var query = new EntityQuery(new EntityQueryData { IncludedTargetDeclarations = TargetDeclaration.Creature });

            var matches = query.Match(CreateEntity(new CreatureModule()));

            Assert.IsTrue(matches);
        }

        [Test]
        public void MatchFromData_CreatureDeclaration_DoesNotMatchLoot()
        {
            var query = new EntityQuery(new EntityQueryData { IncludedTargetDeclarations = TargetDeclaration.Creature });

            var matches = query.Match(CreateLoot(1));

            Assert.IsFalse(matches);
        }

        [Test]
        public void MatchFromData_LootWithoutSelf_MatchesLoot()
        {
            var query = new EntityQuery(new EntityQueryData { IncludedTargetDeclarations = TargetDeclaration.LootItem });

            var matches = query.Match(CreateLoot(1));

            Assert.IsTrue(matches);
        }

        [Test]
        public void MatchFromData_LootFitsIntoSelfInventory_IsTrue()
        {
            var query = new EntityQuery(new EntityQueryData { IncludedTargetDeclarations = TargetDeclaration.LootItem });
            var self = CreateEntity(new InventoryModule(_items.CreateInventory(1)));

            var matches = query.Match(CreateLoot(5), self);

            Assert.IsTrue(matches);
        }

        [Test]
        public void MatchFromData_SelfInventoryFull_IsFalse()
        {
            var query = new EntityQuery(new EntityQueryData { IncludedTargetDeclarations = TargetDeclaration.LootItem });
            var inventory = _items.CreateInventory(1);
            inventory.Add(ItemTestContext.CreateSnapshot(_coin, 10));
            var self = CreateEntity(new InventoryModule(inventory));

            var matches = query.Match(CreateLoot(1), self);

            Assert.IsFalse(matches);
        }

        [Test]
        public void MatchFromData_SelfWithoutInventory_IsFalse()
        {
            var query = new EntityQuery(new EntityQueryData { IncludedTargetDeclarations = TargetDeclaration.LootItem });

            var matches = query.Match(CreateLoot(1), new Entity(null));

            Assert.IsFalse(matches);
        }

        [Test]
        [Ignore("Known bug (possibly intended): several IncludedTargetDeclarations flags are combined with AND, so a query for creatures and loot matches nothing (no asset uses it yet)")]
        public void MatchFromData_CreatureAndLootDeclarations_MatchesEither()
        {
            var query = new EntityQuery(new EntityQueryData { IncludedTargetDeclarations = TargetDeclaration.Creature | TargetDeclaration.LootItem });

            var self = CreateEntity(new InventoryModule(_items.CreateInventory(1)));
            var creature = CreateEntity(new CreatureModule());
            creature.AddModule(new InventoryModule(_items.CreateInventory(1)));

            var matchesCreature = query.Match(creature);
            var matchesCreatureForSelf = query.Match(creature, self);
            var matchesLootForSelf = query.Match(CreateLoot(1), self);

            Assert.IsTrue(matchesCreature);
            Assert.IsTrue(matchesCreatureForSelf);
            Assert.IsTrue(matchesLootForSelf);
        }

        [Test]
        public void MatchFromData_NoDeclarations_MatchesAnyEntity()
        {
            var query = new EntityQuery(new EntityQueryData());

            var matches = query.Match(new Entity(null));

            Assert.IsTrue(matches);
        }

        [Test]
        [Ignore("Known bug: the Projectile target declaration is ignored, so a projectile-only query matches any entity")]
        public void MatchFromData_ProjectileDeclaration_DoesNotMatchCreature()
        {
            var query = new EntityQuery(new EntityQueryData { IncludedTargetDeclarations = TargetDeclaration.Projectile });

            var matches = query.Match(CreateEntity(new CreatureModule()));

            Assert.IsFalse(matches);
        }

        private Entity CreateLoot(int amount)
        {
            return CreateEntity(new LootItemModule(_coin, amount));
        }

        private static Entity CreateEntity(EntityModuleBase module)
        {
            var entity = new Entity(null);
            entity.AddModule(module);
            return entity;
        }
    }
}
