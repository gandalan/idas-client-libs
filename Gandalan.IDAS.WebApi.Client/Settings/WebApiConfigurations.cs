using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Gandalan.IDAS.Client.Contracts.Contracts;
using Gandalan.IDAS.Logging;
using Gandalan.IDAS.WebApi.DTO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Gandalan.IDAS.WebApi.Client.Settings;

public static class WebApiConfigurations
{
    private static string[] _environments = ["dev", "stg", "prod"];
    private static string _settingsPath;
    private static Dictionary<string, IWebApiConfig> _settings;
    private static string _appTokenString;
    private static bool _isInitialized;

    public static void Initialize(Guid appToken, string stage = null, string settingsPath = null)
    {
        _isInitialized = false;

        if (stage != null)
        {
            _environments = [stage];
        }
        _settings = new Dictionary<string, IWebApiConfig>(StringComparer.OrdinalIgnoreCase);
        _settingsPath = settingsPath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Gandalan");
        _appTokenString = appToken.ToString().Trim('{', '}');

        setupEnvironmentAsync(appToken).Wait();
        if (string.Equals(stage, "local", StringComparison.OrdinalIgnoreCase))
        {
            setupLocalEnvironment(appToken);
        }

        _isInitialized = true;

    }

    public static async Task InitializeAsync(Guid appToken, string stage = null, string settingsPath = null)
    {
        _isInitialized = false;

        if (stage != null)
        {
            _environments = [stage];
        }
        _settings = new Dictionary<string, IWebApiConfig>(StringComparer.OrdinalIgnoreCase);
        _settingsPath = settingsPath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Gandalan");
        _appTokenString = appToken.ToString().Trim('{', '}');

        await setupEnvironmentAsync(appToken);
        if (string.Equals(stage, "local", StringComparison.OrdinalIgnoreCase))
        {
            setupLocalEnvironment(appToken);
        }

        _isInitialized = true;
    }

    public static IWebApiConfig ByName(string name)
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("WebApiConfigurations not initialized - call WebApiConfigurations.InitializeAsync() first");
        }

        if (!_settings.TryGetValue(name, out var byName))
        {
            throw new InvalidOperationException($"Invalid environment name: {name}");
        }

        return byName;
    }

    public static List<IWebApiConfig> GetAll()
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("WebApiConfigurations not initialized - call WebApiConfigurations.InitializeAsync() first");
        }

        return [.. _settings.Values.Distinct()];
    }

    public static void Save(IWebApiConfig settings)
    {
        if (settings == null)
        {
            return;
        }

        var configPath = Path.Combine(_settingsPath, settings.FriendlyName);
        var configFile = Path.Combine(configPath, $"AuthToken_{_appTokenString}.json");

        if (!Directory.Exists(configPath))
        {
            Directory.CreateDirectory(configPath);
        }

        try
        {
            File.WriteAllText(configFile, JsonConvert.SerializeObject(new SavedAuthToken
            {
                UserName = settings.UserName,
                AuthTokenGuid = settings.AuthToken?.Token ?? Guid.Empty
            }));

            _settings[settings.FriendlyName] = settings;
        }
        catch (Exception ex)
        {
            // Save went wrong, maybe rights missing. Ignore, no user info for now
            L.Fehler(ex);
        }
    }

    private static void setupLocalEnvironment(Guid appToken)
    {
        var file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Gandalan", "Local", "local.json");
        var friendlyName = Path.GetFileNameWithoutExtension(file);
        try
        {
            if (!_settings.TryGetValue(friendlyName, out var localEnvironment))
            {
                throw new InvalidOperationException("Der Connect-Hub hat keine Dev-Konfiguration geliefert.");
            }

            var overrides = JObject.Parse(File.ReadAllText(file));
            JsonConvert.PopulateObject(overrides.ToString(), localEnvironment);
            localEnvironment.FriendlyName = friendlyName;
            localEnvironment.AppToken = appToken;

            // IDASUrl ist im Interface mit JsonIgnore markiert; lokale Endpunkte explizit uebernehmen.
            var idasUrl = overrides.GetValue(nameof(WebApiSettings.IDASUrl), StringComparison.OrdinalIgnoreCase);
            if (idasUrl != null)
            {
                localEnvironment.IDASUrl = idasUrl.ToObject<string>();
            }
            else if (overrides.GetValue(nameof(WebApiSettings.Url), StringComparison.OrdinalIgnoreCase) != null)
            {
                localEnvironment.IDASUrl = localEnvironment.Url;
            }

            internalLoadSavedAuthToken(friendlyName, localEnvironment);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Die lokale Konfiguration '{file}' konnte nicht geladen werden: {ex.Message}", ex);
        }
    }

    private static async Task setupEnvironmentAsync(Guid appToken)
    {
        var hub = new ConnectHub();

        foreach (var env in _environments)
        {
            var hubEnvironment = string.Equals(env, "local", StringComparison.OrdinalIgnoreCase) ? "dev" : env;
            var response = await hub.GetEndpointsAsync("2.1", hubEnvironment, "win");

            IWebApiConfig environment = null;

            if (response != null)
            {
                environment = new WebApiSettings
                {
                    Url = response.IDAS,
                    IDASUrl = response.IDAS,
                    CMSUrl = response.CMS,
                    DocUrl = response.Docs,
                    FeedbackUrl = response.Feedback,
                    NotifyUrl = response.Notify,
                    HelpCenterUrl = response.HelpCenter,
                    StoreUrl = response.Store,
                    WebhookServiceUrl = response.WebhookService,
                    TranslateUrl = response.Translate,
                    FriendlyName = env,
                    AppToken = appToken
                };

                internalLoadSavedAuthToken(env, environment);
            }

            if (environment != null)
            {
                _settings.Add(env, environment);

                if (env == "stg")
                {
                    _settings.Add("staging", environment);
                }
                if (env == "prod")
                {
                    _settings.Add("produktiv", environment);
                }
            }
        }
    }

    private static void internalLoadSavedAuthToken(string env, IWebApiConfig environment)
    {
        var savedAuthToken = internalLoadSavedAuthToken(env);

        if (savedAuthToken == null)
        {
            return;
        }
        environment.AuthToken = new UserAuthTokenDTO
        {
            Token = savedAuthToken.AuthTokenGuid,
            AppToken = environment.AppToken
        };
        environment.UserName = savedAuthToken.UserName?.Trim().ToLower();;
        if (string.IsNullOrEmpty(environment.IDASUrl))
        {
            environment.IDASUrl = environment.Url;
        }

    }

    private static SavedAuthToken internalLoadSavedAuthToken(string env)
    {
        var configFile = Path.Combine(_settingsPath, env, $"AuthToken_{_appTokenString}.json");

        if (!File.Exists(configFile))
        {
            return null;
        }

        try
        {
            return JsonConvert.DeserializeObject<SavedAuthToken>(File.ReadAllText(configFile));
        }
        catch (Exception ex)
        {
            L.Info(ex.Message);
            // damaged file, ignore saved token
        }

        return null;
    }
}
