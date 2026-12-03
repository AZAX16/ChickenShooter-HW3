using UnityEngine;

namespace ChickenShooter
{
    public static class WaveTuning
    {
        public static int ChickenHealth(int stage, int round)
        {
            int wave = Mathf.Max(1, round);
            return stage switch
            {
                1 => wave >= 5 ? 4 : 3,
                2 => Mathf.Min(8, 5 + (wave - 1) / 2),
                _ => Mathf.Min(11, 7 + (wave - 1) / 2)
            };
        }

        public static bool DefaultRooster(int stage, int round) => stage switch
        {
            1 => round == 2 || round == 5,
            2 => round == 2 || round == 4 || round == 7,
            _ => round == 2 || round == 4 || round == 7 || round == 10
        };

        public static FlankSides DefaultFlanks(int stage, int round) => stage switch
        {
            1 => round == 4 ? FlankSides.Left : FlankSides.None,
            2 => round == 2 ? FlankSides.Right : round == 4 ? FlankSides.Left : round == 7 ? FlankSides.Both : FlankSides.None,
            _ => round == 10 || round == 7 ? FlankSides.Both : round >= 2 ? (round % 2 == 0 ? FlankSides.Left : FlankSides.Right) : FlankSides.None
        };

        public static bool IsSalvage(ActorRole role) => role is ActorRole.Food or ActorRole.Gift;

        public static bool SalvageFinished(float elapsed, float minimum, float limit, bool hasLoot) =>
            elapsed >= limit || (elapsed >= minimum && !hasLoot);
    }
}
