using RoyalStore.Domain.Identity;

namespace RoyalStore.Application.Abstractions.Services;

/// <summary>Device and IP of the current request; <see cref="ClientDevice.Unknown"/> outside HTTP.</summary>
public interface IClientContext
{
    ClientDevice Current { get; }
}
