// [T4.10] Junior — Module 4 : horloge figée pour des tests reproductibles
namespace FreshCare.Tests;

/// <summary>
/// TimeProvider (.NET 8+) dont l'heure ne bouge que quand le test le décide.
/// Ainsi « les 7 derniers jours » ou « en retard » donnent toujours le même résultat.
/// </summary>
public sealed class HorlogeFixe(DateTime maintenant) : TimeProvider
{
    public DateTime Maintenant { get; set; } = maintenant;

    // On travaille en « heure locale = UTC » pour que GetLocalNow() renvoie exactement Maintenant.
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Maintenant, DateTimeKind.Utc));
}
