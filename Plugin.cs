using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace Hydra;

[BepInPlugin("com.minec.Hydra", "Hydra", "1.1.0")]
public class Plugin : BaseUnityPlugin
{
	internal static ManualLogSource Log;

	private void Awake()
	{
		Log = Logger;
		new Harmony("com.minec.Hydra").PatchAll();
		Log.LogInfo((object)"Hydra v1.1.0 loaded!");
	}
}
