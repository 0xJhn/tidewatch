using System.ComponentModel.DataAnnotations;
using TideWatch.ServiceDefaults.Solana;

namespace TideWatch.Flow.Controllers;

/// <summary>Refuses anything that isn't a Solana address, so no made-up text is ever passed on to GMGN.</summary>
public sealed class SolanaAddressAttribute() : ValidationAttribute("This is not a Solana address.")
{
    public override bool IsValid(object? value) => Untrusted.IsSolanaAddress(value as string);
}
