using ECommerceSystem.Domain.Listings;

namespace ECommerceSystem.Application.Dtos;

public sealed record ListingForEdit(Listing Listing, byte[] Version);
