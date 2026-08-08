using System;
using Godot;

public partial class MirrorPlacer : Node
{
	private const string ParkName = "hub";
	private const string SavePath = "user://mirror_in_park.cfg";

	private static readonly bool DebugKeys = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--mirror-debug") >= 0;

	private const float MoveSpeed = 0.6f;
	private const float TurnSpeed = 0.9f;
	private const float SizeSpeed = 0.6f;

	private Mirror3D _mirror;
	private Node3D _level;
	private Vector3 _position = new Vector3(3.5937746f, 3.445731f, 8.947283f);
	private float _yaw = -0.005055666f;
	private Vector2 _size = new Vector2(6.0962305f, 2.7948763f);
	private bool _placed;
	private bool _loaded = true;
	private bool _snapHeld;
	private bool _printHeld;
	private bool _sawManager;

	public bool MirrorActive => GodotObject.IsInstanceValid(_mirror) && _mirror.Active;

	public void ApplyConfig()
	{
		MirrorSettings.Save();

		if (GodotObject.IsInstanceValid(_mirror))
		{
			_mirror.Visible = MirrorSettings.Visible && _placed;
		}
	}

	public override void _Ready()
	{
		ProcessPriority = 500;
		MirrorSettings.Load();
		Load();
		GD.Print(DebugKeys
			? "[MirrorInPark] placer ready, numpad 0 spawns the mirror in front of you"
			: "[MirrorInPark] placer ready (launch with --mirror-debug for placement keys)");
	}

	public override void _ExitTree()
	{
		if (GodotObject.IsInstanceValid(_mirror))
		{
			_mirror.QueueFree();
		}
	}

	public override void _Process(double delta)
	{
		TrackLevel();
		HandleKeys((float)delta);

		if (GodotObject.IsInstanceValid(_mirror) && !_placed)
		{
			SnapToPlayer();
		}
	}

	private void TrackLevel()
	{
		LevelManager manager = LevelManager.Instance;
		if (!GodotObject.IsInstanceValid(manager))
		{
			return;
		}

		if (!_sawManager)
		{
			_sawManager = true;
			GD.Print("[MirrorInPark] level manager available");
		}

		Node3D level = FindLevelRoot(manager);
		if (level == _level)
		{
			return;
		}

		_level = level;
		_mirror = null;

		if (level == null)
		{
			return;
		}

		GD.Print($"[MirrorInPark] level '{level.Name}' loaded (index {manager.CurrentLevelIndex})");

		if (level.Name.ToString().Contains(ParkName, StringComparison.OrdinalIgnoreCase))
		{
			Spawn();
		}
		else
		{
			GD.Print($"[MirrorInPark] not the park, skipping (expected a name containing '{ParkName}')");
		}
	}

	private static Node3D FindLevelRoot(LevelManager manager)
	{
		if (!GodotObject.IsInstanceValid(manager.WorldRoot))
		{
			return null;
		}

		for (int i = manager.WorldRoot.GetChildCount() - 1; i >= 0; i--)
		{
			if (manager.WorldRoot.GetChild(i) is Node3D level)
			{
				return level;
			}
		}

		return null;
	}

	private void Spawn()
	{
		if (!GodotObject.IsInstanceValid(_level))
		{
			GD.Print("[MirrorInPark] no level loaded, cannot spawn the mirror");
			return;
		}

		if (GodotObject.IsInstanceValid(_mirror))
		{
			return;
		}

		_mirror = new Mirror3D { Name = "LobbyMirror", Size = _size };
		_level.AddChild(_mirror);

		if (_loaded)
		{
			_placed = true;
			Apply();
			_mirror.Visible = MirrorSettings.Visible;
			GD.Print($"[MirrorInPark] mirror restored at {_position} yaw {Mathf.RadToDeg(_yaw):F1}");
		}
		else
		{
			_placed = false;
			_mirror.Visible = false;
			GD.Print("[MirrorInPark] mirror created, waiting for the local player to place it");
		}
	}

