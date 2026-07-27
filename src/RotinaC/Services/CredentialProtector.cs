using Microsoft.AspNetCore.DataProtection;

namespace RotinaC.Services;

public class CredentialProtector(IDataProtectionProvider provider)
{
    private readonly IDataProtector _protector = provider.CreateProtector("RotinaC.JobCredentials.v1");

    public string? Protect(string? plain)
    {
        if (string.IsNullOrWhiteSpace(plain))
            return null;

        return _protector.Protect(plain);
    }

    public string? Unprotect(string? protectedValue)
    {
        if (string.IsNullOrWhiteSpace(protectedValue))
            return null;

        return _protector.Unprotect(protectedValue);
    }
}
