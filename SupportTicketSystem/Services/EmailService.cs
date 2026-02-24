using System.Net;
using System.Net.Mail;

namespace SupportTicketSystem.Services
{
    public class EmailService : IEmailService
    {
        public void SendWelcomeEmail(string userEmail, string userName)
        {
            // For the exam/demo, we use Debug write. 
            // If you have a real SMTP, uncomment the code below.
            System.Diagnostics.Debug.WriteLine($"[HANGFIRE] Sending email to {userEmail}");


            var client = new SmtpClient("smtp.mailtrap.io", 2525)
            {
                Credentials = new NetworkCredential("b63530ed0288d2", "40bbb7769627c4"),
                EnableSsl = true
            };
            client.Send("from@example.com", userEmail, "Welcome", $"Hello {userName}!");

        }
    }
}