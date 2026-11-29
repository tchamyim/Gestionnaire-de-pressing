using System.Globalization;
using Pressings.Models;

namespace Pressings.Services;

public static class ClientMessageTemplates
{
    private static readonly CultureInfo FrenchCulture = CultureInfo.GetCultureInfo("fr-FR");

    public static string ClientWelcome(ClientRecord client) =>
        $"Bonjour {FullName(client.FirstName, client.LastName)},\n\n" +
        "Bienvenue chez Fresh & Care. Votre fiche client est maintenant créée.\n\n" +
        $"Votre identifiant client permanent : #{client.ClientId}\n" +
        "Cet identifiant reste le même pour vos prochains dépôts. Chaque dépôt reçoit son propre numéro de ticket pour le suivi des articles.\n\n" +
        "Merci de votre confiance. Notre équipe prend soin de vos vêtements avec attention.\n\n" +
        "Bien cordialement,\nL’équipe Fresh & Care\nPressing · Blanchisserie · Entretien textile";

    public static string ClientContact(ClientRecord client) =>
        $"Bonjour {FullName(client.FirstName, client.LastName)},\n\n" +
        $"L’équipe Fresh & Care vous contacte au sujet de votre dossier client #{client.ClientId}. " +
        "Nous restons à votre disposition pour vos dépôts, le suivi de vos vêtements ou toute question sur nos services.\n\n" +
        "Merci de votre confiance.\nBien cordialement,\nL’équipe Fresh & Care";

    public static string ReadyForPickup(OrderDetailViewModel order)
    {
        var readyItems = order.Items.Where(item => item.ItemStatus == "prêt").ToList();
        var itemLines = string.Join("\n", readyItems.Select(item => $"• {item.CategoryName}"));
        var pickup = readyItems.Where(item => item.ExpectedPickupAt.HasValue)
            .Select(item => item.ExpectedPickupAt!.Value.Date).DefaultIfEmpty().Min();
        var pickupLine = pickup == default ? "Retrait : à convenir avec l’équipe" : $"Retrait prévu : {pickup.ToString("dd/MM/yyyy", FrenchCulture)}";

        return $"Bonjour {FullName(order.Client.FirstName, order.Client.LastName)},\n\n" +
            "Nous avons le plaisir de vous informer que vos vêtements sont prêts chez Fresh & Care.\n\n" +
            $"Ticket : {order.Order.TicketNo}\n" +
            $"Articles prêts ({readyItems.Count}) :\n{itemLines}\n" +
            $"{pickupLine}\n" +
            $"Solde restant : {order.Order.Remaining.ToString("N0", FrenchCulture)} FCFA\n\n" +
            "Lors de votre passage, présentez votre ticket afin que nous retrouvions rapidement votre dépôt. Si vous avez une question, répondez simplement à ce message.\n\n" +
            "Merci d’avoir choisi Fresh & Care.\nBien cordialement,\nL’équipe Fresh & Care";
    }

    public static string ReadyForPickup(ReadyOrderNotice notice)
    {
        var pickupLine = notice.NextPickup is null
            ? "Retrait : à convenir avec l’équipe"
            : $"Retrait prévu : {notice.NextPickup.Value.ToString("dd/MM/yyyy", FrenchCulture)}";

        return $"Bonjour {notice.ClientName},\n\n" +
            "Nous avons le plaisir de vous informer que vos vêtements sont prêts chez Fresh & Care.\n\n" +
            $"Ticket : {notice.TicketNo}\nArticles prêts : {notice.ReadyItems}\n{pickupLine}\n\n" +
            "Lors de votre passage, présentez votre ticket afin que nous retrouvions rapidement votre dépôt. Pour toute question, répondez à ce message.\n\n" +
            "Merci d’avoir choisi Fresh & Care.\nBien cordialement,\nL’équipe Fresh & Care";
    }

    public static string OrderUpdate(OrderDetailViewModel order) =>
        $"Bonjour {FullName(order.Client.FirstName, order.Client.LastName)},\n\n" +
        $"Nous vous contactons au sujet de votre ticket {order.Order.TicketNo}, actuellement au statut « {order.Order.OrderStatus} ».\n" +
        "Notre équipe assure le suivi de vos articles et vous informera dès qu’ils seront prêts.\n\n" +
        "Merci de votre confiance.\nBien cordialement,\nL’équipe Fresh & Care";

    public static (string Subject, string Body) WelcomeEmail(ClientRecord client) =>
        ($"Bienvenue chez Fresh & Care — Fiche client #{client.ClientId}", ClientWelcome(client));

    private static string FullName(string firstName, string lastName) =>
        string.Join(" ", new[] { firstName.Trim(), lastName.Trim() }.Where(part => part.Length > 0));
}
