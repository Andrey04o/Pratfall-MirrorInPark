using System.Collections.Generic;
using Godot;

public partial class LocalBodyReveal : Node
{
	public const uint BodyLayer = 1u << 19;

	private const int ReapplyInterval = 15;

	private readonly List<GeometryInstance3D> _parts = new List<GeometryInstance3D>();
	private readonly HashSet<GeometryInstance3D> _shadowless = new HashSet<GeometryInstance3D>();
	private Player _player;
	private Node3D _hatSlot;
	private Camera3D _masked;
	private int _frame;

	public override void _Ready()
	{
		ProcessPriority = 400;
	}

	public override void _ExitTree()
	{
		Restore();
	}

	public override void _Process(double delta)
	{
		Player local = Player.LocalPlayer;
		if (local != _player)
		{
			Restore();
			_player = GodotObject.IsInstanceValid(local) ? local : null;
			if (_player != null)
			{
				_player.OnNodesHiddenLocally += OnHiddenChanged;
			}
			Collect();
		}

		if (_player == null)
		{
			return;
		}

		if (_frame++ % ReapplyInterval == 0)
		{
			Apply();
		}

		MaskMainCamera();
	}

	private void OnHiddenChanged(bool hidden)
	{
		Callable.From(Apply).CallDeferred();
	}

	private void Collect()
	{
		_parts.Clear();

		if (_player == null)
		{
			return;
		}

		if (_player.NodesHiddenLocally != null)
		{
			foreach (Node3D node in _player.NodesHiddenLocally)
			{
				if (node is GeometryInstance3D geometry)
				{
					_parts.Add(geometry);
					if (geometry.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off)
					{
						_shadowless.Add(geometry);
					}
				}
			}
		}

		CollectHat(_player.HatSlot);

		if (_player.HatSlot != _hatSlot)
		{
			if (GodotObject.IsInstanceValid(_hatSlot))
			{
				_hatSlot.ChildEnteredTree -= OnHatChanged;
			}

			_hatSlot = _player.HatSlot;

			if (GodotObject.IsInstanceValid(_hatSlot))
			{
				_hatSlot.ChildEnteredTree += OnHatChanged;
			}
		}

		GD.Print($"[MirrorInPark] revealing {_parts.Count} local body parts on layer 20 ({_shadowless.Count} hidden by visibility), "
			+ $"player collision layer {_player.CollisionLayer} mask {_player.CollisionMask}");
	}

	private void OnHatChanged(Node child)
	{
		Callable.From(Recollect).CallDeferred();
	}

	private void Recollect()
	{
		if (!GodotObject.IsInstanceValid(_player))
		{
			return;
		}

		Collect();
		Apply();
		GD.Print("[MirrorInPark] hat changed, local body parts re-collected");
	}

	private void CollectHat(Node node)
	{
		if (!GodotObject.IsInstanceValid(node))
		{
			return;
		}

		if (node is GeometryInstance3D geometry)
		{
			_parts.Add(geometry);
		}

		foreach (Node child in node.GetChildren())
		{
			CollectHat(child);
		}
	}

	private void Apply()
	{
		for (int i = _parts.Count - 1; i >= 0; i--)
		{
			GeometryInstance3D part = _parts[i];
			if (!GodotObject.IsInstanceValid(part))
			{
				_parts.RemoveAt(i);
				continue;
			}

			if (_shadowless.Contains(part))
			{
				part.Visible = true;
			}
			else
			{
				part.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
			}
			part.Layers = BodyLayer;
		}
	}

	private void MaskMainCamera()
	{
		Camera3D camera = GetViewport().GetCamera3D();

		if (camera != _masked)
		{
			if (GodotObject.IsInstanceValid(_masked))
			{
				_masked.CullMask |= BodyLayer;
			}
			_masked = camera;
		}

		if (!GodotObject.IsInstanceValid(camera))
		{
			return;
		}

		if (IsFirstPerson(camera))
		{
			camera.CullMask &= ~BodyLayer;
		}
		else
		{
			camera.CullMask |= BodyLayer;
		}
	}

	private bool IsFirstPerson(Camera3D camera)
	{
		if (!GodotObject.IsInstanceValid(_player))
		{
			return false;
		}

		if (IsThirdPerson())
		{
			return false;
		}

		FirstPersonMovementComponent movement = _player.FirstPersonMovementComponent;
		if (movement != null && camera == movement.Camera)
		{
			return true;
		}

		return camera.IsInsideTree() && _player.IsAncestorOf(camera);
	}

	private bool IsThirdPerson()
	{
		CharacterEditorUIController editor = CharacterEditorUIController.Instance;
		if (GodotObject.IsInstanceValid(editor) && editor.IsVisible())
		{
			return true;
		}

		PlayerSpectateOnDeathComponent spectate = _player.PlayerSpectateOnDeathComponent;
		return spectate != null && GodotObject.IsInstanceValid(spectate.SpectatorCamera);
	}

	private void Restore()
	{
		bool hidden = GodotObject.IsInstanceValid(_player) && _player.NodesHiddenLocallyVisiblity;

		foreach (GeometryInstance3D part in _parts)
		{
			if (!GodotObject.IsInstanceValid(part))
			{
				continue;
			}

			if (_shadowless.Contains(part))
			{
				part.Visible = !hidden;
			}
			else
			{
				part.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
			}
			part.Layers = 1;
		}
		_parts.Clear();
		_shadowless.Clear();

		if (GodotObject.IsInstanceValid(_player))
		{
			_player.OnNodesHiddenLocally -= OnHiddenChanged;
		}

		if (GodotObject.IsInstanceValid(_hatSlot))
		{
			_hatSlot.ChildEnteredTree -= OnHatChanged;
		}
		_hatSlot = null;

		if (GodotObject.IsInstanceValid(_masked))
		{
			_masked.CullMask |= BodyLayer;
		}
		_masked = null;
		_player = null;
	}
}
