using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Faction;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using FactionAsset = Assets._Game.Scripts.Entities.Faction.Faction;

namespace Assets._Game.Tests.EditMode.Entities.Faction
{
    public sealed class FactionRelationsTests
    {
        private readonly List<ScriptableObject> _createdObjects = new();

        private FactionRelations _relations;

        [SetUp]
        public void SetUp()
        {
            _relations = CreateRelations(4);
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
        public void Resize_FourFactions_CreatesOneNeutralRelationPerPair()
        {
            Assert.AreEqual(6, _relations.Relations.Count);
            CollectionAssert.AreEqual(new[] { FactionRelation.Neutral }, new HashSet<FactionRelation>(_relations.Relations));
        }

        [Test]
        public void Resize_FactionRemoved_ShrinksRelations()
        {
            _relations.Factions.RemoveAt(3);

            _relations.Resize();

            Assert.AreEqual(3, _relations.Relations.Count);
        }

        [Test]
        public void Get_SameFaction_IsSelf()
        {
            var relation = _relations.Get(2, 2);

            Assert.AreEqual(FactionRelation.Self, relation);
        }

        [Test]
        public void Set_OnePair_IsSymmetricAndLeavesOtherPairs()
        {
            _relations.Set(3, 1, FactionRelation.Enemy);

            Assert.AreEqual(FactionRelation.Enemy, _relations.Get(1, 3));
            Assert.AreEqual(FactionRelation.Enemy, _relations.Get(3, 1));
            Assert.AreEqual(FactionRelation.Neutral, _relations.Get(0, 3));
            Assert.AreEqual(FactionRelation.Neutral, _relations.Get(1, 2));
        }

        [Test]
        public void Set_EveryPair_StoresEachPairSeparately()
        {
            var values = new[] { FactionRelation.Ally, FactionRelation.Enemy, FactionRelation.Neutral };
            var expected = new Dictionary<(int, int), FactionRelation>();
            var index = 0;
            for (int a = 0; a < 4; a++)
            {
                for (int b = a + 1; b < 4; b++)
                {
                    expected[(a, b)] = values[index++ % values.Length];
                    _relations.Set(a, b, expected[(a, b)]);
                }
            }

            foreach (var pair in expected)
            {
                Assert.AreEqual(pair.Value, _relations.Get(pair.Key.Item2, pair.Key.Item1), $"Pair {pair.Key}");
            }
        }

        [Test]
        public void Set_SameFaction_KeepsSelf()
        {
            _relations.Set(1, 1, FactionRelation.Enemy);

            Assert.AreEqual(FactionRelation.Self, _relations.Get(1, 1));
            Assert.AreEqual(FactionRelation.Neutral, _relations.Get(0, 1));
        }

        [Test]
        public void MatrixGetRelation_SameIndex_IsSelfEvenIfStoredOtherwise()
        {
            var matrix = new FactionMatrix(new FactionRelation[2, 2]);
            matrix.SetRelation(0, 0, FactionRelation.Enemy);

            var relation = matrix.GetRelation(0, 0);

            Assert.AreEqual(FactionRelation.Self, relation);
        }

        [Test]
        public void ResolverGetRelation_EntitiesInFactions_UsesConfiguredRelations()
        {
            _relations.Set(0, 1, FactionRelation.Enemy);
            _relations.Set(0, 2, FactionRelation.Ally);
            var resolver = new FactionRelationResolver(_relations);
            var player = CreateEntity(0);

            var isEnemy = resolver.IsEnemy(player, CreateEntity(1));
            var isAlly = resolver.IsAlly(CreateEntity(2), player);
            var isNeutral = resolver.IsNeutral(player, CreateEntity(3));
            var isSelf = resolver.IsSelf(player, CreateEntity(0));

            Assert.IsTrue(isEnemy);
            Assert.IsTrue(isAlly);
            Assert.IsTrue(isNeutral);
            Assert.IsTrue(isSelf);
        }

        [Test]
        public void ResolverGetRelation_EntityWithoutFaction_IsNone()
        {
            var resolver = new FactionRelationResolver(_relations);

            var relation = resolver.GetRelation(CreateEntity(0), new Entity(null));

            Assert.AreEqual(FactionRelation.None, relation);
        }

        [Test]
        public void ResolverGetRelation_EntityWithUnlistedFaction_IsNeutralAndLogsError()
        {
            var unlistedFaction = ScriptableObject.CreateInstance<FactionAsset>();
            _createdObjects.Add(unlistedFaction);
            var definition = ScriptableObject.CreateInstance<EntityDefinition>();
            _createdObjects.Add(definition);
            var modules = new EntityModuleDefinition[] { new FactionModuleDefinition { Faction = unlistedFaction } };
            ItemTestContext.SetField(definition, "_modules", modules);
            LogAssert.Expect(LogType.Error, new Regex("of entity .* is missing from the faction relations table"));
            var stranger = new Entity(definition);
            var factionModule = new FactionModuleFactory(_relations).Create(definition);
            if (factionModule != null)
            {
                stranger.AddModule(factionModule);
            }
            var resolver = new FactionRelationResolver(_relations);

            Assert.AreEqual(FactionRelation.Neutral, resolver.GetRelation(stranger, CreateEntity(0)));
            Assert.AreEqual(FactionRelation.Neutral, resolver.GetRelation(CreateEntity(0), stranger));
        }

        private FactionRelations CreateRelations(int factionCount)
        {
            var relations = ScriptableObject.CreateInstance<FactionRelations>();
            _createdObjects.Add(relations);
            for (int i = 0; i < factionCount; i++)
            {
                var faction = ScriptableObject.CreateInstance<FactionAsset>();
                faction.Id = $"Faction{i}";
                _createdObjects.Add(faction);
                relations.Factions.Add(faction);
            }
            relations.Resize();
            return relations;
        }

        private static Entity CreateEntity(int factionId)
        {
            var entity = new Entity(null);
            entity.AddModule(new FactionModule(factionId));
            return entity;
        }
    }
}
