using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pressings.Models;
using Pressings.Services;

namespace Pressings.Controllers;

[Authorize(Policy = StaffPolicies.OrderRead)]
public sealed class OrdersController(AccessRepository repository) : Controller
{
    private const int MaxGarmentPhotoBytes = 3 * 1024 * 1024;
    private const int MaxGarmentsPerOrder = 30;

    public IActionResult Index(string? q)
    {
        ViewBag.Query = q ?? "";
        var statuses = new List<string>();
        if (!StaffPolicies.IsManagerOrAdmin(User) && !User.IsInRole("reception") && !User.IsInRole("cashier"))
        {
            if (User.IsInRole("washer")) statuses.AddRange(["déposé", "à reprendre", "lavage"]);
            if (User.IsInRole("finisher")) statuses.AddRange(["en traitement", "repassage"]);
            if (User.IsInRole("quality")) statuses.Add("contrôle qualité");
        }
        ViewBag.QueueLabel = statuses.Count == 0 ? "Tous les tickets" : "File de travail liée à vos rôles";
        return View(repository.SearchOrders(q, statuses.Count == 0 ? null : statuses, statuses.Count == 0 ? null : CurrentUserId()));
    }

    [Authorize(Policy = StaffPolicies.OrderCreate), HttpGet]
    public IActionResult Create()
    {
        FillOrderForm();
        return View(new NewOrderInput { Items = [NewBlankItem()] });
    }

    [Authorize(Policy = StaffPolicies.OrderCreate), HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(100_000_000), RequestFormLimits(MultipartBodyLengthLimit = 100_000_000)]
    public async Task<IActionResult> Create(NewOrderInput input, string? addLine, CancellationToken cancellationToken)
    {
        if (string.Equals(addLine, "true", StringComparison.OrdinalIgnoreCase))
        {
            input.Items.Add(NewBlankItem());
            ModelState.Clear();
            FillOrderForm();
            return View(input);
        }
        var selectedItems = input.Items.Where(i => i.CategoryId > 0).ToList();
        if (selectedItems.Count == 0) ModelState.AddModelError(nameof(input.Items), "Ajoutez au moins un article.");
        if (selectedItems.Count > MaxGarmentsPerOrder) ModelState.AddModelError(nameof(input.Items), $"Un dépôt peut contenir jusqu’à {MaxGarmentsPerOrder} vêtements. Créez un autre ticket pour le surplus.");
        foreach (var item in selectedItems)
        {
            if (item.Quantity != 1)
                ModelState.AddModelError(nameof(input.Items), "Ajoutez chaque vêtement sur sa propre ligne afin de garder sa photo, son matricule et sa remarque ensemble.");
            if (item.Photo is not { Length: > 0 } photo) continue;
            if (photo.Length > MaxGarmentPhotoBytes)
            {
                ModelState.AddModelError(nameof(input.Items), "Chaque photo doit faire 3 Mo maximum. Choisissez une image plus légère.");
                continue;
            }
            if (!TryDetectImageType(photo, out var contentType))
            {
                ModelState.AddModelError(nameof(input.Items), "La photo doit être une image JPEG, PNG ou WebP valide.");
                continue;
            }

            await using var buffer = new MemoryStream((int)photo.Length);
            await photo.CopyToAsync(buffer, cancellationToken);
            item.PhotoData = buffer.ToArray();
            item.PhotoContentType = contentType;
        }
        if (input.InitialPaymentAmount > 0 && !StaffPolicies.CanSeeFinances(User)) return Forbid();
        if (input.DiscountAmount > 0 && !StaffPolicies.IsManagerOrAdmin(User)) return Forbid();
        if (!ModelState.IsValid) { FillOrderForm(); return View(input); }
        input.Items = selectedItems;
        try
        {
            var id = repository.CreateOrder(input, CurrentUserId());
            TempData["Success"] = "Dépôt enregistré et ticket unique généré.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            FillOrderForm();
            return View(input);
        }
    }

