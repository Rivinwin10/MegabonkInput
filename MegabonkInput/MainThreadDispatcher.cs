using BepInEx.Unity.IL2CPP.Utils.Collections;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MegabonkInput {
	public class MainThreadDispatcher : MonoBehaviour {
		public MainThreadDispatcher(IntPtr ptr) : base(ptr) { }

		private static readonly Queue<Action> _executionQueue = new();
		private static MainThreadDispatcher _instance;

		public static bool isReady { get; private set; } // can be used externally to determine if the object has been created yet. if not just wait a frame, this plugin creates the _instance during Plugin.Load()

		private void Awake() {
			_instance = this;
			isReady = true;
		}

		private void OnDestroy() {
			isReady = false;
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

		public static void Enqueue<T>(Action<T> action, T arg) {
			Enqueue(ActionWrapper<T>(action, arg));
		}

		public static IEnumerator ActionWrapper(Action a) {
			a();
			yield return null;
		}

		public static IEnumerator ActionWrapper<T>(Action<T> a, T arg) {
			a(arg);
			yield return null;
		}
	}
}
