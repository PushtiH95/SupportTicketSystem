namespace SupportTicketSystem.DTOs
{
    namespace SupportTicketSystem.DTOs
    {
        public class CommentCreateUpdateDto
        {
            public string Comment { get; set; } = string.Empty;
        }

        public class CommentReadDto
        {
            public int Id { get; set; }
            public string Comment { get; set; } = string.Empty;
            public UserReadDto User { get; set; } = null!;
            public DateTime CreatedAt { get; set; }
        }
    }
}
