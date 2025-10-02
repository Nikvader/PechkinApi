using MailKit.Net.Imap;

namespace Pechkin.Services.ValidationService
{
    public interface IValidationService
    {
        Task<bool> folderExistsAsync(ImapClient imapClient, string folderName);
    }
}
