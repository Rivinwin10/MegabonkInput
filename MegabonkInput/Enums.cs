using System;

namespace MegabonkInput {
	[Flags]
	public enum InputLayer {
		// Actions will be triggered selectivly based on their ActiveLayers property/field when:
		Disabled = 1,   //
		ExternalUI = 2, //  input would be allowed in the base game but is being blocked by plugins
		Game = 4,       //  the user has control of the player character
		GameUI = 8,     //  the mouse is expected to be active in the base game
	}


	// The below are somewhat limited compared to the full Microsoft list in order to discourage edge cases that would be hard to cover and increase readability by other modders
	// Can easily be expanded to include mouse inputs, touch screens, on-screenboards, menu bar events, etc.
	public enum PressType : uint {
		KEYDOWN =		0x00000100,
		KEYUP =			0x00000101,

		Mask = KEYDOWN | KEYUP,
	}

	public enum VirtualKey : uint {
		LMOUSE = 0x01, //	Left mouse button
		RMOUSE = 0x02, //	Right mouse button
		MMOUSE = 0x04, //	Middle mouse button
		XMOUSE1 = 0x05, //	X1 mouse button (5 button mouse #4)
		XMOUSE2 = 0x06, //	X2 mouse button (5 button mouse #5)

		BACK = 0x08, //		Backspace
		TAB = 0x09, //		Tab
		CLEAR = 0x0C, //	Clear
		RETURN = 0x0D, //	Enter
		SHIFT = 0x10, //	Shift
		CONTROL = 0x11, //	Ctrl
		MENU = 0x12, //		Alt
		PAUSE = 0x13, //	Pause

		SPACE = 0x20, //	Spacebar
		PRIOR = 0x21, //	Page up
		NEXT = 0x22, //		Page down
		END = 0x23, //		End
		HOME = 0x24, //		Home
		LEFT = 0x25, //		Left arrow
		UP = 0x26, //		Up arrow
		RIGHT = 0x27, //	Right arrow
		DOWN = 0x28, //		Down arrow
		SELECT = 0x29, //	Select
		PRINT = 0x2A, //	Print
		EXECUTE = 0x2B, //	Execute
		SNAPSHOT = 0x2C, //	Print screen
		INSERT = 0x2D, //	Insert
		DELETE = 0x2E, //	Delete
		HELP = 0x2F, //		Help

		_0 = 0x30, //	0
		_1 = 0x31, //	1
		_2 = 0x32, //	2
		_3 = 0x33, //	3
		_4 = 0x34, //	4
		_5 = 0x35, //	5
		_6 = 0x36, //	6
		_7 = 0x37, //	7
		_8 = 0x38, //	8
		_9 = 0x39, //	9

		A = 0x41, //	A
		B = 0x42, //	B
		C = 0x43, //	C
		D = 0x44, //	D
		E = 0x45, //	E
		F = 0x46, //	F
		G = 0x47, //	G
		H = 0x48, //	H
		I = 0x49, //	I
		J = 0x4A, //	J
		K = 0x4B, //	K
		L = 0x4C, //	L
		M = 0x4D, //	M
		N = 0x4E, //	N
		O = 0x4F, //	O
		P = 0x50, //	P
		Q = 0x51, //	Q
		R = 0x52, //	R
		S = 0x53, //	S
		T = 0x54, //	T
		U = 0x55, //	U
		V = 0x56, //	V
		W = 0x57, //	W
		X = 0x58, //	X
		Y = 0x59, //	Y
		Z = 0x5A, //	Z

		NUMPAD0 = 0x60, //	Numericpad 0
		NUMPAD1 = 0x61, //	Numericpad 1
		NUMPAD2 = 0x62, //	Numericpad 2
		NUMPAD3 = 0x63, //	Numericpad 3
		NUMPAD4 = 0x64, //	Numericpad 4
		NUMPAD5 = 0x65, //	Numericpad 5
		NUMPAD6 = 0x66, //	Numericpad 6
		NUMPAD7 = 0x67, //	Numericpad 7
		NUMPAD8 = 0x68, //	Numericpad 8
		NUMPAD9 = 0x69, //	Numericpad 9
		MULTIPLY = 0x6A, //	Multiply
		ADD = 0x6B, //		Add
		SEPARATOR = 0x6C, //	Separator
		SUBTRACT = 0x6D, //	Subtract
		DECIMAL = 0x6E, //	Decimal
		DIVIDE = 0x6F, //	Divide

