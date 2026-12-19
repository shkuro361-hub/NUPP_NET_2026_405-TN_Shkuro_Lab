namespace UniversityManagement.Infrastructure.Models;

public abstract class UniversityMemberModel : IDatabaseEntity
{
    public int Id { get; set; }
    public Guid DomainId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
