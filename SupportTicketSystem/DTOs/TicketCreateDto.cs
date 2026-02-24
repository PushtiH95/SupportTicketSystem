using System.ComponentModel.DataAnnotations;

namespace SupportTicketSystem.DTOs
{
    public class TicketCreateDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Priority { get; set; } = "MEDIUM";
    }

    public class TicketReadDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = "OPEN";
        public string Priority { get; set; } = "MEDIUM";
        public UserReadDto CreatedBy { get; set; } = null!;
        public UserReadDto? AssignedTo { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class TicketAssignDto { public int UserId { get; set; } }
    public class TicketStatusUpdateDto { public string Status { get; set; } = string.Empty; }
}