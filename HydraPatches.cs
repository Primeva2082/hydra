using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hydra;

internal static class HydraPatches
{
	[HarmonyPatch(typeof(Aircraft), "SpawnedInPosition")]
	private static class AircraftSpawnedInPositionPatch
	{
		private static void Postfix(Aircraft __instance)
		{
			if ((Object)(object)__instance != (Object)null && ((UnitDefinition)__instance.definition).jsonKey == "P_MiniDrone1" && ((Unit)__instance).radarAlt < ((UnitDefinition)__instance.definition).spawnOffset.y + 10f)
			{
				((Unit)__instance).radarAlt = ((UnitDefinition)__instance.definition).spawnOffset.y + 2f;
			}
		}
	}

	[HarmonyPatch(typeof(Hangar), "SpawnAircraft")]
	private static class HangarSpawnAircraftPatch
	{
		private static void Prefix(Hangar __instance, AircraftDefinition definition)
		{
			if (((UnitDefinition)definition).jsonKey == "P_MiniDrone1" && truckSpawnJsons.Contains(__instance.attachedUnit.definition.jsonKey))
			{
				((UnitDefinition)definition).spawnOffset.y += 1.7f;
			}
		}

		private static void Postfix(Hangar __instance, AircraftDefinition definition)
		{
			if (((UnitDefinition)definition).jsonKey == "P_MiniDrone1" && truckSpawnJsons.Contains(__instance.attachedUnit.definition.jsonKey))
			{
				((UnitDefinition)definition).spawnOffset.y -= 1.7f;
			}
		}
	}

	[HarmonyPatch(typeof(Spawner), "SpawnAircraft")]
	private static class SpawnerSpawnAircraftPatch
	{
		private static void Prefix(GameObject prefab, ref Quaternion rotation, Hangar spawningHangar)
		{
			Aircraft component = prefab.GetComponent<Aircraft>();
			if ((Object)(object)component != (Object)null && (Object)(object)component.definition != (Object)null && ((UnitDefinition)component.definition).jsonKey == "P_MiniDrone1" && (Object)(object)spawningHangar != (Object)null && reverseSpawnJsons.Contains(spawningHangar.attachedUnit.definition.jsonKey))
			{
				rotation *= Quaternion.Euler(0f, 180f, 0f);
			}
		}
	}

	[HarmonyPatch(typeof(Airbase.Runway), "IsSuitable")]
	private static class RunwayIsSuitablePatch
	{
		private static void Prefix(ref RunwayQuery query)
		{
			if (Mathf.Approximately(query.LandingSpeed, 59.8765f))
			{
				query.LandingSpeed = 0f;
			}
		}
	}

	[HarmonyPatch(typeof(Aircraft), "SetGear", new Type[] { typeof(bool) })]
	private static class AircraftSetGearPatch
	{
		private static bool Prefix(Aircraft __instance, ref bool deployed)
		{
			if (!deployed || !AircraftLaunchBooster.IsSledAttached(__instance))
			{
				return true;
			}
			if ((int)__instance.gearState == 0)
			{
				deployed = false;
				return true;
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Pilot), "TakeGForceDamage")]
	private static class PilotTakeGForceDamagePatch
	{
		private static void Prefix(Pilot __instance, ref float sqrGForces)
		{
			if ((Object)(object)__instance.aircraft != (Object)null && ((UnitDefinition)__instance.aircraft.definition).jsonKey == "P_MiniDrone1")
			{
				sqrGForces /= 5f;
			}
		}
	}

	[HarmonyPatch(typeof(WeaponManager), "Fire")]
	private static class WeaponManagerFirePatch
	{
		private static bool Prefix(Aircraft ___aircraft)
		{
			return !AircraftLaunchBooster.IsSledAttached(___aircraft);
		}
	}

	[HarmonyPatch(typeof(WeaponManager), "FireGuns")]
	private static class WeaponManagerFireGunsPatch
	{
		private static bool Prefix(Aircraft ___aircraft)
		{
			return !AircraftLaunchBooster.IsSledAttached(___aircraft);
		}
	}

	[HarmonyPatch(typeof(Hardpoint), "SpringOpenBayDoors")]
	private static class HardpointSpringOpenBayDoorsPatch
	{
		private static bool Prefix(Hardpoint __instance)
		{
			WeaponMount weaponMount = __instance.GetMount().WeaponMount;
			return (Object)(object)weaponMount == (Object)null || weaponMount.jsonKey != "P_MiniDrone1_gunpod";
		}
	}

	[HarmonyPatch(typeof(FactionHQ), "DeployAIAircraft")]
	private static class AIAircraftLimitPatch
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			for (int i = 0; i < list.Count - 1; i++)
			{
				if (list[i].Calls(AccessTools.PropertyGetter(typeof(List<Aircraft>), "Count")) && list[i + 1].opcode == OpCodes.Conv_R4)
				{
					list[i].opcode = OpCodes.Call;
					list[i].operand = AccessTools.Method(typeof(AIAircraftLimitPatch), "Slots");
					list[i + 1].opcode = OpCodes.Nop;
					break;
				}
			}
			return list;
		}

		private static float Slots(List<Aircraft> aircraft)
		{
			float slots = 0f;
			foreach (Aircraft item in aircraft)
			{
				slots += ((Object)(object)item != (Object)null && (Object)(object)item.definition != (Object)null && ((UnitDefinition)item.definition).jsonKey == "P_MiniDrone1") ? 0.25f : 1f;
			}
			return slots;
		}
	}

	private const string AIRCRAFT_JSON = "P_MiniDrone1";

	private static readonly List<string> reverseSpawnJsons = new List<string> { "Destroyer1", "Frigate1" };

	private static readonly List<string> truckSpawnJsons = new List<string> { "revetment1", "Helipad" };
}
