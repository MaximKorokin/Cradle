using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Items;

namespace Assets._Game.Scripts.Shared.Extensions
{
    public static class ItemStackFactoryExtensions
    {
        public static ItemStack CreateAndApply(this ItemStackFactory factory, string definitionId, ItemStackSave save)
        {
            // Saves can outlive item definitions, so a removed item is skipped instead of breaking the load
            if (!factory.HasDefinition(definitionId))
            {
                SLog.Error($"Skipping saved item {definitionId}: its definition no longer exists");
                return null;
            }

            var item = factory.Create(definitionId, save.Amount);
            factory.Apply(item, save);
            return item;
        }
    }
}