		F1 = 0x70, //	F1
		F2 = 0x71, //	F2
		F3 = 0x72, //	F3
		F4 = 0x73, //	F4
		F5 = 0x74, //	F5
		F6 = 0x75, //	F6
		F7 = 0x76, //	F7
		F8 = 0x77, //	F8
		F9 = 0x78, //	F9
		F10 = 0x79, //	F10
		F11 = 0x7A, //	F11
		F12 = 0x7B, //	F12

		LSHIFT = 0xA0, //	Left Shift
		RSHIFT = 0xA1, //	Right Shift
		LCONTROL = 0xA2, //	Left Ctrl
		RCONTROL = 0xA3, //	Right Ctrl
		LMENU = 0xA4, //	Left Alt
		RMENU = 0xA5, //	Right Alt

		OEM_1 = 0xBA, //		Semiсolon and Colon
		OEM_PLUS = 0xBB, //		Equals and Plus
		OEM_COMMA = 0xBC, //	Comma and Less Than
		OEM_MINUS = 0xBD, //	Dash and Underscore
		OEM_PERIOD = 0xBE, //	Period and Greater Than
		OEM_2 = 0xBF, //		Forward Slash and Question Mark
		OEM_3 = 0xC0, //		Grave Accent and Tilde

		GAMEPAD_A = 0xC3, // Gamepad A button
		GAMEPAD_B = 0xC4, // Gamepad B button
		GAMEPAD_X = 0xC5, // Gamepad X button
		GAMEPAD_Y = 0xC6, // Gamepad Y button
		GAMEPAD_RIGHT_SHOULDER = 0xC7, // Gamepad Right Shoulder button
		GAMEPAD_LEFT_SHOULDER = 0xC8, // Gamepad Left Shoulder button
		GAMEPAD_LEFT_TRIGGER = 0xC9, // Gamepad Left Trigger button
		GAMEPAD_RIGHT_TRIGGER = 0xCA, // Gamepad Right Trigger button
		GAMEPAD_DPAD_UP = 0xCB, // Gamepad D-pad Up button
		GAMEPAD_DPAD_DOWN = 0xCC, // Gamepad D-pad Down button
		GAMEPAD_DPAD_LEFT = 0xCD, // Gamepad D-pad Left button
		GAMEPAD_DPAD_RIGHT = 0xCE, // Gamepad D-pad Right button
		GAMEPAD_MENU = 0xCF, // Gamepad Menu/Start button
		GAMEPAD_VIEW = 0xD0, // Gamepad View/Back button
		GAMEPAD_LEFT_THUMBSTICK_BUTTON = 0xD1, // Gamepad Left Thumbstick button
		GAMEPAD_RIGHT_THUMBSTICK_BUTTON = 0xD2, // Gamepad Right Thumbstick button
		GAMEPAD_LEFT_THUMBSTICK_UP = 0xD3, // Gamepad Left Thumbstick up
		GAMEPAD_LEFT_THUMBSTICK_DOWN = 0xD4, // Gamepad Left Thumbstick down
		GAMEPAD_LEFT_THUMBSTICK_RIGHT = 0xD5, // Gamepad Left Thumbstick right
		GAMEPAD_LEFT_THUMBSTICK_LEFT = 0xD6, // Gamepad Left Thumbstick left
		GAMEPAD_RIGHT_THUMBSTICK_UP = 0xD7, // Gamepad Right Thumbstick up
		GAMEPAD_RIGHT_THUMBSTICK_DOWN = 0xD8, // Gamepad Right Thumbstick down
		GAMEPAD_RIGHT_THUMBSTICK_RIGHT = 0xD9, // Gamepad Right Thumbstick right
		GAMEPAD_RIGHT_THUMBSTICK_LEFT = 0xDA, // Gamepad Right Thumbstick left

		Mask = 0xFF,
	}
}
