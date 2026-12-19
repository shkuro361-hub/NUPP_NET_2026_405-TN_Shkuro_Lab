namespace UniversityManagement.Infrastructure.Models;

public interface IDatabaseEntity
{
    int Id { get; set; }
    Guid DomainId { get; set; }
}
