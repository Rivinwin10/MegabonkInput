using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Utils.Collections;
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

		private static InputLayer currentLayer = InputLayer.Disabled;
		public static InputLayer CurrentLayer {
			get { return currentLayer; }
			set {
				if (!InputLayer.IsDefined(value)) return; // should guard against combinations of flags, this field reflects a single layer
				currentLayer = value;
				switch (currentLayer) {
					case InputLayer.ExternalUI:
						currentCollection = inputLayer_ExternalUI;
						break;
					case InputLayer.Game:
						currentCollection = inputLayer_Game;
						break;
					case InputLayer.GameUI:
						currentCollection = inputLayer_GameUI;
						break;
					default:
						currentCollection = null;
						break;
				}
			}
		}

		private static KeybindCollection currentCollection = null;

		internal static new ManualLogSource Log;
		private static MainThreadDispatcher dispatcher;

		private static HWND windowHandle = (HWND)IntPtr.Zero;
		private static WNDPROC inputHandler = new(HandleInput);
		private static WNDPROC originalInputHandler;

		private static readonly List<WNDPROC> externalInputHandlers = [];

		private static bool cursorPassthrough = true;
		public static bool CursorPassthrough {
			get {
				return cursorPassthrough;
			}
			set {
				if (cursorPassthrough == value) return;
				cursorPassthrough = value;
			}
		}

		public override void Load() {
			// logging
			Log = base.Log;
			Log.LogInfo($"Loading plugin...");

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
			CurrentLayer = InputLayer.GameUI;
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

		internal static LRESULT HandleInput(HWND windowHandle, uint message, WPARAM wParam, LPARAM lParam) {
			foreach (WNDPROC handler in externalInputHandlers) {
				PInvoke.CallWindowProc(handler, windowHandle, message, wParam, lParam);
			}

			if ((PressType)message != PressType.WM_KEYDOWN || (lParam & 0x40000000) == 0) { // the 30th bit of lParam indicates whether the button was held down and is repeating automatically when (message == WM_KEYDOWN)
				uint messageID = (message << 16) ^ (uint)wParam;
				Keymapping tempMap;
				if (currentCollection?.TryGetValue(messageID, out tempMap) ?? false) {
					foreach (Action action in tempMap.actionsArray) {
						MainThreadDispatcher.Enqueue(action); // Enqueue actions are executed in FIFO order during the next Update event, this allows interacting with unity systems and monobehaviours inside the delegates
					}
				}
			}
			return PInvoke.CallWindowProc(originalInputHandler, windowHandle, message, wParam, lParam);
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
