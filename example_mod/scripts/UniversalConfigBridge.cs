#nullable enable

using System;
using System.Linq;
using System.Reflection;

namespace UniversalModConfigIntegration;

/// <summary>
/// Optional, load-order-independent bridge to Universal Mod Config Menu.
/// Compile this source file into the integrating mod; do not add an assembly reference.
/// </summary>
internal sealed class UniversalConfigRegistration(
    string modId,
    string displayName,
    string version,
    string description,
    object provider)
{
    private const string ApiTypeName = "UniversalModConfig.UniversalConfigApi";
    private Type? _apiType;

    public bool IsRegistered { get; private set; }
    public string LastError { get; private set; } = string.Empty;

    public bool TryRegister()
    {
        try
        {
            var api = FindApiType();
            if (api is null)
            {
                IsRegistered = false;
                LastError = "Universal Mod Config Menu is not loaded.";
                return false;
            }

            var method = api.GetMethod(
                "Register",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                [typeof(string), typeof(string), typeof(string), typeof(string), typeof(object)],
                modifiers: null);
            if (method is null)
            {
                IsRegistered = false;
                LastError = "The loaded menu does not expose the expected registration API.";
                return false;
            }

            IsRegistered = method.Invoke(null, [modId, displayName, version, description, provider]) is true;
            LastError = IsRegistered ? string.Empty : "The menu is loaded but not ready to accept registrations.";
            return IsRegistered;
        }
        catch (TargetInvocationException exception)
        {
            IsRegistered = false;
            LastError = exception.InnerException?.Message ?? exception.Message;
            _apiType = null;
            return false;
        }
        catch (Exception exception)
        {
            IsRegistered = false;
            LastError = exception.Message;
            _apiType = null;
            return false;
        }
    }

    public void Unregister()
    {
        try
        {
            var api = FindApiType();
            api?.GetMethod(
                    "Unregister",
                    BindingFlags.Public | BindingFlags.Static,
                    binder: null,
                    [typeof(string), typeof(object)],
                    modifiers: null)
                ?.Invoke(null, [modId, provider]);
        }
        catch
        {
            // Unloading either mod must remain safe even if the other assembly is already gone.
        }
        finally
        {
            IsRegistered = false;
            _apiType = null;
        }
    }

    public bool TryOpenPage()
    {
        try
        {
            var api = FindApiType();
            return api?.GetMethod(
                       "Open",
                       BindingFlags.Public | BindingFlags.Static,
                       binder: null,
                       [typeof(string)],
                       modifiers: null)
                   ?.Invoke(null, [modId]) is true;
        }
        catch
        {
            _apiType = null;
            return false;
        }
    }

    private Type? FindApiType()
    {
        if (_apiType is not null && _apiType.Assembly.IsDynamic == false)
            return _apiType;

        _apiType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(ApiTypeName, throwOnError: false, ignoreCase: false))
            .FirstOrDefault(type => type is not null);
        return _apiType;
    }
}
