using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Mirage;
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
			if ((Object)__instance != (Object)null && ((UnitDefinition)__instance.definition).jsonKey == "P_MiniDrone1" && ((Unit)__instance).radarAlt < ((UnitDefinition)__instance.definition).spawnOffset.y + 10f)
			{
				((Unit)__instance).radarAlt = ((UnitDefinition)__instance.definition).spawnOffset.y + 2f;
			}
		}
	}

	[HarmonyPatch(typeof(Spawner), "SpawnAircraft")]
	private static class SpawnerSpawnAircraftPatch
	{
		private static void Prefix(GameObject prefab, ref GlobalPosition globalPosition, ref Quaternion rotation, Hangar spawningHangar)
		{
			if ((Object)spawningHangar == (Object)null)
			{
				return;
			}
			Aircraft component = prefab.GetComponent<Aircraft>();
			if ((Object)component != (Object)null && IsHydra(component.definition))
			{
				Vector3 offset = SpawnOffset(spawningHangar);
				globalPosition += offset;
				rotation *= SpawnRotation(spawningHangar);
			}
		}
	}

	[HarmonyPatch(typeof(Aircraft), "OnStartClient")]
	private static class AircraftOnStartClientPatch
	{
		private static void Postfix(Aircraft __instance)
		{
			if (!IsHydra(__instance.definition))
			{
				return;
			}
			AircraftLaunchBooster.RememberSpawnHangar(__instance);
			Hangar hangar = __instance.NetworkspawningHangar;
			if (!((NetworkBehaviour)__instance).IsServer && (Object)hangar != (Object)null)
			{
				Transform spawnTransform = hangar.GetSpawnTransform();
				Vector3 position = spawnTransform.position + spawnTransform.up * ((UnitDefinition)__instance.definition).spawnOffset.y + spawnTransform.forward * ((UnitDefinition)__instance.definition).spawnOffset.z + SpawnOffset(hangar);
				Quaternion rotation = spawnTransform.rotation * Quaternion.Euler(__instance.definition.restRotation) * SpawnRotation(hangar);
				((Component)__instance).transform.SetPositionAndRotation(position, rotation);
				((Unit)__instance).rb.MovePosition(position);
				((Unit)__instance).rb.MoveRotation(rotation);
			}
		}
	}

	private static bool IsHydra(AircraftDefinition definition)
	{
		if ((Object)definition != (Object)null)
		{
			return ((UnitDefinition)definition).jsonKey == "P_MiniDrone1";
		}
		return false;
	}

	private static string HangarKey(Hangar hangar)
	{
		return hangar.attachedUnit?.definition?.jsonKey;
	}

	private static Vector3 SpawnOffset(Hangar hangar)
	{
		if (truckSpawnJsons.Contains(HangarKey(hangar)))
		{
			return hangar.GetSpawnTransform().up * 1.7f;
		}
		return Vector3.zero;
	}

	private static Quaternion SpawnRotation(Hangar hangar)
	{
		if (reverseSpawnJsons.Contains(HangarKey(hangar)))
		{
			return Quaternion.Euler(0f, 180f, 0f);
		}
		return Quaternion.identity;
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

	[HarmonyPatch(typeof(AIPilotTaxiState), "EnterState")]
	private static class AIPilotTaxiStateEnterStatePatch
	{
		private static void Postfix(AIPilotTaxiState __instance, Pilot pilot)
		{
			if ((Object)pilot.aircraft != (Object)null && ((UnitDefinition)pilot.aircraft.definition).jsonKey == "P_MiniDrone1" && pilot.flightInfo.HasTakenOff)
			{
				__instance.disembarking = true;
			}
		}
	}

	[HarmonyPatch(typeof(Pilot), "TakeGForceDamage")]
	private static class PilotTakeGForceDamagePatch
	{
		private static void Prefix(Pilot __instance, ref float sqrGForces)
		{
			if ((Object)__instance.aircraft != (Object)null && ((UnitDefinition)__instance.aircraft.definition).jsonKey == "P_MiniDrone1")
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

	[HarmonyPatch(typeof(FactionHQ), "DeployAIAircraft")]
	private static class AIAircraftLimitPatch
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			for (int i = 0; i < list.Count - 1; i++)
			{
				if (CodeInstructionExtensions.Calls(list[i], AccessTools.PropertyGetter(typeof(List<Aircraft>), "Count")) && list[i + 1].opcode == OpCodes.Conv_R4)
				{
					list[i].opcode = OpCodes.Call;
					list[i].operand = AccessTools.Method(typeof(AIAircraftLimitPatch), "Slots", (Type[])null, (Type[])null);
					list[i + 1].opcode = OpCodes.Nop;
					break;
				}
			}
			return list;
		}

		private static float Slots(List<Aircraft> aircraft)
		{
			float num = 0f;
			foreach (Aircraft item in aircraft)
			{
				num += (((Object)item != (Object)null && (Object)item.definition != (Object)null && ((UnitDefinition)item.definition).jsonKey == "P_MiniDrone1") ? 0.25f : 1f);
			}
			return num;
		}
	}

	private const string AIRCRAFT_JSON = "P_MiniDrone1";

	private static readonly List<string> reverseSpawnJsons = new List<string> { "Destroyer1", "Frigate1" };

	private static readonly List<string> truckSpawnJsons = new List<string> { "revetment1", "Helipad" };
}
