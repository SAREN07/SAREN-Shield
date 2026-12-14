
namespace SAREN.Shield.Core.Models;

public sealed record FileClassification(
    FileCategory Category,
    string Reason
)
{
    public bool CanDelete => false;
}
