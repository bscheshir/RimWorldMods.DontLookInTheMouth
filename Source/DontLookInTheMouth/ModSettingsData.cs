using RimWorld;
using UnityEngine;
using Verse;

namespace DontLookInTheMouth
{
    public class ModSettingsData : ModSettings
    {
        public const string HarmonyId = "BSCheshir.DontLookInTheMouth";
        public const string ModName = "Don't Look in the Mouth";
        public const int MinDownedFavor = 1;
        public const int DefaultVanillaMaxFavor = 3;
        public const int DefaultDownedFavor = 2;

        public bool AllowDownedTribute = true;
        public bool AllowDownedOtherTraders = false;
        public int DownedFavorAmount = DefaultDownedFavor;
        public bool CarryDownedOnExit = true;

        public static int MaxDownedFavor
        {
            get
            {
                if (StatDefOf.RoyalFavorValue != null)
                {
                    int statMax = Mathf.RoundToInt(StatDefOf.RoyalFavorValue.defaultBaseValue);
                    if (statMax >= MinDownedFavor)
                    {
                        return statMax;
                    }
                }
                return DefaultVanillaMaxFavor;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref AllowDownedTribute, nameof(AllowDownedTribute), true);
            Scribe_Values.Look(ref AllowDownedOtherTraders, nameof(AllowDownedOtherTraders), false);
            Scribe_Values.Look(ref DownedFavorAmount, nameof(DownedFavorAmount), DefaultDownedFavor);
            Scribe_Values.Look(ref CarryDownedOnExit, nameof(CarryDownedOnExit), true);
        }
    }
}
