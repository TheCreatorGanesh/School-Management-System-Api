using SchoolAdmissions.Domain.Exceptions;

namespace SchoolAdmissions.Domain.ValueObjects;

/// <summary>
/// Value object encapsulating child applicant details.
/// Enforces the age invariant: a kid must be between 3 and 18 years old (inclusive).
/// </summary>
public sealed record KidDetails
{
    public const int MinimumAgeYears = 3;
    public const int MaximumAgeYears = 18;

    public required string FullName { get; init; }
    public required DateOnly DateOfBirth { get; init; }
    public required string Grade { get; init; }

    /// <summary>
    /// Calculates current age in years using a date-accurate algorithm
    /// that accounts for whether the birthday has occurred yet this year.
    /// </summary>
    public int CurrentAge
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var age = today.Year - DateOfBirth.Year;
            // Subtract 1 if birthday hasn't occurred yet this calendar year
            if (DateOfBirth > today.AddYears(-age))
                age--;
            return age;
        }
    }

    /// <summary>
    /// Factory method that constructs a <see cref="KidDetails"/> and validates
    /// the age invariant at the point of creation.
    /// </summary>
    public static KidDetails Create(string fullName, DateOnly dateOfBirth, string grade)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName, nameof(fullName));
        ArgumentException.ThrowIfNullOrWhiteSpace(grade, nameof(grade));

        var details = new KidDetails
        {
            FullName = fullName.Trim(),
            DateOfBirth = dateOfBirth,
            Grade = grade.Trim()
        };

        if (details.CurrentAge < MinimumAgeYears || details.CurrentAge > MaximumAgeYears)
        {
            throw new InvalidAgeException(details.CurrentAge, MinimumAgeYears, MaximumAgeYears);
        }

        return details;
    }
}
