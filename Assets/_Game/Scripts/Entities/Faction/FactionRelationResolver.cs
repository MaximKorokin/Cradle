using Assets._Game.Scripts.Entities.Modules;

namespace Assets._Game.Scripts.Entities.Faction
{
    public sealed class FactionRelationResolver
    {
        private readonly FactionMatrix _matrix;
        private readonly int _factionCount;

        public FactionRelationResolver(FactionRelations factionRelations)
        {
            int n = factionRelations.Count;
            _factionCount = n;
            var matrix = new FactionRelation[n, n];

            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    matrix[x, y] = factionRelations.Get(x, y);
                }
            }

            _matrix = new(matrix);
        }

        public FactionRelation GetRelation(Entity a, Entity b)
        {
            if (a.TryGetModule<FactionModule>(out var fa) && b.TryGetModule<FactionModule>(out var fb))
            {
                // A faction missing from the relations table is neutral to everyone
                if (!IsListed(fa.FactionId) || !IsListed(fb.FactionId))
                {
                    return FactionRelation.Neutral;
                }

                return _matrix.GetRelation(fa.FactionId, fb.FactionId);
            }

            return FactionRelation.None;
        }

        private bool IsListed(int factionId)
        {
            return factionId >= 0 && factionId < _factionCount;
        }

        public bool IsEnemy(Entity a, Entity b)
        {
            return GetRelation(a, b) == FactionRelation.Enemy;
        }

        public bool IsAlly(Entity a, Entity b)
        {
            return GetRelation(a, b) == FactionRelation.Ally;
        }

        public bool IsNeutral(Entity a, Entity b)
        {
            return GetRelation(a, b) == FactionRelation.Neutral;
        }

        public bool IsSelf(Entity a, Entity b)
        {
            return GetRelation(a, b) == FactionRelation.Self;
        }
    }
}
