using Godot;

public partial class Mirror3D : Node3D
{
	private const string ShaderCode = @"
shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform vec4 color : source_color;
uniform vec2 uv_scale = vec2(1.0);
uniform vec2 uv_offset = vec2(0.0);
uniform sampler2D mirror_texture : source_color, filter_linear;

void fragment() {
	vec4 mirror_sample = texture(mirror_texture, uv_offset + UV * uv_scale);
	ALBEDO = mirror_sample.rgb * color.rgb;
	ALPHA = color.a;
}
";

	public const uint QuadLayer = 1u << 18;
	public const uint VrUiLayer = 1u << 17;

	private const int MaxResolution = 2048;
	private const float ColliderDepth = 0.6f;
	private const float MinNear = 0.05f;
	private const float NearEpsilon = 0.001f;

	private Vector2 _size = new Vector2(1.6f, 2.2f);
	private Color _color = Colors.White;

	private SubViewport _viewport;
	private Camera3D _camera;
	private MeshInstance3D _quad;
	private StaticBody3D _body;
	private BoxShape3D _box;
	private ShaderMaterial _material;
	private QuadMesh _mesh;
	private Camera3D _granted;
	private Godot.Environment _environmentSource;
	private float _sinceUpdate;
	private bool _dirty = true;
	private bool _logged;

	public float CullFar = 60f;
	public float FreezeDistance = 20f;
	public float MaxFps = -1f;

	public bool Active { get; private set; }

	public Vector2 Size
	{
		get => _size;
		set { _size = value; _dirty = true; }
	}

	public Color Tint
	{
		get => _color;
		set { _color = value; _dirty = true; }
	}

	public override void _Ready()
	{
		ProcessPriority = 900;
		PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;

		_viewport = new SubViewport
		{
			Name = "MirrorViewport",
			Size = new Vector2I(256, 256),
			RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible,
			HandleInputLocally = false
		};
		AddChild(_viewport);

		_camera = new Camera3D
		{
			Name = "MirrorCamera",
			KeepAspect = Camera3D.KeepAspectEnum.Width,
			CullMask = 0xFFFFF & ~QuadLayer & ~VrUiLayer
		};
		_viewport.AddChild(_camera);
		_camera.MakeCurrent();

		_mesh = new QuadMesh { Size = _size };
		_material = new ShaderMaterial { Shader = new Shader { Code = ShaderCode } };
		_mesh.Material = _material;

		_quad = new MeshInstance3D
		{
			Name = "MirrorQuad",
			Mesh = _mesh,
			Layers = QuadLayer,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		};
		AddChild(_quad);

		_box = new BoxShape3D { Size = new Vector3(_size.X, _size.Y, ColliderDepth) };
		_body = new StaticBody3D { Name = "MirrorBody" };
		_body.AddChild(new CollisionShape3D { Name = "MirrorCollider", Shape = _box });
		AddChild(_body);
	}

	public override void _ExitTree()
	{
		Active = false;
		RevokeQuadLayer();
	}

	public override void _Process(double delta)
	{
		Active = false;

		if (!IsVisibleInTree())
		{
			return;
		}

		Camera3D player = GetViewport().GetCamera3D();
		if (!GodotObject.IsInstanceValid(player) || player == _camera)
		{
			return;
		}

		Active = GlobalPosition.DistanceTo(player.GlobalPosition) < FreezeDistance;

		if (MaxFps > 0f)
		{
			_sinceUpdate += (float)delta;
			if (_sinceUpdate < 1f / MaxFps)
			{
				_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
				return;
			}
			_sinceUpdate = 0f;
		}

		if (!Active)
		{
			_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
			return;
		}

		_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible;

		if (_dirty)
		{
			_dirty = false;
			_mesh.Size = _size;
			_box.Size = new Vector3(_size.X, _size.Y, ColliderDepth);
			_material.SetShaderParameter("color", _color);
			_material.SetShaderParameter("mirror_texture", _viewport.GetTexture());
		}

		GrantQuadLayer(player);
		SyncEnvironment(player);
		MatchResolution();
		PlaceCamera(player);
	}

	private void SyncEnvironment(Camera3D player)
	{
		Godot.Environment source = player.Environment ?? GetWorld3D().Environment;
		if (source == _environmentSource)
		{
			return;
		}

		_environmentSource = source;

		if (source == null)
		{
			_camera.Environment = null;
			return;
		}

		Godot.Environment copy = (Godot.Environment)source.Duplicate(true);
		copy.TonemapMode = Godot.Environment.ToneMapper.Linear;
		copy.TonemapExposure = 1f;
		copy.TonemapWhite = 1f;
		copy.AdjustmentEnabled = false;
		_camera.Environment = copy;

		GD.Print($"[MirrorInPark] mirror environment neutralised (source tonemap {source.TonemapMode}, "
			+ $"exposure {source.TonemapExposure:F2}, adjustments {source.AdjustmentEnabled})");
	}

	private void GrantQuadLayer(Camera3D player)
	{
		if (!_logged)
		{
			_logged = true;
			GD.Print($"[MirrorInPark] player camera '{player.Name}' cull mask {player.CullMask}, quad layer {QuadLayer}");
		}

		if (player != _granted)
		{
			RevokeQuadLayer();
			_granted = player;
		}

		player.CullMask |= QuadLayer;
	}

