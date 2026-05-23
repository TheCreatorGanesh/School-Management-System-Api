using EventFlow.Core;

namespace SchoolAdmissions.Domain.Identities;

/// <summary>
/// Strongly-typed aggregate identity for an AdmissionApplication.
/// Inherits from EventFlow's <see cref="Identity{T}"/> which provides:
///   - GUID-based generation via <c>AdmissionId.New</c>
///   - Value-equality semantics
///   - Deterministic string serialization format: "admissionid-{guid}"
/// </summary>
public sealed class AdmissionId : Identity<AdmissionId>
{
    public AdmissionId(string value) : base(value) { }
}
