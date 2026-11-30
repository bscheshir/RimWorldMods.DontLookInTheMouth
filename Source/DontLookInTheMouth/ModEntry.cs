using HarmonyLib;
using UnityEngine;
using Verse;

namespace DontLookInTheMouth
{
    public class ModEntry : Mod
    {
        public static ModSettingsData Settings { get; private set; }

        public ModEntry(ModContentPack content) : base(content)
        {
            Settings = GetSettings<ModSettingsData>();
            var harmony = new Harmony(ModSettingsData.HarmonyId);
            harmony.PatchAll();
        }

        public override string SettingsCategory()
        {
            return ModSettingsData.ModName;
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            ModSettingsWindow.Draw(inRect, Settings);
        }
    }
}
