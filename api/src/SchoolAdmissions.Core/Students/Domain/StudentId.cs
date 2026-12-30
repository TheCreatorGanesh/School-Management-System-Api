namespace SchoolAdmissions.Core.Students.Core;

public sealed class StudentId(Guid id, string firstName, string pii) : IEquatable<StudentId>
{

    public Guid Id { get; } = id;
    public string FirstName { get; } = firstName;

    public string Pii { get; } = pii;


    public bool Equals(StudentId? other)
    {
        if (other is null) return false;
        return Id == other.Id && FirstName == other.FirstName && Pii == other.Pii;
    }
}
