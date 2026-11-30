using UnityEngine;
using Verse;

namespace DontLookInTheMouth
{
    public static class ModSettingsWindow
    {
        public static void Draw(Rect inRect, ModSettingsData settings)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.CheckboxLabeled(
                "DLITM_AllowDownedTribute_Label".Translate(),
                ref settings.AllowDownedTribute,
                "DLITM_AllowDownedTribute_Desc".Translate());

            listing.CheckboxLabeled(
                "DLITM_AllowDownedOtherTraders_Label".Translate(),
                ref settings.AllowDownedOtherTraders,
                "DLITM_AllowDownedOtherTraders_Desc".Translate());

            int maxFavor = ModSettingsData.MaxDownedFavor;
            settings.DownedFavorAmount = Mathf.Clamp(settings.DownedFavorAmount, ModSettingsData.MinDownedFavor, maxFavor);
            float sliderVal = listing.SliderLabeled(
                "DLITM_DownedFavorAmount_Label".Translate(settings.DownedFavorAmount),
                settings.DownedFavorAmount,
                ModSettingsData.MinDownedFavor,
                maxFavor,
                0.5f,
                "DLITM_DownedFavorAmount_Desc".Translate());
            settings.DownedFavorAmount = Mathf.RoundToInt(sliderVal);

            listing.CheckboxLabeled(
                "DLITM_CarryDownedOnExit_Label".Translate(),
                ref settings.CarryDownedOnExit,
                "DLITM_CarryDownedOnExit_Desc".Translate());

            listing.End();
        }
    }
}
