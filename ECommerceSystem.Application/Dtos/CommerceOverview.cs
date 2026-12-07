namespace ECommerceSystem.Application.Dtos;

public sealed record CommerceOverview(long Accounts, long Stores, long Listed, long PendingPayment,
    long AwaitingShipment, long Completed);
