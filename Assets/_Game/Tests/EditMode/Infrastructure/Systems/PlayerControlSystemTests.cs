using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class PlayerControlSystemTests
    {
        private GameObject _indicatorPrefab;
        private MoveTargetIndicatorConfig _config;
        private EntityRepository _entities;
        private PlayerContext _playerContext;
        private PlayerControlProvider _provider;
        private GlobalEventBus _bus;
        private PlayerControlSystem _system;

        [SetUp]
        public void SetUp()
        {
            _indicatorPrefab = new GameObject("MoveTargetIndicator");
            _config = ScriptableObject.CreateInstance<MoveTargetIndicatorConfig>();
            ItemTestContext.SetAutoProperty(_config, nameof(MoveTargetIndicatorConfig.Prefab), _indicatorPrefab.AddComponent<MoveTargetIndicatorView>());
            _entities = new EntityRepository();
            _playerContext = new PlayerContext(_entities);
            _provider = new PlayerControlProvider();
            _bus = new GlobalEventBus();
            _system = new PlayerControlSystem(null, _provider, _playerContext, _config, _bus);
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            _playerContext.Dispose();
            foreach (var indicator in Object.FindObjectsByType<MoveTargetIndicatorView>())
            {
                Object.DestroyImmediate(indicator.gameObject);
            }
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void PlayerAssignRequest_NewPlayer_SetsPlayerAndRequestsPlayerControl()
        {
            var player = CreateEntity();
            var addRequests = new List<ControlProviderAddRequest>();
            var aiToggles = new List<EntityAiToggleRequest>();
            player.Subscribe<ControlProviderAddRequest>(addRequests.Add);
            player.Subscribe<EntityAiToggleRequest>(aiToggles.Add);

            _bus.Publish(new PlayerAssignRequest(player));

            Assert.AreSame(player, _playerContext.Player);
            Assert.AreEqual(1, addRequests.Count);
            Assert.AreSame(_provider, addRequests[0].Provider);
            Assert.AreEqual(1, aiToggles.Count);
            Assert.IsFalse(aiToggles[0].Enabled);
        }

        [Test]
        public void PlayerAssignRequest_PlayerReplaced_RequestsProviderRemovalFromPrevious()
        {
            var previous = CreateEntity();
            _bus.Publish(new PlayerAssignRequest(previous));
            var removeRequests = new List<ControlProviderRemoveRequest>();
            previous.Subscribe<ControlProviderRemoveRequest>(removeRequests.Add);

            _bus.Publish(new PlayerAssignRequest(CreateEntity()));

            Assert.AreEqual(1, removeRequests.Count);
            Assert.AreSame(_provider, removeRequests[0].Provider);
        }

        [Test]
        public void PostInitialize_PlayerEntityPostInitializer_PublishesPlayerAssignRequest()
        {
            var player = CreateEntity();

            new PlayerEntityPostInitializer(_bus).PostInitialize(player);

            Assert.AreSame(player, _playerContext.Player);
        }

        private Entity CreateEntity()
        {
            var entity = new Entity(null);
            _entities.Add(entity);
            return entity;
        }
    }
}
