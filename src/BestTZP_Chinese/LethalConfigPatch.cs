using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace BestTZPChinese;

internal static class LethalConfigPatch
{
	private readonly struct Entry
	{
		internal readonly string Section;

		internal readonly string Name;

		internal readonly string Description;

		internal Entry(string section, string name, string description)
		{
			Section = section;
			Name = name;
			Description = description;
		}
	}

	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly Dictionary<string, Entry> Map = new Dictionary<string, Entry>(StringComparer.Ordinal)
	{
		[Key("General", "Language")] = new Entry("常规", "语言（仅 HUD）", "只切换屏幕 HUD 上的文字：en = 英文，ch = 中文。配置文件与配置页文字始终是英文，完整汉化由独立插件提供。"),
		[Key("Visual", "Blur Strength")] = new Entry("画面", "模糊强度", "保留多少原版 TZP 醉酒后处理（模糊 / 景深 / 色差）。0 = 完全不糊，1 = 原版。加速、变音与移动手感不受影响。"),
		[Key("Visual", "Gas Overlay")] = new Entry("画面", "气体遮罩", "吸入 TZP 时屏幕上那层绿色气体的倍数。0 = 关掉遮罩，1 = 原版。"),
		[Key("Visual", "Clear Other Filters")] = new Entry("画面", "清除其它滤镜", "取消勾选（默认）：只削弱 TZP 的醉酒滤镜，受击反馈、恐惧、闪光、中毒、尸花、水下等其它屏幕效果保持原版。勾选：身上有醉酒效果时，这些其它后处理滤镜也一并清零。受击本身的 HUD 动画、护目镜裂纹和镜头抖动不属于后处理滤镜，始终不受影响。"),
		[Key("HUD", "Show Effect Timer")] = new Entry("HUD", "显示效果计时", "效果生效期间，在屏幕正上方显示剩余时间。"),
		[Key("HUD", "UI Scale")] = new Entry("HUD", "界面缩放", "效果面板的整体大小：1 = 默认，0.6 = 较小，2 = 较大；同时会随屏幕高度缩放。"),
		[Key("HUD", "Position X Percent")] = new Entry("HUD", "水平位置（百分比）", "面板中心的水平位置，按屏幕宽度百分比：50 = 居中，0 = 最左，100 = 最右。"),
		[Key("HUD", "Position Y Percent")] = new Entry("HUD", "垂直位置（百分比）", "面板距屏幕顶部的距离，按屏幕高度百分比。"),
		[Key("HUD", "Show Progress Bar")] = new Entry("HUD", "显示强度条", "在倒计时文字下方显示一条醉酒强度进度条。"),
		[Key("HUD", "Show Level Tag")] = new Entry("HUD", "显示等级标签", "在计时左侧显示当前醉酒等级（微醺 / 上头 / 眩晕 / 烂醉 / 极限）与实时百分比。"),
		[Key("Other", "Enable Voice Pitch")] = new Entry("其他", "启用变音效果", "醉酒变音：勾选 = 音高随醉酒效果逐步升高、退去时逐步回落，任何来源的醉酒效果都会触发（TZP、兴奋剂类道具、其他模组）；取消 = 完全没有变音。变音按客户端混音，只影响你自己听到的声音。"),
		[Key("Other", "Voice Pitch Strength")] = new Entry("其他", "变音强度", "醉酒变音倍率：1 = 原版，2 = 升高一倍，0 = 关闭。")
	};

	private static int _lastReportedCount = -1;

	public static void Prefix(object __0)
	{
		try
		{
			if (Plugin.Enabled == null || !Plugin.Enabled.Value || __0 == null)
			{
				return;
			}
			Type type = __0.GetType();
			object obj = type.GetField("ModInfo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(__0);
			if (!string.Equals(obj?.GetType().GetProperty("Guid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(obj) as string, "best.tzp", StringComparison.Ordinal) || !(type.GetField("ConfigItems", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(__0) is IList list))
			{
				return;
			}
			int num = 0;
			foreach (object item in list)
			{
				if (item == null)
				{
					continue;
				}
				Type type2 = item.GetType();
				object obj2 = type2.GetProperty("BaseConfigEntry", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(item);
				ConfigEntryBase val = (ConfigEntryBase)((obj2 is ConfigEntryBase) ? obj2 : null);
				object obj3 = type2.GetProperty("Options", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(item);
				if (val != null && obj3 != null)
				{
					ConfigDefinition definition = val.Definition;
					if (Map.TryGetValue(Key(definition.Section, definition.Key), out var value))
					{
						Set(obj3, "Section", value.Section);
						Set(obj3, "Name", value.Name);
						Set(obj3, "Description", value.Description);
						num++;
					}
				}
			}
			if (num != _lastReportedCount)
			{
				_lastReportedCount = num;
				ManualLogSource? log = Plugin.Log;
				if (log != null)
				{
					log.LogInfo($"Best TZP config panel localised: {num} entries in Chinese.");
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource? log2 = Plugin.Log;
			if (log2 != null)
			{
				log2.LogWarning(("Best TZP Chinese skipped this panel: " + ex.GetBaseException().Message));
			}
		}
	}

	private static void Set(object options, string property, string value)
	{
		PropertyInfo property2 = options.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property2 != null && property2.CanWrite)
		{
			property2.SetValue(options, value);
		}
	}

	private static string Key(string section, string key)
	{
		return section + "\0" + key;
	}
}
