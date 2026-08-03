using Godot;

public partial class Mirror3D : Node3D
{
	private const string ShaderCode = @"
shader_type spatial;
render_mode unshaded, cull_disabled;

uniform vec4 color : source_color;
uniform sampler2D mirror_texture : source_color, filter_linear_mipmap;

void vertex() {
	UV.x = 1.0 - UV.x;
}

void fragment() {
	vec2 uv = FRONT_FACING ? UV : vec2(1.0 - UV.x, UV.y);
	vec4 mirror_sample = texture(mirror_texture, uv);
	ALBEDO = mirror_sample.rgb * color.rgb;
	ALPHA = mirror_sample.a * color.a;
}
";

	private const int MaxViewportSide = 1024;

	private Vector2 _size = new Vector2(1.6f, 2.2f);
	private int _pixelsPerUnit = 140;
	private Color _color = new Color(0.9f, 0.97f, 0.94f);
	private uint _cullMask = 0xFFFFF;

	private SubViewport _viewport;
	private Camera3D _camera;
	private MeshInstance3D _quad;
	private ShaderMaterial _material;
	private QuadMesh _mesh;
	private float _sinceUpdate;
	private bool _dirty = true;

	public float CullNear = 0.05f;
	public float CullFar = 60f;
	public float FreezeDistance = 25f;
	public float MaxFps = -1f;

	public Vector2 Size
	{
		get => _size;
		set { _size = value; _dirty = true; }
	}

	public int PixelsPerUnit
	{
		get => _pixelsPerUnit;
		set { _pixelsPerUnit = value; _dirty = true; }
	}

	public Color Tint
	{
		get => _color;
		set { _color = value; _dirty = true; }
	}

	public override void _Ready()
	{
		PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;

		_viewport = new SubViewport
		{
			Name = "MirrorViewport",
			Size = new Vector2I(1, 1),
			RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible,
			HandleInputLocally = false
		};
		AddChild(_viewport);

		_camera = new Camera3D
		{
			Name = "MirrorCamera",
			KeepAspect = Camera3D.KeepAspectEnum.Width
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
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		};
		AddChild(_quad);
	}

	public override void _Process(double delta)
	{
		if (!IsVisibleInTree())
		{
			return;
		}

		Camera3D player = GetViewport().GetCamera3D();
		if (!GodotObject.IsInstanceValid(player) || player == _camera)
		{
			return;
		}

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

		if (GlobalPosition.DistanceTo(player.GlobalPosition) >= FreezeDistance)
		{
			_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
			return;
		}

		_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible;

		if (_dirty)
		{
			_dirty = false;
			_mesh.Size = _size;
			_viewport.Size = new Vector2I(
				Mathf.Clamp((int)(_size.X * _pixelsPerUnit), 1, MaxViewportSide),
				Mathf.Clamp((int)(_size.Y * _pixelsPerUnit), 1, MaxViewportSide));
			_camera.CullMask = _cullMask;
			_material.SetShaderParameter("color", _color);
			_material.SetShaderParameter("mirror_texture", _viewport.GetTexture());
		}

		Vector3 normal = _quad.GlobalBasis.Z;
		Vector3 plane = _quad.GlobalPosition;

		Transform3D eye = player.GetGlobalTransformInterpolated();
		float side = normal.Dot(eye.Origin - plane);
		if (Mathf.Abs(side) < 0.001f)
		{
			return;
		}

		Vector3 position = (Reflect(normal, plane) * eye).Origin;
		Basis basis = Basis.LookingAt(normal * Mathf.Sign(side), _quad.GlobalBasis.Y);
		_camera.GlobalTransform = new Transform3D(basis, position);

		Vector3 toMirror = plane - position;
		float near = Mathf.Abs(toMirror.Dot(normal)) + CullNear;
		float far = toMirror.Length() + CullFar;

		Vector3 local = basis.Inverse() * toMirror;
		_camera.SetFrustum(_size.X, new Vector2(local.X, local.Y), near, far);
	}

	private static Transform3D Reflect(Vector3 normal, Vector3 offset)
	{
		Vector3 x = new Vector3(1f, 0f, 0f) - 2f * new Vector3(normal.X * normal.X, normal.X * normal.Y, normal.X * normal.Z);
		Vector3 y = new Vector3(0f, 1f, 0f) - 2f * new Vector3(normal.Y * normal.X, normal.Y * normal.Y, normal.Y * normal.Z);
		Vector3 z = new Vector3(0f, 0f, 1f) - 2f * new Vector3(normal.Z * normal.X, normal.Z * normal.Y, normal.Z * normal.Z);
		return new Transform3D(new Basis(x, y, z), 2f * normal.Dot(offset) * normal);
	}
}
