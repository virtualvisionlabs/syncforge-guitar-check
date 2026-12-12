using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using GuitarCheck.Diagnostics;
using GuitarCheck.Input;

namespace GuitarCheck.UI;

internal sealed class Language
{
    public bool French { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr";
    private CultureInfo Culture => CultureInfo.GetCultureInfo(French ? "fr-CA" : "en-US");
    public string Pick(string fr, string en) => French ? fr : en;
    public string Decimal(double value) => value.ToString("0.0", Culture);

    private static readonly string[] Fr = ["Vert", "Rouge", "Jaune", "Bleu", "Orange", "haut", "bas"];
    private static readonly string[] En = ["Green", "Red", "Yellow", "Blue", "Orange", "Up", "Down"];

    public string Control(GuitarProfile profile, int index) => index switch
    {
        7 => profile == GuitarProfile.Hero ? "Start" : "Options",
        8 => profile == GuitarProfile.Hero ? "Select" : "Share",
        _ => (French ? Fr : En)[index]
    };

    public string Status(InstrumentView guitar) => guitar.Connection switch
    {
        Connection.Offline => Pick("Hors ligne", "Offline"),
        Connection.Busy => Pick("Accès limité", "Unavailable"),
        Connection.Unsupported => Pick("Format inconnu", "Unknown format"),
        _ when guitar.Quiet => Pick("Flux en pause", "Stream idle"),
        _ when guitar.Active => "Active",
        _ when guitar.Profile == GuitarProfile.Hero => Pick("USB détecté", "USB detected"),
        _ => "Bluetooth"
    };

    public string Hint(InstrumentView guitar, Mode mode)
    {
        if (mode == Mode.Results)
        {
            if (guitar.Signal.Reports == 0)
                return Pick("Aucun message reçu pendant le test.", "No reports received during this test.");
            if (!guitar.Active)
                return Pick("Aucun bouton utilisé pendant le test.", "No buttons used during this test.");
            return guitar.Signal.GapCount == 0
                ? Pick("Aucun écart supérieur à 50 ms.", "No gaps longer than 50 ms.")
                : Pick("Consulter le bilan pour comparer les écarts.", "Open the report to compare gaps.");
        }

        if (guitar.Connection == Connection.Busy)
            return Pick("Fermer les autres outils qui utilisent la guitare.", "Close other apps using the guitar.");
        if (guitar.Connection == Connection.Unsupported)
            return Pick("Ce modèle utilise un format de données différent.", "This model uses a different report format.");
        if (guitar.Connection == Connection.Offline || guitar.Quiet)
            return guitar.Profile == GuitarProfile.Hero
                ? Pick("Vérifier le récepteur USB et allumer la guitare.", "Check the USB receiver and switch the guitar on.")
                : Pick("Vérifier la connexion Bluetooth de la guitare.", "Check the guitar’s Bluetooth connection.");
        if (Array.IndexOf(guitar.Counts, 0, 0, 5) >= 0)
            return Pick("Jouer les cinq couleurs, puis gratter dans les deux sens.",
                "Play all five frets, then strum in both directions.");
        if (guitar.Tested < 7)
            return Pick("Gratter vers le haut et vers le bas.", "Strum up and down.");
        return Pick("Les cinq couleurs et les deux sens du strum répondent.",
            "All five frets and both strum directions registered.");
    }

    public static string Version { get; } = typeof(Language).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;

    public string Heading(Dashboard board) => Pick("Bilan", "Report") + "  ·  " + Decimal(board.Elapsed / 1000) + " s";

    public IEnumerable<(string Title, string Body)> Report(Dashboard board)
    {
        foreach (var guitar in board.Guitars)
        {
            var p = guitar.Profile;
            var signal = guitar.Signal;
            var text = new StringBuilder(Status(guitar));
            if (guitar.Disconnects > 0)
                text.Append(Pick("   ·   Déconnexions  ", "   ·   Disconnects  ") + guitar.Disconnects);
            text.AppendLine();
            if (signal.Reports > 0)
            {
                string rate = signal.Duration >= 250
                    ? "   ·   " + Decimal(signal.Rate) + Pick(" msg/s", " reports/s") : "";
                text.AppendLine(signal.Reports + Pick(" messages en ", " reports in ") +
                    Decimal(signal.Duration / 1000) + " s" + rate);
                text.AppendLine(Pick("Écart max. ", "Max gap ") + Decimal(signal.LongestGap) +
                    " ms   ·   " + Pick("Écarts > 50 ms  ", "Gaps > 50 ms  ") + signal.GapCount);
            }
            else
                text.AppendLine(Pick("Aucun message dans la fenêtre de mesure.", "No reports in the measurement window."));

            if (guitar.Active)
            {
                string Count(int index) => Control(p, index) + " " + guitar.Counts[index];
                text.AppendLine(string.Join("   ·   ", Enumerable.Range(0, 5).Select(Count)));
                text.AppendLine("Strum " + string.Join("   ·   ", Enumerable.Range(5, 4).Select(Count)));
                text.Append(Pick("Accord max. ", "Max chord ") + guitar.LongestChord + "/5");
                if (p == GuitarProfile.Hero)
                    text.Append("   ·   Whammy " + guitar.PeakWhammy + " %");
            }
            else
                text.Append(Pick("Aucun appui enregistré.", "No button presses recorded."));

            yield return ($"{p.Name}  ·  {p.Model}  ({p.HardwareId})", text.ToString());
        }

        yield return (Pick("Mesure", "Measurement"), Pick(
            "Les appuis sont cumulés depuis la remise à zéro. Le signal couvre jusqu’à 20 s. Les écarts incluent les silences en début et en fin de mesure. La latence du jeu reste inconnue.",
            "Presses accumulate since reset. Signal covers up to 20 s. Gaps include silence at either end of the measurement. Game latency is unknown."));
    }

    public string CopyText(Dashboard board)
    {
        var text = new StringBuilder("SyncForge Guitar Check " + Version + "  /  " + Heading(board));
        foreach (var section in Report(board))
            text.AppendLine().AppendLine().AppendLine(section.Title).Append(section.Body);
        return text.ToString();
    }

    public IEnumerable<(string Title, string Body)> Guide()
    {
        yield return (Pick("Commandes", "Controls"), Pick(
            "Tester les cinq couleurs et les deux sens du strum pour obtenir 7/7. Les boutons de menu sont comptés séparément. Chaque appui compte une fois, même si la note est tenue.",
            "Play the five fret buttons and strum both ways to reach 7/7. Menu buttons are counted separately. A held button counts as one press."));
        yield return (Pick("Test de 20 secondes", "20-second test"), Pick(
            "Le test remet les deux guitares à zéro et fige les résultats après 20 s. Utiliser la flèche de réinitialisation ou la touche Échap pour revenir au direct.",
            "The test resets both guitars and freezes the results after 20 seconds. Use the reset arrow or press Esc to return to live mode."));
        yield return ("Signal", Pick(
            "Une barre représente 0,2 s. L’ambre indique un écart de plus de 50 ms entre les messages, y compris les silences aux extrémités. Windows ou une guitare au repos peuvent aussi causer des écarts.",
            "Each bar covers 0.2 s. Amber marks gaps over 50 ms between reports, including silence at either end. Windows scheduling or an idle guitar can also cause gaps."));
        yield return ("Stage Tour", Pick(
            "À l’écran titre, appuyer sur le vert en premier et vérifier l’icône du joueur. Si les commandes coupent, comparer deux tests près du récepteur et à distance de jeu.",
            "Press green first on the title screen and check the player icon. For intermittent input, repeat the test close to the receiver and at playing distance."));
        yield return (Pick("Modèles pris en charge", "Supported models"),
            "Guitar Hero PS3   ·   USB   ·   12BA:0100\nRock Band 4 Stratocaster   ·   Bluetooth   ·   0738:8261");
    }
}
