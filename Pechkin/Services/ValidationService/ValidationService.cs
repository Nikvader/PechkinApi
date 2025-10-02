using MailKit.Net.Imap;
using MailKit.Security;

namespace Pechkin.Services.ValidationService
{
    public class ValidationService : IValidationService
    {

        private readonly IConfiguration _config;

        public ValidationService (IConfiguration config)
        {
            _config = config;
        }
        public async Task<bool> folderExistsAsync (ImapClient imapClient, string folderName)
        {
            
            try
            {
                var personal = imapClient.PersonalNamespaces[0];
                var folders = await imapClient.GetFoldersAsync(personal);

                return folders.Any(f =>
                    string.Equals(f.FullName, folderName, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                    return false;
            }
            
        }
    }
}
