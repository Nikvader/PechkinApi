using Pechkin.Models;

namespace Pechkin.Services.EmailService
{
    public interface IEmailService
    {
        Task SendEmailAsync(EmailDto request);
        Task MakeDraftAsync(EmailDto request);
        Task<List<EmailInfo>> GetEmailsListAsync(string folderName, int sinceDays);
        Task<FullMessage> GetFullMessageAsync(string uid, string folderName);
        Task<List<string>> GetFoldersAsync();
       
        Task MoveMessageToTrashAsync(string uidString, string folderName);
        Task DeleteMessageAsync(string uidString, string folderName);
        Task CleanTrashAsync();
    }
}
