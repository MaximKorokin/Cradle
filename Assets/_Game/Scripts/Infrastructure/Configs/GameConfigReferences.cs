using Assets._Game.Scripts.Infrastructure.Game;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Configs
{
    [CreateAssetMenu(menuName = "Configs/GameConfigReferences")]
    public sealed class GameConfigReferences : ScriptableObject
    {
        [field: SerializeField]
        public NewGameConfig NewGameConfig { get; private set; }
        [field: SerializeField]
        public SaveConfig SaveConfig { get; private set; }
        [field: SerializeField]
        public ItemsConfig ItemsConfig { get; private set; }
        [field: SerializeField]
        public StatsConfig StatsConfig { get; private set; }
        [field: SerializeField]
        public StatusEffectsConfig StatusEffectsConfig { get; private set; }
        [field: SerializeField]
        public EntityUnitConfig EntityUnitConfig { get; private set; }
        [field: SerializeField]
        public DespawnConfig DespawnConfig { get; private set; }
        [field: SerializeField]
        public LevelingConfig LevelingConfig { get; private set; }
        [field: SerializeField]
        public LootConfig LootConfig { get; private set; }
        [field: SerializeField]
        public LocationConfig LocationConfig { get; private set; }
        [field: SerializeField]
        public FloatingTextConfig FloatingTextConfig { get; private set; }
        [field: SerializeField]
        public EntityReviveConfig ReviveConfig { get; private set; }
        [field: SerializeField]
        public MoveTargetIndicatorConfig MoveTargetIndicatorConfig { get; private set; }
        [field: SerializeField]
        public UITooltipConfig UITooltipConfig { get; private set; }
        [field: SerializeField]
        public UIWindowsConfig UIWindowsConfig { get; private set; }
        [field: SerializeField]
        public GameAnalyticsConfig GameAnalyticsConfig { get; private set; }
    }
}
