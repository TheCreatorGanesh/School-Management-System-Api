using System;

namespace SchoolAdmissions.Core.Utilities;

public static class IdentityGuidParser
{
    public static Guid ParseGuid(string identityValue)
    {
        if (string.IsNullOrWhiteSpace(identityValue))
            return Guid.Empty;

        var dashIndex = identityValue.IndexOf('-');
        if (dashIndex >= 0 && dashIndex < identityValue.Length - 1)
        {
            var guidPart = identityValue.Substring(dashIndex + 1);
            if (Guid.TryParse(guidPart, out var guid))
            {
                return guid;
            }
        }

        if (Guid.TryParse(identityValue, out var fallbackGuid))
        {
            return fallbackGuid;
        }

        return Guid.Empty;
    }
}
