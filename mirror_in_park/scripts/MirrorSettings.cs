using Godot;

public static class MirrorSettings
{
	private const string SavePath = "user://mirror_in_park_config.cfg";

	public const float ResolutionScaleDefault = 0.25f;

	public static float ResolutionScale = ResolutionScaleDefault;
	public static bool Visible = true;

	public static void Save()
	{
		ConfigFile config = new ConfigFile();
		config.SetValue("mirror", "resolution", ResolutionScale);
		config.SetValue("mirror", "visible", Visible);
		config.Save(SavePath);
	}

	public static void Load()
	{
		ConfigFile config = new ConfigFile();
		if (config.Load(SavePath) != Error.Ok)
		{
			return;
		}

		ResolutionScale = Mathf.Clamp(config.GetValue("mirror", "resolution", ResolutionScale).AsSingle(), 0.25f, 2f);
		Visible = config.GetValue("mirror", "visible", Visible).AsBool();

		GD.Print($"[MirrorInPark] config loaded, resolution {ResolutionScale:0.00}x visible {Visible}");
	}
}
