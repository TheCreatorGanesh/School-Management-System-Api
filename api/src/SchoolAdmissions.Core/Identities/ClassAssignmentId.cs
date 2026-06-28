using EventFlow.Core;

namespace SchoolAdmissions.Core.Identities;

public sealed class ClassAssignmentId : Identity<ClassAssignmentId>
{
    public ClassAssignmentId(string value) : base(value) { }
}
