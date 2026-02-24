namespace SupportTicketSystem.Services
{
    public interface IEmailService
    {
        void SendWelcomeEmail(string userEmail, string userName);
    }
}