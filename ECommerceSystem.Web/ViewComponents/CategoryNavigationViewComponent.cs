using ECommerceSystem.Application.Services;
using ECommerceSystem.Domain.Listings;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.ViewComponents;

public sealed record CategoryNavigationModel(Guid? StoreId, IReadOnlyList<ListingCategory> Categories);

public sealed class CategoryNavigationViewComponent(CategoryService categories) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(Guid? storeId) =>
        View("Carousel", new CategoryNavigationModel(storeId, await categories.ListAsync(true, HttpContext.RequestAborted, storeId)));
}





