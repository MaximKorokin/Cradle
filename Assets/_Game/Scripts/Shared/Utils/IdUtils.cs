using System;

namespace Assets._Game.Scripts.Shared.Utils
{
    public static class IdUtils
    {
        public static string GenerateId()
        {
            return Guid.NewGuid().ToString("N");
        }
    }
}
