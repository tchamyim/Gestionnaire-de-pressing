using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

public sealed class ParametresApplication
{
    public string Serveur { get; set; } = "localhost";
    public int Port { get; set; } = 3306;
    public string BaseDeDonnees { get; set; } = "freshcare_db";
    public string Utilisateur { get; set; } = "freshcare_app";
    public string MotDePasse { get; set; } = "FreshCare2026!";

    public string CleHmacQr { get; set; } = "FreshCare-Yaounde-2026-CleHmac-Secrete-Par-Defaut";

    public string SmtpHote { get; set; } = "smtp.gmail.com";
    public int SmtpPort { get; set; } = 587;
    public string SmtpUtilisateur { get; set; } = "";
    public string SmtpMotDePasse { get; set; } = "";
    public string SmtpExpediteurNom { get; set; } = "Fresh & Care";

    public string GeminiApiKey { get; set; } = "";

    public string ConstruireChaineConnexion()
        => $"Server={Serveur.Trim()};Port={Port};Database={BaseDeDonnees.Trim()};User={Utilisateur.Trim()};Password={MotDePasse};SslMode=None;AllowPublicKeyRetrieval=True;ConnectionTimeout=4;";
}

/// <summary>
/// Lecture/écriture de appsettings.local.json + détection automatique des serveurs MySQL (port 3306) sur le réseau LAN.
/// </summary>
public static class AppSettingsManager
{
    private const string NomFichier = "appsettings.local.json";

    public static string ObtenirCheminFichierPrincipal()
        => Path.Combine(AppContext.BaseDirectory, NomFichier);

    public static ParametresApplication Charger()
    {
        var resultat = new ParametresApplication();
        var chemin = TrouverFichierExistant();
        if (chemin is null) return resultat;

        try
        {
            var root = JsonNode.Parse(File.ReadAllText(chemin))?.AsObject();
            if (root is null) return resultat;

            var cs = root["ConnectionStrings"]?["FreshCareMySql"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(cs))
            {
                var builder = new MySqlConnectionStringBuilder(cs);
                if (!string.IsNullOrWhiteSpace(builder.Server)) resultat.Serveur = builder.Server;
                if (builder.Port > 0) resultat.Port = (int)builder.Port;
                if (!string.IsNullOrWhiteSpace(builder.Database)) resultat.BaseDeDonnees = builder.Database;
                if (!string.IsNullOrWhiteSpace(builder.UserID)) resultat.Utilisateur = builder.UserID;
                resultat.MotDePasse = builder.Password ?? "";
            }

            var cle = root["Securite"]?["CleHmacQr"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(cle)) resultat.CleHmacQr = cle;

            if (root["Smtp"] is JsonObject smtp)
            {
                resultat.SmtpHote = smtp["Hote"]?.GetValue<string>() ?? resultat.SmtpHote;
                if (smtp["Port"] is JsonValue p && p.TryGetValue<int>(out var portVal)) resultat.SmtpPort = portVal;
                resultat.SmtpUtilisateur = smtp["Utilisateur"]?.GetValue<string>() ?? "";
                resultat.SmtpMotDePasse = smtp["MotDePasse"]?.GetValue<string>() ?? "";
                resultat.SmtpExpediteurNom = smtp["ExpediteurNom"]?.GetValue<string>() ?? "Fresh & Care";
            }

            resultat.GeminiApiKey = root["IA"]?["GeminiApiKey"]?.GetValue<string>()
                ?? root["Gemini"]?["ApiKey"]?.GetValue<string>()
                ?? "";
        }
        catch
        {
            // Conserve les valeurs par défaut si le JSON est incomplet
        }

        return resultat;
    }

    public static void Enregistrer(ParametresApplication p)
    {
        var doc = new JsonObject
        {
            ["ConnectionStrings"] = new JsonObject
            {
                ["FreshCareMySql"] = p.ConstruireChaineConnexion()
            },
            ["Securite"] = new JsonObject
            {
                ["CleHmacQr"] = p.CleHmacQr.Trim()
            },
            ["Smtp"] = new JsonObject
            {
                ["Hote"] = p.SmtpHote.Trim(),
                ["Port"] = p.SmtpPort,
                ["Utilisateur"] = p.SmtpUtilisateur.Trim(),
                ["MotDePasse"] = p.SmtpMotDePasse,
                ["ExpediteurAdresse"] = p.SmtpUtilisateur.Trim(),
                ["ExpediteurNom"] = p.SmtpExpediteurNom.Trim()
            },
            ["IA"] = new JsonObject
            {
                ["GeminiApiKey"] = p.GeminiApiKey.Trim(),
                ["PrefererCloud"] = !string.IsNullOrWhiteSpace(p.GeminiApiKey)
            }
        };

        var json = doc.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ObtenirCheminFichierPrincipal(), json);

