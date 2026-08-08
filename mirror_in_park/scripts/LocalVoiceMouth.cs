using Godot;

public partial class LocalVoiceMouth : Node
{
	private MirrorPlacer _placer;
	private bool _enabled;

	public void Setup(MirrorPlacer placer)
	{
		_placer = placer;
	}

	public override void _Ready()
	{
		ProcessPriority = 450;
	}

	public override void _ExitTree()
	{
		Release();
	}

	public override void _Process(double delta)
	{
		if (EditorOpen())
		{
			_enabled = false;
			return;
		}

		bool wanted = GodotObject.IsInstanceValid(_placer)
			&& _placer.MirrorActive
			&& GodotObject.IsInstanceValid(Player.LocalPlayer);

		if (wanted == _enabled)
		{
			return;
		}

		_enabled = wanted;
		Network.VoiceManager.EnableLocalVoicePlayerComponentUpdate = wanted;
		GD.Print($"[MirrorInPark] local mouth animation {(wanted ? "enabled" : "disabled")}");
	}

	private void Release()
	{
		if (!_enabled)
		{
			return;
		}

		_enabled = false;

		if (!EditorOpen())
		{
			Network.VoiceManager.EnableLocalVoicePlayerComponentUpdate = false;
		}
	}

	private static bool EditorOpen()
	{
		CharacterEditorUIController editor = CharacterEditorUIController.Instance;
		return GodotObject.IsInstanceValid(editor) && editor.IsVisible();
	}
}
