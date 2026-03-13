using PKB.Domain.Enums;

namespace PKB.Application.DTOs;

public class UpdateStatusRequest
{
    public ReadingStatus Status { get; set; }
}