    public IActionResult Details(int id)
    {
        var order = repository.GetOrderDetails(id);
        if (StaffPolicies.IsManagerOrAdmin(User))
        {
            ViewBag.WasherEmployees = repository.GetActiveEmployeesByRole("washer");
            ViewBag.FinisherEmployees = repository.GetActiveEmployeesByRole("finisher");
            ViewBag.QualityEmployees = repository.GetActiveEmployeesByRole("quality");
        }
        return order is null ? NotFound() : View(order);
    }

    [HttpGet]
    public IActionResult GarmentPhoto(int itemId)
    {
        var photo = repository.GetGarmentPhoto(itemId);
        return photo is null
            ? NotFound()
            : File(photo.Bytes, photo.ContentType, enableRangeProcessing: false);
    }

    [Authorize(Policy = StaffPolicies.OrderWorkflow), HttpPost, ValidateAntiForgeryToken]
    public IActionResult UpdateItem(int id, int itemId, UpdateItemInput input)
    {
        var order = repository.GetOrderDetails(id);
        var item = order?.Items.FirstOrDefault(candidate => candidate.ItemId == itemId);
        if (item is null) return NotFound();
        if (!StaffPolicies.IsManagerOrAdmin(User) && item.AssignedToUserId.HasValue && item.AssignedToUserId != CurrentUserId()) return Forbid();
        if (!StaffPolicies.AllowedNextStatuses(User, item.ItemStatus).Contains(input.ItemStatus, StringComparer.Ordinal)) return Forbid();
        try
        {
            repository.UpdateItem(id, itemId, input, CurrentUserId());
            TempData["Success"] = "Statut de l’article enregistré.";
        }
        catch (Exception ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = StaffPolicies.OrderBatchWorkflow), HttpPost, ValidateAntiForgeryToken]
    public IActionResult AssignItem(int id, AssignOrderItemInput input)
    {
        try
        {
            repository.AssignOrderItem(id, input.ItemId, input.EmployeeId, CurrentUserId());
            TempData["Success"] = "Tâche attribuée à l’employé de l’étape correspondante.";
        }
        catch (Exception ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = StaffPolicies.OrderBatchWorkflow), HttpPost, ValidateAntiForgeryToken]
    public IActionResult UpdateAllStatus(int id, string status, string? storageLocation)
    {
        try
        {
            repository.UpdateAllOrderItemsStatus(id, status, storageLocation, CurrentUserId());
            TempData["Success"] = $"Tous les articles restants ont été marqués « {status} ».";
        }
        catch (Exception ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = StaffPolicies.TicketPrinting), HttpGet]
    public IActionResult ThermalTicket(int id)
    {
        var order = repository.GetOrderDetails(id);
        return order is null ? NotFound() : View(order);
    }

    [Authorize(Policy = StaffPolicies.Payments), HttpPost, ValidateAntiForgeryToken]
    public IActionResult Pay(int id, PaymentInput input)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Saisissez un montant valide.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            var paymentId = repository.RecordPayment(id, input, CurrentUserId());
            TempData["Success"] = "Paiement enregistré. Le solde de caisse a été recalculé.";
            TempData["LastPaymentId"] = paymentId;
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    private void FillOrderForm()
    {
        ViewBag.Clients = repository.GetClients();
        ViewBag.Tariffs = repository.GetTariffs(true);
    }

    private static OrderItemInput NewBlankItem() => new() { ExpectedPickup = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd") };

    private static bool TryDetectImageType(IFormFile photo, out string contentType)
    {
        contentType = "";
        Span<byte> signature = stackalloc byte[12];
        using var stream = photo.OpenReadStream();
        var read = stream.Read(signature);
        if (read >= 3 && signature[0] == 0xFF && signature[1] == 0xD8 && signature[2] == 0xFF)
            contentType = "image/jpeg";
        else if (read >= 8 && signature[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            contentType = "image/png";
        else if (read >= 12 && signature[..4].SequenceEqual("RIFF"u8) && signature[8..12].SequenceEqual("WEBP"u8))
            contentType = "image/webp";

        return contentType.Length > 0;
    }

    private int CurrentUserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
}
