using System.Text.Json;
using Godot;

public sealed class MirrorConfig
{
	private const string Schema = @"{
	""schemaVersion"": 1,
	""subtitle"": ""Settings apply immediately."",
	""sections"": [{
		""id"": ""mirror"",
		""title"": ""Lobby mirror"",
		""description"": ""The mirror renders at your screen resolution times this scale."",
		""fields"": [
			{ ""id"": ""resolution"", ""type"": ""number"", ""label"": ""Resolution scale"",
			  ""minimum"": 0.25, ""maximum"": 2.0, ""step"": 0.05,
			  ""description"": ""Lower is faster and blurrier. 1.0 matches your screen."" },
			{ ""id"": ""visible"", ""type"": ""toggle"", ""label"": ""Show the mirror"" }
		]
	}]
}";

	private readonly MirrorPlacer _placer;

	public MirrorConfig(MirrorPlacer placer)
	{
		_placer = placer;
	}

	public string GetSchemaJson()
	{
		return Schema;
	}

	public string GetValuesJson()
	{
		return JsonSerializer.Serialize(new
		{
			resolution = MirrorSettings.ResolutionScale,
			visible = MirrorSettings.Visible
		});
	}

	public string GetDefaultValuesJson()
	{
		return JsonSerializer.Serialize(new
		{
			resolution = MirrorSettings.ResolutionScaleDefault,
			visible = true
		});
	}

	public string ValidateJson(string valuesJson)
	{
		return string.Empty;
	}

	public string ApplyJson(string valuesJson)
	{
		using JsonDocument document = JsonDocument.Parse(valuesJson);
		JsonElement root = document.RootElement;

		if (root.TryGetProperty("resolution", out JsonElement resolution)
			&& resolution.TryGetDouble(out double scale))
		{
			MirrorSettings.ResolutionScale = (float)Mathf.Clamp(scale, 0.25, 2.0);
		}

		if (root.TryGetProperty("visible", out JsonElement visible))
		{
			MirrorSettings.Visible = visible.ValueKind != JsonValueKind.False;
		}

		if (GodotObject.IsInstanceValid(_placer))
		{
			_placer.ApplyConfig();
		}

		return $"Mirror rendering at {MirrorSettings.ResolutionScale:0.00}x screen resolution.";
	}

	public bool CanEdit()
	{
		return true;
	}

	public string GetEditBlockReason()
	{
		return string.Empty;
	}
}
