using System;

namespace MegabonkInput {
	public class Control<T> {
		public event EventHandler<ValueChangedEventArgs<T>> OnValueChanged;

		private T _value;
		public T Value {
			get { return _value; }
			set {
				if (value.Equals(_value)) return;
				T oldValue = _value;
				_value = value;
				OnValueChanged?.Invoke(this, new(oldValue, _value));
			}
		}

		public Control(EventHandler<ValueChangedEventArgs<T>> newOnChange, T defaultValue = default) {
			Value = defaultValue;
			OnValueChanged += newOnChange;
		}
	}

	public class ValueChangedEventArgs<T> : EventArgs {
		public T OldValue { get; }
		public T NewValue { get; }

		public ValueChangedEventArgs(T oldValue, T newValue) {
			OldValue = oldValue;
			NewValue = newValue;
		}
	}
}
