using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace DontLookInTheMouth
{
    // Патч 1: Добавляем недееспособных пленников и рабов в список вещей колонии, которые торговец готов принять.
    [HarmonyPatch(typeof(Pawn_TraderTracker), nameof(Pawn_TraderTracker.ColonyThingsWillingToBuy))]
    public static class Patch_Pawn_TraderTracker_ColonyThingsWillingToBuy
    {
        public static void Postfix(Pawn playerNegotiator, ref IEnumerable<Thing> __result)
        {
            ITrader activeTrader = TradeSession.Active ? TradeSession.trader : null;
            Map map = playerNegotiator?.Map;
            if (activeTrader == null || map == null)
            {
                return;
            }

            bool isTributeCollector = activeTrader.TradeCurrency == TradeCurrency.Favor;
            if (isTributeCollector && !ModEntry.Settings.AllowDownedTribute)
            {
                return;
            }

            if (!isTributeCollector && !ModEntry.Settings.AllowDownedOtherTraders)
            {
                return;
            }

            List<Thing> resultList = __result.ToList();
            HashSet<Thing> existing = new HashSet<Thing>(resultList);

            IEnumerable<Pawn> candidates = map.mapPawns.PrisonersOfColonySpawned
                .Concat(map.mapPawns.SlavesOfColonySpawned);

            foreach (Pawn p in candidates)
            {
                if (p == null || !p.Downed || existing.Contains(p))
                {
                    continue;
                }

                if (activeTrader.TraderKind != null && activeTrader.TraderKind.WillTrade(p.def))
                {
                    resultList.Add(p);
                    existing.Add(p);
                }
            }

            __result = resultList;
        }
    }

    // Патч 2: Устанавливаем заданное в настройках количество милости короны за недееспособных пленников.
    [HarmonyPatch(typeof(StatExtension), nameof(StatExtension.GetStatValue))]
    public static class Patch_StatExtension_GetStatValue
    {
        public static void Postfix(Thing thing, StatDef stat, ref float __result)
        {
            if (!ModEntry.Settings.AllowDownedTribute || stat != StatDefOf.RoyalFavorValue || __result <= 0f)
            {
                return;
            }

            if (!TradeSession.Active || TradeSession.trader == null || TradeSession.trader.TradeCurrency != TradeCurrency.Favor)
            {
                return;
            }

            if (thing is Pawn pawn && (pawn.Downed || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Moving)))
            {
                __result = Mathf.Min(__result, ModEntry.Settings.DownedFavorAmount);
            }
        }
    }

    // Патч 3А: Гарантируем, что проданная пешка привязана к Lord каравана торговца (если Lord ещё активен).
    [HarmonyPatch(typeof(Pawn_TraderTracker), nameof(Pawn_TraderTracker.GiveSoldThingToTrader))]
    public static class Patch_Pawn_TraderTracker_GiveSoldThingToTrader
    {
        public static void Postfix(Pawn_TraderTracker __instance, Thing toGive, Pawn playerNegotiator)
        {
            if (!ModEntry.Settings.CarryDownedOnExit || !(toGive is Pawn soldPawn))
            {
                return;
            }

            Pawn traderPawn = Traverse.Create(__instance).Field("pawn").GetValue<Pawn>();
            Lord traderLord = traderPawn?.GetLord();
            if (traderLord != null && soldPawn.GetLord() != traderLord)
            {
                soldPawn.GetLord()?.RemovePawn(soldPawn);
                traderLord.AddPawn(soldPawn);
            }
        }
    }

    // Патч 3Б: Уходящие с карты фракции (включая принудительный роспуск через Dismiss) уносят своих недееспособных пешек.
    [HarmonyPatch(typeof(Map), nameof(Map.MapPostTick))]
    public static class Patch_Map_MapPostTick
    {
        private const int CheckIntervalTicks = 120;

        public static void Postfix(Map __instance)
        {
            if (!ModEntry.Settings.CarryDownedOnExit || Find.TickManager.TicksGame % CheckIntervalTicks != 0)
            {
                return;
            }

            // Ищем всех недееспособных пешек на карте, принадлежащих неигровым фракциям (не пленников и не рабов колонии)
            List<Pawn> downedPawns = __instance.mapPawns.AllPawnsSpawned
                .Where(p => p != null
                            && !p.Dead
                            && p.Downed
                            && p.Faction != null
                            && !p.Faction.IsPlayer
                            && !p.IsPrisonerOfColony
                            && !p.IsSlaveOfColony
                            && p.CarriedBy == null
                            && !__instance.reservationManager.IsReserved(p))
                .ToList();

            if (downedPawns.Count == 0)
            {
                return;
            }

            foreach (IGrouping<Faction, Pawn> group in downedPawns.GroupBy(p => p.Faction))
            {
                Faction faction = group.Key;
                List<Pawn> targets = group.ToList();

                List<Pawn> carriers = __instance.mapPawns.SpawnedPawnsInFaction(faction)
                    .Where(p => p != null
                                && !p.Dead
                                && !p.Downed
                                && p.RaceProps.Humanlike
                                && !p.Drafted
                                && !p.InMentalState
                                && p.mindState?.enemyTarget == null
                                && p.CurJobDef != JobDefOf.CarryDownedPawnToExit
                                && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)
                                && IsPawnLeavingMap(p, __instance))
                    .ToList();

                if (carriers.Count == 0)
                {
                    continue;
                }

                int pairCount = targets.Count < carriers.Count ? targets.Count : carriers.Count;
                for (int i = 0; i < pairCount; i++)
                {
                    Pawn target = targets[i];
                    Pawn carrier = carriers[i];

                    if (!carrier.CanReserveAndReach(target, PathEndMode.ClosestTouch, Danger.Deadly))
                    {
                        continue;
                    }

                    if (!RCellFinder.TryFindBestExitSpot(carrier, out IntVec3 exitSpot, TraverseMode.ByPawn))
                    {
                        continue;
                    }

                    Job job = JobMaker.MakeJob(JobDefOf.CarryDownedPawnToExit, target, exitSpot);
                    job.count = 1;
                    carrier.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                }
            }
        }

        private static bool IsPawnLeavingMap(Pawn p, Map map)
        {
            Lord lord = p.GetLord();
            if (lord != null)
            {
                string toilName = lord.CurLordToil?.GetType().Name ?? string.Empty;
                if (lord.CurLordToil is LordToil_ExitMap ||
                    lord.CurLordToil is LordToil_ExitMapAndEscortCarriers ||
                    lord.CurLordToil is LordToil_Travel ||
                    toilName.Contains("Exit") ||
                    toilName.Contains("Leave"))
                {
                    return true;
                }
            }

            DutyDef dutyDef = p.mindState?.duty?.def;
            if (dutyDef != null &&
                (dutyDef == DutyDefOf.ExitMapBest ||
                 dutyDef == DutyDefOf.ExitMapRandom ||
                 dutyDef == DutyDefOf.TravelOrLeave ||
                 dutyDef.defName.Contains("Exit") ||
                 dutyDef.defName.Contains("Leave")))
            {
                return true;
            }

            // Случай после мода Dismiss Trader: Lord удалён, а пешка идёт по JobDefOf.Goto прямо к клетке на границе карты
            if (lord == null && p.CurJobDef == JobDefOf.Goto && p.CurJob?.targetA.Cell.IsValid == true)
            {
                if (p.CurJob.targetA.Cell.OnEdge(map))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
