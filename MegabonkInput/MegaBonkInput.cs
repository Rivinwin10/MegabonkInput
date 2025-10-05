using Assets.Scripts.Actors.Player;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace MegabonkInput
{
	[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
	public class MegabonkInput : BasePlugin {
		internal static KeybindCollection inputLayer_ExternalUI = new();
		internal static KeybindCollection inputLayer_Game = new();
		internal static KeybindCollection inputLayer_GameUI = new();
		private static KeybindCollection currentCollection = null;

		internal static new ManualLogSource Log;
		private static MainThreadDispatcher dispatcher;

		private static HWND windowHandle = (HWND)IntPtr.Zero;
		private static WNDPROC inputHandler = new(HandleInput);
		private static WNDPROC originalInputHandler;

		private static Harmony hooks;

		private static bool cursorPassthrough = true;

		// For next version, dear imgui support
		// private static readonly List<WNDPROC> externalInputHandlers = [];

		private static InputLayer currentLayer = InputLayer.Disabled;
		public static InputLayer CurrentLayer {
			get { return currentLayer; }
			set {
				if (!InputLayer.IsDefined(value)) return; // this should guard against combinations of flags, this field reflects a single layer
				if (currentLayer == value) return; // no change
				currentLayer = value;
				Log.LogInfo($"Input Layer ->  {currentLayer}");
				switch (currentLayer) {
					case InputLayer.ExternalUI:
						currentCollection = inputLayer_ExternalUI;
						cursorPassthrough = false;
						break;
					case InputLayer.Game:
						currentCollection = inputLayer_Game;
						cursorPassthrough = true;
						break;
					case InputLayer.GameUI:
						currentCollection = inputLayer_GameUI;
						cursorPassthrough = true;
						break;
					default:
						currentCollection = null;
						cursorPassthrough = false;
						break;
				}
			}
		}

		private static bool playerExists = false;
		public static bool PlayerExists {
			get { return playerExists; }
			set {
				if (playerExists == value) return;
				playerExists = value;
				CalculateCurrentLayer();
			}
		}

		private static bool inMainMenu = false;
		public static bool InMainMenu {
			get { return inMainMenu; }
			set {
				if (inMainMenu == value) return;
				inMainMenu = value;
				CalculateCurrentLayer();
			}
		}

		private static bool inPauseMenu = false;
		public static bool InPauseMenu {
			get { return inPauseMenu; }
			set {
				if (inPauseMenu == value) return;
				inPauseMenu = value;
				CalculateCurrentLayer();
			}
		}

		private static bool inChestMenu = false;
		public static bool InChestMenu {
			get { return inChestMenu; }
			set {
				if (inChestMenu == value) return;
				inChestMenu = value;
				CalculateCurrentLayer();
			}
		}

		private static bool inTransition = false;
		public static bool InTransition {
			get { return inTransition; }
			set {
				if (inTransition == value) return;
				inTransition = value;
				CalculateCurrentLayer();
			}
		}

		private static bool inExternalMenu = false;
		public static bool InExternalMenu {
			get { return inExternalMenu; }
			set {
				if (inExternalMenu == value) return;
				inExternalMenu = value;
				CalculateCurrentLayer();
			}
		}

		private static void CalculateCurrentLayer() {
			if (inExternalMenu) {
				CurrentLayer = InputLayer.ExternalUI;
			} else if (inMainMenu || inChestMenu || inTransition || inPauseMenu) {
				CurrentLayer = InputLayer.GameUI;
			} else if (playerExists) {
				CurrentLayer = InputLayer.Game;
			} else {
				CurrentLayer = InputLayer.Disabled;
			}
		}

		public override void Load() {
			// logging
			Log = base.Log;
			Log.LogInfo($"Loading plugin...");

			// patches
			hooks = new Harmony(MyPluginInfo.PLUGIN_GUID);
			TryPostHook(typeof(MainMenu), nameof(MainMenu.Start), typeof(MegabonkInput), nameof(MainMenuEntered));
			TryPostHook(typeof(MainMenu), nameof(MainMenu.OnDestroy), typeof(MegabonkInput), nameof(MainMenuExited));

			TryPostHook(typeof(PauseUi), nameof(PauseUi.OnEnable), typeof(MegabonkInput), nameof(PauseMenuEntered));
			TryPostHook(typeof(PauseUi), nameof(PauseUi.OnDisable), typeof(MegabonkInput), nameof(PauseMenuExited));

			TryPostHook(typeof(MyPlayer), nameof(MyPlayer.Start), typeof(MegabonkInput), nameof(PlayerCreated));
			TryPostHook(typeof(MyPlayer), nameof(MyPlayer.Spawn), typeof(MegabonkInput), nameof(PlayerCreated));
			TryPostHook(typeof(MyPlayer), nameof(MyPlayer.OnDestroy), typeof(MegabonkInput), nameof(PlayerDestroyed));
			TryPostHook(typeof(MyPlayer), nameof(MyPlayer.TeleportEnd), typeof(MegabonkInput), nameof(PlayerCreated));
			TryPostHook(typeof(MyPlayer), nameof(MyPlayer.TeleportPlayer), typeof(MegabonkInput), nameof(PlayerDestroyed));
			TryPostHook(typeof(MyPlayer), nameof(MyPlayer.OnPlayerDied), typeof(MegabonkInput), nameof(PlayerDestroyed));

			TryPostHook(typeof(TransitionUI), nameof(TransitionUI.StartTransition), typeof(MegabonkInput), nameof(TransitionEntered));
			TryPostHook(typeof(TransitionUI), nameof(TransitionUI.DoTransition), typeof(MegabonkInput), nameof(TransitionEntered));
			TryPostHook(typeof(TransitionUI), nameof(TransitionUI.EndTransition), typeof(MegabonkInput), nameof(TransitionExited));
			TryPostHook(typeof(TransitionUI), nameof(TransitionUI.StopTransition), typeof(MegabonkInput), nameof(TransitionExited));

			TryPostHook(typeof(LevelupScreen), nameof(ChestWindowUi.Open), typeof(MegabonkInput), nameof(RewardMenuEntered));
			TryPostHook(typeof(LevelupScreen), nameof(ChestWindowUi.OnClose), typeof(MegabonkInput), nameof(RewardMenuExited));
			TryPostHook(typeof(ChestWindowUi), nameof(ChestWindowUi.Open), typeof(MegabonkInput), nameof(RewardMenuEntered));
			TryPostHook(typeof(ChestWindowUi), nameof(ChestWindowUi.OnClose), typeof(MegabonkInput), nameof(RewardMenuExited));
			TryPostHook(typeof(EncounterUi), nameof(ChestWindowUi.Open), typeof(MegabonkInput), nameof(RewardMenuEntered));
			TryPostHook(typeof(EncounterUi), nameof(ChestWindowUi.OnClose), typeof(MegabonkInput), nameof(RewardMenuExited));
			TryPostHook(typeof(MicrowaveUi), nameof(ChestWindowUi.Open), typeof(MegabonkInput), nameof(RewardMenuEntered));
			TryPostHook(typeof(MicrowaveUi), nameof(ChestWindowUi.OnClose), typeof(MegabonkInput), nameof(RewardMenuExited));

			// register monobehaviours
			ClassInjector.RegisterTypeInIl2Cpp<MainThreadDispatcher>();

			// main thread dispatcher
			if (dispatcher is null) {
				GameObject dispatcherObject = new("InputDispatcher");
				GameObject.DontDestroyOnLoad(dispatcherObject);
				dispatcher = dispatcherObject.AddComponent<MainThreadDispatcher>();
			}

			// avoiding protected memory access errors
			IL2CPP.il2cpp_thread_attach(IL2CPP.il2cpp_domain_get());

			// hook input to the window
			HookInput();

			// Enable binds
			//CurrentLayer = InputLayer.GameUI;
		}

		private static void PlayerCreated() {
			PlayerExists = true;
		}
		private static void PlayerDestroyed() {
			PlayerExists = false;
		}

		private static void MainMenuEntered() {
			InMainMenu = true;
		}
		private static void MainMenuExited() {
			InMainMenu = false;
		}

		private static void TransitionEntered() {
			InTransition = true;
		}
		private static void TransitionExited() {
			InTransition = false;
		}

		private static void PauseMenuEntered() {
			InPauseMenu = true;
		}
		private static void PauseMenuExited() {
			InPauseMenu = false;
		}

		private static void RewardMenuEntered() {
			InChestMenu = true;
		}
		private static void RewardMenuExited() {
			InChestMenu = false;
		}

		private readonly BindingFlags allBindFlags = (BindingFlags)(-1);
		internal bool TryPostHook(Type targetType, string targetMethod, Type hookType, string hookMethod) {
			if (hooks is null) return false;
			try {
				MethodInfo newInfo = hooks.Patch(targetType.GetMethod(targetMethod, allBindFlags), null, new(hookType.GetMethod(hookMethod, allBindFlags)));
				if (newInfo is not null) {
					Log.LogInfo($"Hooked {targetType}.{targetMethod} with {hookType}.{hookMethod}");
				} else {
					Log.LogWarning($"Failed to hook {targetType}.{targetMethod} with {hookType}.{hookMethod}, newInfo is null");
				}
				return true;
			} catch (Exception ex) {
				Log.LogError($"Failed to hook {targetType}.{targetMethod} with {hookType}.{hookMethod}: {ex}");
				return false;
			}
		}

		private static unsafe void HookInput() {
			HWND foundWindowHandle = HWND.Null;
			uint currentProcessId = PInvoke.GetCurrentProcessId();

			PInvoke.EnumWindows((HWND hWnd, LPARAM lParam) => {
				uint processId;
				unsafe {
					uint* lpdwProcessIdPointer = &processId;
					PInvoke.GetWindowThreadProcessId(hWnd, lpdwProcessIdPointer);
				}
				if (processId == currentProcessId) {
					
					string windowName;
					fixed (char* buffer = new char[32]) {
						if (PInvoke.GetWindowText(hWnd, buffer, 32) == 0) {
							Log.LogError("Couldnt GetWindowText: " + Marshal.GetLastWin32Error());
							return true;
						}

						windowName = new string(buffer);
					}
					if (windowName == "Megabonk") {
						foundWindowHandle = hWnd;
						return false; // Stop enumeration
					}
				}
				return true; // Continue enumeration
			}, IntPtr.Zero);
			if (foundWindowHandle == HWND.Null) {
				Log.LogError("Couldn't find unity window handle for input hooking");
			} else {
				HookWindowInput(foundWindowHandle);
			}
		}

		private static unsafe void HookWindowInput(HWND newHandle) {
			if (newHandle == IntPtr.Zero) {
				return;
			}

			windowHandle = newHandle;
			unsafe {
				nint tempnewHandler = (nint)Marshal.GetFunctionPointerForDelegate(inputHandler);
				if (tempnewHandler == IntPtr.Zero) {
					Log.LogError("Failed to GetFunctionPointerForDelegate");
					Log.LogError(Marshal.GetLastWin32Error());
				}

				nint tempOrigHandler = PInvoke.SetWindowLongPtr(windowHandle, WINDOW_LONG_PTR_INDEX.GWLP_WNDPROC, tempnewHandler);
				if (tempOrigHandler == IntPtr.Zero) {
					Log.LogError("Failed to SetWindowLongPtr");
					Log.LogError(Marshal.GetLastWin32Error());
				}

				originalInputHandler = Marshal.GetDelegateForFunctionPointer<WNDPROC>(tempOrigHandler);
				if (originalInputHandler == null) {
					Log.LogError("Failed to return original wndproc");
					Log.LogError(Marshal.GetLastWin32Error());
				}
			}
		}

		private void Dispose() {
			PInvoke.SetWindowLongPtr(windowHandle, WINDOW_LONG_PTR_INDEX.GWLP_WNDPROC, (nint)Marshal.GetFunctionPointerForDelegate(originalInputHandler));
			windowHandle = HWND.Null;
			inputHandler = null;
			originalInputHandler = null;
		}

		private static uint tempMessageID = 0;
		private static Keymapping tempMap;
		private static bool actionHandled;
		internal static LRESULT HandleInput(HWND windowHandle, uint message, WPARAM wParam, LPARAM lParam) {
			// for next version, dear imgui support
			actionHandled = false;

			/*foreach (WNDPROC handler in externalInputHandlers) {
				PInvoke.CallWindowProc(handler, windowHandle, message, wParam, lParam);
			}*/

			if ((PressType)message != PressType.WM_KEYDOWN || (lParam & 0x40000000) == 0) { // the 30th bit of lParam indicates whether the button was held down and is repeating automatically when (message == WM_KEYDOWN)
				tempMessageID = (message << 16) ^ (uint)wParam; // simplified hash algorithm
				if (currentCollection?.TryGetValue(tempMessageID, out tempMap) ?? false) {
					foreach (Action action in tempMap.actionsArray) {
						actionHandled = true;
						MainThreadDispatcher.Enqueue(action); // actions are executed in FIFO order during the next Update event, this allows interacting with unity systems and monobehaviours inside the delegates
					}
				}
			}
			if (cursorPassthrough) {
				return PInvoke.CallWindowProc(originalInputHandler, windowHandle, message, wParam, lParam);
			} else {
				if (actionHandled) {
					return new LRESULT(0); // indicates message handled
				}
				return PInvoke.DefWindowProc(windowHandle, message, wParam, lParam); // default handler, pretty sure this allows windows to act on global shortcuts and stuff but havent really tested
			}
		}

		internal class MainThreadDispatcher : MonoBehaviour {
			public MainThreadDispatcher(IntPtr ptr) : base(ptr) { }

			private static readonly Queue<Action> _executionQueue = new();

			private static MainThreadDispatcher _instance;

			private void Awake() {
				_instance = this;
			}

			private void OnDestroy() {
				_instance = null;
				lock (_executionQueue) {
					_executionQueue.Clear();
				}
			}

			public void Update() {
				lock (_executionQueue) {
					while (_executionQueue.Count > 0) {
						_executionQueue.Dequeue().Invoke();
					}
				}
			}

			public static void Enqueue(IEnumerator action) {
				lock (_executionQueue) {
					_executionQueue.Enqueue(() =>
					{
						_instance.StartCoroutine(action.WrapToIl2Cpp());
					});
				}
			}

			public static void Enqueue(Action action) {
				Enqueue(ActionWrapper(action));
			}

			public static IEnumerator ActionWrapper(Action a) {
				a();
				yield return null;
			}
		}

	}
}