	private void RevokeQuadLayer()
	{
		if (GodotObject.IsInstanceValid(_granted))
		{
			_granted.CullMask &= ~QuadLayer;
		}
		_granted = null;
	}

	private void MatchResolution()
	{
		Vector2 screen = GetViewport().GetVisibleRect().Size * MirrorSettings.ResolutionScale;
		Vector2I wanted = new Vector2I(
			Mathf.Clamp((int)screen.X, 1, MaxResolution),
			Mathf.Clamp((int)screen.Y, 1, MaxResolution));

		if (wanted != _viewport.Size)
		{
			_viewport.Size = wanted;
		}
	}

	private void PlaceCamera(Camera3D player)
	{
		Vector3 normal = _quad.GlobalBasis.Z;
		Vector3 plane = _quad.GlobalPosition;

		Transform3D eye = player.GetCameraTransform();
		float side = normal.Dot(eye.Origin - plane);
		if (Mathf.Abs(side) < 0.01f)
		{
			return;
		}

		float sign = Mathf.Sign(side);
		Vector3 position = (Reflect(normal, plane) * eye).Origin;
		Basis basis = Basis.LookingAt(normal * sign, _quad.GlobalBasis.Y);
		_camera.GlobalTransform = new Transform3D(basis, position);

		Vector3 toMirror = plane - position;
		float near = Mathf.Max(Mathf.Abs(toMirror.Dot(normal)), MinNear) + NearEpsilon;

		VisibleRect(player, normal, plane, out Vector2 centre, out Vector2 half);

		Vector3 window = _quad.GlobalBasis.X * centre.X + _quad.GlobalBasis.Y * centre.Y;
		Vector3 local = basis.Inverse() * (toMirror + window);
		_camera.SetFrustum(half.X * 2f, new Vector2(local.X, local.Y), near, near + CullFar);

		_material.SetShaderParameter("uv_scale", new Vector2(
			-sign * _size.X / (2f * half.X),
			_size.Y / (2f * half.Y)));
		_material.SetShaderParameter("uv_offset", new Vector2(
			(sign * (0.5f * _size.X + centre.X) + half.X) / (2f * half.X),
			(half.Y - 0.5f * _size.Y + centre.Y) / (2f * half.Y)));
	}

	private void VisibleRect(Camera3D player, Vector3 normal, Vector3 plane, out Vector2 centre, out Vector2 half)
	{
		Vector2 extent = _size * 0.5f;
		Vector2 min = -extent;
		Vector2 max = extent;

		Vector2 screen = GetViewport().GetVisibleRect().Size;
		Vector2 lower = Vector2.Zero;
		Vector2 upper = Vector2.Zero;
		bool first = true;
		bool hit = true;

		for (int i = 0; i < 4 && hit; i++)
		{
			Vector2 point = new Vector2((i & 1) == 0 ? 0f : screen.X, (i & 2) == 0 ? 0f : screen.Y);
			Vector3 origin = player.ProjectRayOrigin(point);
			Vector3 direction = player.ProjectRayNormal(point);

			float denominator = normal.Dot(direction);
			if (Mathf.Abs(denominator) < 0.0001f)
			{
				hit = false;
				break;
			}

			float distance = normal.Dot(plane - origin) / denominator;
			if (distance <= 0f)
			{
				hit = false;
				break;
			}

			Vector3 local = _quad.ToLocal(origin + direction * distance);
			Vector2 corner = new Vector2(local.X, local.Y);

			lower = first ? corner : new Vector2(Mathf.Min(lower.X, corner.X), Mathf.Min(lower.Y, corner.Y));
			upper = first ? corner : new Vector2(Mathf.Max(upper.X, corner.X), Mathf.Max(upper.Y, corner.Y));
			first = false;
		}

		if (hit)
		{
			min = new Vector2(Mathf.Max(min.X, lower.X), Mathf.Max(min.Y, lower.Y));
			max = new Vector2(Mathf.Min(max.X, upper.X), Mathf.Min(max.Y, upper.Y));
		}

		centre = (min + max) * 0.5f;
		half = new Vector2(
			Mathf.Max((max.X - min.X) * 0.5f, 0.01f),
			Mathf.Max((max.Y - min.Y) * 0.5f, 0.01f));

		float aspect = (float)_viewport.Size.X / _viewport.Size.Y;
		if (half.X / half.Y < aspect)
		{
			half.X = half.Y * aspect;
		}
		else
		{
			half.Y = half.X / aspect;
		}
	}

	private static Transform3D Reflect(Vector3 normal, Vector3 offset)
	{
		Vector3 x = new Vector3(1f, 0f, 0f) - 2f * new Vector3(normal.X * normal.X, normal.X * normal.Y, normal.X * normal.Z);
		Vector3 y = new Vector3(0f, 1f, 0f) - 2f * new Vector3(normal.Y * normal.X, normal.Y * normal.Y, normal.Y * normal.Z);
		Vector3 z = new Vector3(0f, 0f, 1f) - 2f * new Vector3(normal.Z * normal.X, normal.Z * normal.Y, normal.Z * normal.Z);
		return new Transform3D(new Basis(x, y, z), 2f * normal.Dot(offset) * normal);
	}
}
