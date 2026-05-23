namespace SchoolAdmissions.Domain.ValueObjects;

/// <summary>
/// Value object representing a guardian contact attached to an application.
/// At least one contact with <see cref="IsPrimary"/> = true is required before submission.
/// </summary>
public sealed record GuardianContact
{
    public required string FullName { get; init; }
    public required string Relationship { get; init; }   // e.g. "Mother", "Father", "Legal Guardian"
    public required string PhoneNumber { get; init; }
    public required string Email { get; init; }
    public required bool IsPrimary { get; init; }

    public static GuardianContact Create(
        string fullName,
        string relationship,
        string phoneNumber,
        string email,
        bool isPrimary)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName, nameof(fullName));
        ArgumentException.ThrowIfNullOrWhiteSpace(relationship, nameof(relationship));
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber, nameof(phoneNumber));
        ArgumentException.ThrowIfNullOrWhiteSpace(email, nameof(email));

        return new GuardianContact
        {
            FullName = fullName.Trim(),
            Relationship = relationship.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            IsPrimary = isPrimary
        };
    }
}
