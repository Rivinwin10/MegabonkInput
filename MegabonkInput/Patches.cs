using Assets.Scripts.Actors.Player;
using Assets.Scripts.UI.InGame.Rewards;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.Reflection;

namespace MegabonkInput {
	internal class Patches {
		private static Harmony hooks;
		private static bool initialized = false;
		private static readonly BindingFlags allBindFlags = (BindingFlags)(-1);
		private static ManualLogSource Log;

		public static void InitializeHooks() {
			if (initialized) {
				return;
			}
			hooks ??= new(MyPluginInfo.PLUGIN_GUID);
			Log ??= Logger.CreateLogSource(MyPluginInfo.PLUGIN_GUID + "Patches");
			Log.LogInfo("Patching...");

			TryPreHook(typeof(MainMenu), nameof(MainMenu.Start), typeof(Patches), nameof(MainMenu_Enabled));
			TryPreHook(typeof(MainMenu), nameof(MainMenu.OnDestroy), typeof(Patches), nameof(MainMenu_Disabled));

			TryPreHook(typeof(PauseUi), nameof(PauseUi.OnEnable), typeof(Patches), nameof(PauseMenu_Enabled));
			TryPreHook(typeof(PauseUi), nameof(PauseUi.OnDisable), typeof(Patches), nameof(PauseMenu_Disabled));

			TryPreHook(typeof(MyPlayer), nameof(MyPlayer.Start), typeof(Patches), nameof(Player_Enabled));
			TryPreHook(typeof(MyPlayer), nameof(MyPlayer.Spawn), typeof(Patches), nameof(Player_Enabled));
			TryPreHook(typeof(MyPlayer), nameof(MyPlayer.OnDestroy), typeof(Patches), nameof(Player_Disabled));
			TryPreHook(typeof(MyPlayer), nameof(MyPlayer.TeleportEnd), typeof(Patches), nameof(Player_Enabled));
			TryPreHook(typeof(MyPlayer), nameof(MyPlayer.TeleportPlayer), typeof(Patches), nameof(Player_Disabled));
			TryPreHook(typeof(MyPlayer), nameof(MyPlayer.OnPlayerDied), typeof(Patches), nameof(Player_Disabled));

			TryPreHook(typeof(TransitionUI), nameof(TransitionUI.StartTransition), typeof(Patches), nameof(InTransition_Enabled));
			TryPreHook(typeof(TransitionUI), nameof(TransitionUI.DoTransition), typeof(Patches), nameof(InTransition_Enabled));
			TryPreHook(typeof(TransitionUI), nameof(TransitionUI.EndTransition), typeof(Patches), nameof(InRewardMenu_Disabled));
			TryPreHook(typeof(TransitionUI), nameof(TransitionUI.StopTransition), typeof(Patches), nameof(InRewardMenu_Disabled));


			// This loop catches all derivatives of BaseEncounterWindow, of which there are currently 4 in the base game, it is intended to search other mod assemblies in order to increase compatability
			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()) {
				try {
					Type[] typesInAssembly = assembly.GetTypes();
					foreach (Type type in typesInAssembly) {
						if (type.IsClass && !type.IsAbstract && type.IsSubclassOf(typeof(BaseEncounterWindow))) {
							TryPreHook(type, type.GetMethod("Open").Name, typeof(Patches), nameof(RewardMenu_Enabled));
							TryPreHook(type, type.GetMethod("OnClose").Name, typeof(Patches), nameof(RewardMenu_Disabled));
						}
					}
				} catch { }
			}

			initialized = true;
			Log.LogInfo("Patched");
		}

		public void ReleaseHooks() {
			if (!initialized) {
				return;
			}
			Log.LogInfo("Unpatching...");
			hooks.UnpatchSelf();
			initialized = false;
			Log.LogInfo("Unpatched");
		}

		internal static bool TryPostHook(Type targetType, string targetMethod, Type hookType, string hookMethod) {
			if (hooks is null) return false;
			try {
				MethodInfo newInfo = hooks.Patch(targetType.GetMethod(targetMethod, allBindFlags), null, new(hookType.GetMethod(hookMethod, allBindFlags)));
				if (newInfo is not null) {
					//Log.LogInfo($"Hooked {targetType}.{targetMethod} with {hookType}.{hookMethod}");
				} else {
					Log.LogWarning($"Failed to hook {targetType}.{targetMethod} with {hookType}.{hookMethod}, newInfo is null");
				}
				return true;
			} catch (Exception ex) {
				Log.LogError($"Failed to hook {targetType}.{targetMethod} with {hookType}.{hookMethod}: {ex}");
				return false;
			}
		}

		internal static bool TryPreHook(Type targetType, string targetMethod, Type hookType, string hookMethod) {
			if (hooks is null) return false;
			try {
				MethodInfo newInfo = hooks.Patch(targetType.GetMethod(targetMethod, allBindFlags), new(hookType.GetMethod(hookMethod, allBindFlags)));
				if (newInfo is not null) {
					//Log.LogInfo($"Hooked {targetType}.{targetMethod} with {hookType}.{hookMethod}");
				} else {
					Log.LogWarning($"Failed to hook {targetType}.{targetMethod} with {hookType}.{hookMethod}, newInfo is null");
				}
				return true;
			} catch (Exception ex) {
				Log.LogError($"Failed to hook {targetType}.{targetMethod} with {hookType}.{hookMethod}: {ex}");
				return false;
			}
		}

		public static void MainMenu_Enabled() { MegabonkInput.inMainMenu.Value = true; }
		public static void MainMenu_Disabled() { MegabonkInput.inMainMenu.Value = false; }

		public static void PauseMenu_Enabled() { MegabonkInput.inPauseMenu.Value = true; }
		public static void PauseMenu_Disabled() { MegabonkInput.inPauseMenu.Value = false; }

		public static void Player_Enabled() { MegabonkInput.playerExists.Value = true; }
		public static void Player_Disabled() { MegabonkInput.playerExists.Value = false; }

		public static void RewardMenu_Enabled() { MegabonkInput.inRewardMenu.Value = true; }
		public static void RewardMenu_Disabled() { MegabonkInput.inRewardMenu.Value = false; }

		public static void InTransition_Enabled() { MegabonkInput.inTransition.Value = true; }
		public static void InRewardMenu_Disabled() { MegabonkInput.inTransition.Value = false; }
	}
}
