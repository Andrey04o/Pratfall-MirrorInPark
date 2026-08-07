using System;
using Godot;

public static class ModEntry
{
	private static MirrorPlacer _placer;
	private static LocalBodyReveal _reveal;
	private static MirrorConfigLink _configLink;

	public static void ModInit()
	{
		try
		{
			GD.Print($"[MirrorInLobby] loading against game version {Game.Version.GetVersion()}");

			if (!GodotObject.IsInstanceValid(Game.RootNode))
			{
				GD.PrintErr("[MirrorInLobby] no root node, mirror not attached");
				return;
			}

			_placer = new MirrorPlacer { Name = "MirrorPlacer" };
			Game.RootNode.AddChild(_placer);

			_reveal = new LocalBodyReveal { Name = "LocalBodyReveal" };
			Game.RootNode.AddChild(_reveal);

			_configLink = new MirrorConfigLink { Name = "MirrorConfigLink" };
			_configLink.Setup(_placer);
			Game.RootNode.AddChild(_configLink);
		}
		catch (Exception e)
		{
			GD.PrintErr($"[MirrorInLobby] ModInit failed: {e}");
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

			if (GodotObject.IsInstanceValid(_configLink))
			{
				_configLink.QueueFree();
			}
			_configLink = null;

			GD.Print("[MirrorInLobby] unloaded");
		}
		catch (Exception e)
		{
			GD.PrintErr($"[MirrorInLobby] ModDestroy failed: {e}");
		}
	}
}
