using Godot;
using UniversalModConfigIntegration;

public partial class MirrorConfigLink : Node
{
	private const string ModId = "andrey04o.mirror-in-lobby";
	private const float RetrySeconds = 2f;

	private UniversalConfigRegistration _registration;
	private float _sinceTry = RetrySeconds;
	private bool _announced;

	public void Setup(MirrorPlacer placer)
	{
		_registration = new UniversalConfigRegistration(
			ModId,
			"Mirror in Lobby",
			"1.0.0",
			"A full length mirror in the hub so you can see your character.",
			new MirrorConfig(placer));
	}

	public override void _Process(double delta)
	{
		if (_registration == null || _registration.IsRegistered)
		{
			return;
		}

		_sinceTry += (float)delta;
		if (_sinceTry < RetrySeconds)
		{
			return;
		}

		_sinceTry = 0f;

		if (_registration.TryRegister())
		{
			GD.Print("[MirrorInLobby] registered with Universal Mod Config Menu");
			return;
		}

		if (!_announced)
		{
			_announced = true;
			GD.Print($"[MirrorInLobby] config menu not available ({_registration.LastError})");
		}
	}

	public override void _ExitTree()
	{
		_registration?.Unregister();
		_registration = null;
	}
}