        // Si lancé depuis Visual Studio (bin/Debug/net10.0-windows), synchronise aussi src/FreshCare.App/appsettings.local.json
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "FreshCare.App.csproj")))
            {
                File.WriteAllText(Path.Combine(dir.FullName, NomFichier), json);
                break;
            }
            dir = dir.Parent;
        }
    }

    public static async Task<(bool Ok, string Message)> TesterConnexionDetailleeAsync(string connectionString)
    {
        try
        {
            var builder = new MySqlConnectionStringBuilder(connectionString) { ConnectionTimeout = 4 };
            await using var conn = new MySqlConnection(builder.ConnectionString);
            await conn.OpenAsync();
            await using var cmd = new MySqlCommand("SELECT NOW();", conn);
            var heure = Convert.ToDateTime(await cmd.ExecuteScalarAsync());
            return (true, $"Connexion réussie à {builder.Server}:{builder.Port} / {builder.Database} (heure serveur : {heure:dd/MM/yyyy HH:mm:ss}).");
        }
        catch (MySqlException ex)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            var explication = ex.ErrorCode switch
            {
                MySqlErrorCode.UnableToConnectToHost =>
                    $"Serveur MySQL injoignable sur {builder.Server}:{builder.Port}. Vérifiez que XAMPP MySQL est démarré, que vous êtes sur le même Wi-Fi et que le port 3306 est ouvert dans le Pare-feu Windows du PC serveur.",
                MySqlErrorCode.AccessDenied =>
                    $"Accès refusé pour l'utilisateur '{builder.UserID}' sur {builder.Server}. Vérifiez le mot de passe ou exécutez database/create_lan_user.sql dans phpMyAdmin.",
                MySqlErrorCode.UnknownDatabase =>
                    $"Le serveur {builder.Server} répond bien, mais la base '{builder.Database}' n'existe pas encore. Importez database/freshcare_schema.sql dans phpMyAdmin.",
                _ => $"Erreur MySQL ({ex.ErrorCode}) sur {builder.Server}:{builder.Port} : {ex.Message}"
            };
            return (false, explication);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur de connexion : {ex.Message}");
        }
    }

    public static string ObtenirIpLocalePrincipale()
    {
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address))
                        return ua.Address.ToString();
                }
            }
        }
        catch { }
        return "127.0.0.1";
    }

    /// <summary>
    /// Scanne localhost et le sous-réseau Wi-Fi/LAN actuel (port 3306) pour trouver automatiquement le PC serveur XAMPP.
    /// </summary>
    public static async Task<List<string>> DetecterServeursMySqlLanAsync(int port = 3306, CancellationToken ct = default)
    {
        var candidats = new List<string> { "localhost" };
        var ipLocale = ObtenirIpLocalePrincipale();
        var parts = ipLocale.Split('.');
        if (parts.Length == 4 && ipLocale != "127.0.0.1")
        {
            var prefixe = $"{parts[0]}.{parts[1]}.{parts[2]}.";
            for (int i = 1; i <= 254; i++)
                candidats.Add(prefixe + i);
        }

        var trouves = new List<string>();
        using var sem = new SemaphoreSlim(48);
        var taches = candidats.Select(async host =>
        {
            await sem.WaitAsync(ct);
            try
            {
                using var tcp = new TcpClient();
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(350);
                await tcp.ConnectAsync(host, port, cts.Token);
                lock (trouves) trouves.Add(host);
            }
            catch
            {
                // Pas de MySQL sur cette IP
            }
            finally
            {
                sem.Release();
            }
        });

        await Task.WhenAll(taches);
        return trouves.Distinct().OrderBy(h => h == "localhost" ? 0 : 1).ThenBy(h => h).ToList();
    }

    private static string? TrouverFichierExistant()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var local = Path.Combine(dir.FullName, NomFichier);
            if (File.Exists(local)) return local;
            dir = dir.Parent;
        }
        return null;
    }
}
