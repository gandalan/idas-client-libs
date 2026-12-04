namespace Gandalan.IDAS.WebApi.Client.Constants;

/// <summary>
/// Gemeinsame ARGB-Konstanten für neu erzeugte Tags in Functions und BusinessLogic.
/// Entsprechen den hellen Soll-Werten aus dem DesignGuide und der Client-Palette.
/// Bei Änderungen am Soll mit der Client-Palette abgleichen; gespeicherte Farben werden nicht migriert.
/// </summary>
public static class TagFarben
{
    /// <summary>Hintergrund für Fehler-Tags.</summary>
    public const string HintergrundFehler = "#FFDF202E";

    /// <summary>Hintergrund für Erfolgs-Tags.</summary>
    public const string HintergrundErfolg = "#FF008100";

    /// <summary>Hintergrund für Informations-Tags.</summary>
    public const string HintergrundInformation = "#FF0079A4";

    /// <summary>Hintergrund für Warnungs-Tags.</summary>
    public const string HintergrundWarnung = "#FFF2B200";

    /// <summary>Hintergrund für Kennzeichnungs-Tags.</summary>
    public const string HintergrundKennzeichnung = "#FF185E89";

    /// <summary>Schriftfarbe auf Fehler-, Erfolgs- und Informations-Tags.</summary>
    public const string SchriftAufStatus = "#FFFFFFFF";

    /// <summary>Schriftfarbe auf Warnungs-Tags.</summary>
    public const string SchriftAufWarnung = "#FF161616";

    /// <summary>Schriftfarbe auf Kennzeichnungs-Tags.</summary>
    public const string SchriftAufKennzeichnung = "#FFFFFFFF";
}
