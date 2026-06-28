using EventFlow.Core;

namespace SchoolAdmissions.Core.Identities;

public sealed class StaffId : Identity<StaffId>
{
    public StaffId(string value) : base(value) { }
}