	private void SnapToPlayer()
	{
		Player player = Player.LocalPlayer;
		if (!GodotObject.IsInstanceValid(player) || !GodotObject.IsInstanceValid(player.Camera))
		{
			return;
		}

		Camera3D camera = player.Camera;
		float yaw = camera.GlobalRotation.Y;
		Vector3 forward = Vector3.Forward.Rotated(Vector3.Up, yaw);
		Vector3 target = camera.GlobalPosition + forward * 2.5f;
		target.Y = player.GlobalPosition.Y + _size.Y * 0.5f;

		_position = _level.ToLocal(target);
		_yaw = Mathf.Wrap(yaw + Mathf.Pi, -Mathf.Pi, Mathf.Pi);
		_placed = true;
		_mirror.Visible = true;

		Apply();
		GD.Print($"[MirrorInPark] mirror placed at {_position} yaw {Mathf.RadToDeg(_yaw):F1}");
	}

	private void HandleKeys(float delta)
	{
		if (!DebugKeys)
		{
			return;
		}

		bool snap = Input.IsPhysicalKeyPressed(Key.Kp0) || Input.IsPhysicalKeyPressed(Key.Key0);
		if (snap && !_snapHeld)
		{
			if (!GodotObject.IsInstanceValid(_mirror))
			{
				Spawn();
			}
			_placed = false;
		}
		_snapHeld = snap;

		if (!GodotObject.IsInstanceValid(_mirror) || !_placed)
		{
			return;
		}

		Vector3 move = Vector3.Zero;

		if (Input.IsPhysicalKeyPressed(Key.Kp8)) move.Z -= 1f;
		if (Input.IsPhysicalKeyPressed(Key.Kp2)) move.Z += 1f;
		if (Input.IsPhysicalKeyPressed(Key.Kp4)) move.X -= 1f;
		if (Input.IsPhysicalKeyPressed(Key.Kp6)) move.X += 1f;
		if (Input.IsPhysicalKeyPressed(Key.Kp7)) move.Y += 1f;
		if (Input.IsPhysicalKeyPressed(Key.Kp9)) move.Y -= 1f;

		if (move != Vector3.Zero)
		{
			_position += Basis.FromEuler(new Vector3(0f, _yaw, 0f)) * move * MoveSpeed * delta;
		}

		if (Input.IsPhysicalKeyPressed(Key.Kp1)) _yaw -= TurnSpeed * delta;
		if (Input.IsPhysicalKeyPressed(Key.Kp3)) _yaw += TurnSpeed * delta;

		if (Input.IsPhysicalKeyPressed(Key.KpAdd)) _size.Y += SizeSpeed * delta;
		if (Input.IsPhysicalKeyPressed(Key.KpSubtract)) _size.Y -= SizeSpeed * delta;
		if (Input.IsPhysicalKeyPressed(Key.KpMultiply)) _size.X += SizeSpeed * delta;
		if (Input.IsPhysicalKeyPressed(Key.KpDivide)) _size.X -= SizeSpeed * delta;
		_size = new Vector2(Mathf.Max(_size.X, 0.2f), Mathf.Max(_size.Y, 0.2f));

		bool print = Input.IsPhysicalKeyPressed(Key.Kp5);
		if (print && !_printHeld)
		{
			Save();
			GD.Print($"[MirrorInPark] position {_position} yaw {Mathf.RadToDeg(_yaw):F1} size {_size}");
		}
		_printHeld = print;

		Apply();
	}

	private void Apply()
	{
		_mirror.Size = _size;
		_mirror.Transform = new Transform3D(Basis.FromEuler(new Vector3(0f, _yaw, 0f)), _position);
	}

	private void Save()
	{
		ConfigFile config = new ConfigFile();
		config.SetValue("mirror", "position", _position);
		config.SetValue("mirror", "yaw", _yaw);
		config.SetValue("mirror", "size", _size);
		config.Save(SavePath);
		_loaded = true;
		GD.Print($"[MirrorInPark] saved to {ProjectSettings.GlobalizePath(SavePath)}");
	}

	private void Load()
	{
		ConfigFile config = new ConfigFile();
		if (config.Load(SavePath) != Error.Ok)
		{
			return;
		}

		_position = config.GetValue("mirror", "position", _position).AsVector3();
		_yaw = (float)config.GetValue("mirror", "yaw", _yaw).AsDouble();
		_size = config.GetValue("mirror", "size", _size).AsVector2();
		_loaded = true;
	}
}
