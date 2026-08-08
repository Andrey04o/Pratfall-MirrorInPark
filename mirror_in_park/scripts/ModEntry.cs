using System;
using Godot;

public static class ModEntry
{
	private static MirrorPlacer _placer;
	private static LocalBodyReveal _reveal;
	private static LocalVoiceMouth _mouth;
	private static MirrorConfigLink _configLink;

	public static void ModInit()
	{
		try
		{
			GD.Print($"[MirrorInPark] loading against game version {Game.Version.GetVersion()}");

			if (!GodotObject.IsInstanceValid(Game.RootNode))
			{
				GD.PrintErr("[MirrorInPark] no root node, mirror not attached");
				return;
			}

			_placer = new MirrorPlacer { Name = "MirrorPlacer" };
			Game.RootNode.AddChild(_placer);

			_reveal = new LocalBodyReveal { Name = "LocalBodyReveal" };
			Game.RootNode.AddChild(_reveal);

			_mouth = new LocalVoiceMouth { Name = "LocalVoiceMouth" };
			_mouth.Setup(_placer);
			Game.RootNode.AddChild(_mouth);

			_configLink = new MirrorConfigLink { Name = "MirrorConfigLink" };
			_configLink.Setup(_placer);
			Game.RootNode.AddChild(_configLink);
		}
		catch (Exception e)
		{
			GD.PrintErr($"[MirrorInPark] ModInit failed: {e}");
		}
	}

	public static void ModDestroy()
	{
		try
		{
			if (GodotObject.IsInstanceValid(_placer))
			{
				_placer.QueueFree();
			}
			_placer = null;

			if (GodotObject.IsInstanceValid(_reveal))
			{
				_reveal.QueueFree();
			}
			_reveal = null;

			if (GodotObject.IsInstanceValid(_mouth))
			{
				_mouth.QueueFree();
			}
			_mouth = null;

			if (GodotObject.IsInstanceValid(_configLink))
			{
				_configLink.QueueFree();
			}
			_configLink = null;

			GD.Print("[MirrorInPark] unloaded");
		}
		catch (Exception e)
		{
			GD.PrintErr($"[MirrorInPark] ModDestroy failed: {e}");
		}
	}
}
