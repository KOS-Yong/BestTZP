using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace BestTZPChinese;

[BepInPlugin("best.tzp.chinese", "Best TZP Chinese", "1.1.0")]
[BepInDependency("best.tzp", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BaseUnityPlugin
{
	public const string PluginGuid = "best.tzp.chinese";

	public const string PluginName = "Best TZP Chinese";

	public const string PluginVersion = "1.1.0";

	internal const string TargetGuid = "best.tzp";

	internal static ManualLogSource? Log;

	internal static ConfigEntry<bool>? Enabled;

	private static Harmony? _harmony;

	private bool _retrying;

	private float _nextRetry;

	private int _retryCount;

	private void Awake()
	{
		Log = Logger;
		Enabled = Config.Bind<bool>("General", "Enable", true, "Translate the Best TZP entries inside the LethalConfig menu into Chinese. This only touches the config screen; the on-screen HUD language is controlled by Best TZP's own Language option.");
		if (!Enabled.Value)
		{
			Log.LogInfo("Best TZP Chinese is disabled in the config file.");
			return;
		}
		if (!TryInstall())
		{
			_retrying = true;
			_nextRetry = Time.time + 0.5f;
		}
		Enabled.SettingChanged += delegate
		{
			if (Enabled.Value && _harmony == null)
			{
				_retrying = true;
				_nextRetry = Time.time;
			}
		};
	}

	private void Update()
	{
		if (!_retrying || _harmony != null || Time.time < _nextRetry)
		{
			return;
		}
		_nextRetry = Time.time + 0.5f;
		if (++_retryCount > 60)
		{
			_retrying = false;
			ManualLogSource? log = Log;
			if (log != null)
			{
				log.LogWarning("LethalConfig never loaded; Best TZP Chinese stays idle. The config panel only exists with LethalConfig installed.");
			}
		}
		else if (TryInstall())
		{
			_retrying = false;
		}
	}

	private static bool TryInstall()
	{
		try
		{
			Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "LethalConfig");
			if (assembly == null)
			{
				return false;
			}
			Type type = assembly.GetType("LethalConfig.MonoBehaviours.ConfigList");
			MethodInfo methodInfo = ((type == null) ? null : AccessTools.Method(type, "LoadConfigsForMod"));
			if (methodInfo == null)
			{
				ManualLogSource? log = Log;
				if (log != null)
				{
					log.LogWarning("LethalConfig.MonoBehaviours.ConfigList.LoadConfigsForMod was not found; translation skipped.");
				}
				return true;
			}
			if (_harmony != null)
			{
				return true;
			}
			_harmony = new Harmony("best.tzp.chinese");
			_harmony.Patch(methodInfo, new HarmonyMethod(AccessTools.Method(typeof(LethalConfigPatch), "Prefix"))
			{
				priority = 200
			}, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			ManualLogSource? log2 = Log;
			if (log2 != null)
			{
				log2.LogInfo("Installed Best TZP Chinese translation hook (LethalConfig ConfigList.LoadConfigsForMod).");
			}
			return true;
		}
		catch (Exception arg)
		{
			ManualLogSource? log3 = Log;
			if (log3 != null)
			{
				log3.LogError($"Failed to install Best TZP Chinese hook: {arg}");
			}
			return true;
		}
	}
}
