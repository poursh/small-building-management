using BuildingApp.Domain;

namespace BuildingApp.Components.Shared;

/// <summary>What two people will have in one account after a change of holder.</summary>
public sealed record BalancesAfter(
    AccountKind Kind, string Giver, long GiverBalance, string Receiver, long ReceiverBalance);
