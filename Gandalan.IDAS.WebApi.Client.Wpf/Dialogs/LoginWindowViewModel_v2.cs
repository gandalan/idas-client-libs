using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Gandalan.IDAS.Client.Contracts.Contracts;

namespace Gandalan.IDAS.WebApi.Client.Wpf.Dialogs;

public class LoginWindowViewModel_v2 : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;

    public string Title => "Neher Cloud - Anmeldung";
    public bool LoginInProgress { get; set; }
    public string EnvironmentName { get; }

    public string Url { get; set; }
    public string UserName { get; set; }
    public string Passwort { get; set; }

    public bool SaveCredentials { get; set; } = true;

    public IEnumerable<IWebApiConfig> LoggedInEnvironments { get; set; }

    public bool ShowLoggedInEnvironments { get; set; }
    public bool ShowLoginFields => !ShowLoggedInEnvironments;
    public string StatusText { get; set; }

    public string PlainPassword { get; set; }
    public bool ShowPlainPassword { get; set; }
    public bool HidePlainPassword => !ShowPlainPassword;
    public string PasswordInputWarning { get; set; }
    public bool ShowPasswordInputWarning { get; set; }

    public LoginWindowViewModel_v2(IWebApiConfig webApiSettings)
    {
        EnvironmentName = webApiSettings.FriendlyName;
        LoggedInEnvironments = new[] { webApiSettings }
            .Where(e => e.AuthToken != null && e.AuthToken.Token != Guid.Empty)
            .ToArray();
        ShowLoggedInEnvironments = LoggedInEnvironments.Any();
    }
}
