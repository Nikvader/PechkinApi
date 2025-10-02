using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MailKit.Security;
using MimeKit;
using Org.BouncyCastle.Asn1.X509;
using Pechkin.Services.ValidationService;


namespace Pechkin.Services.EmailService
{
    public class EmailService : IEmailService
    {

        private readonly IConfiguration _config;
        private readonly IValidationService _valid;
        public EmailService(IConfiguration config, IValidationService valid)
        {
            _config = config;
            _valid = valid;
        }

        //сделать асинк                   
        public async Task SendEmailAsync(EmailDto request)
        {
            var email = new MimeMessage();

            if (!MailboxAddress.TryParse(request.To, out var toAddress))
                throw new ArgumentException("Wrong receiver email");
            email.To.Add(toAddress);

            if (!MailboxAddress.TryParse(_config.GetSection("EmailUsername").Value, out var fromAddress))
                throw new ArgumentException("Wrong sender email");
            email.From.Add(fromAddress);


            email.Subject = request.Subject;
            email.Body = new TextPart(MimeKit.Text.TextFormat.Html) { Text = request.Body };

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(_config.GetSection("EmailSmtpHost").Value, 587, SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(_config.GetSection("EmailUsername").Value, _config.GetSection("EmailPassword").Value);
            await smtp.SendAsync(email);
            await smtp.DisconnectAsync(true);

            using var imapClient = new ImapClient();
            try
            {
                
                await imapClient.ConnectAsync(_config.GetSection("EmailImapHost").Value, 993, SecureSocketOptions.SslOnConnect);
                await imapClient.AuthenticateAsync(_config.GetSection("EmailUsername").Value, _config.GetSection("EmailPassword").Value);
                await addToSentFolderAsync(email, imapClient);
            }
            catch(Exception ex) 
            { Console.WriteLine(ex.Message); }
            finally { 
                if(!imapClient.IsConnected)
                await imapClient.DisconnectAsync(true); 
            }

        }

        public async Task<List<EmailInfo>> GetEmailsListAsync(string folderName, int sinceDays)
        {
            
            var retEmails = new List<EmailInfo>();
            using var imapClient = new ImapClient();

            try
            {
                await imapClient.ConnectAsync(_config.GetSection("EmailImapHost").Value, 993, SecureSocketOptions.SslOnConnect);
                await imapClient.AuthenticateAsync(_config.GetSection("EmailUsername").Value, _config.GetSection("EmailPassword").Value);

                //обработать not openable folder
                var folderExistBool = await _valid.folderExistsAsync(imapClient, folderName);
                if (!folderExistBool)
                    throw new ArgumentException("Folder not found");

                var folder = imapClient.GetFolder(folderName);
                await folder.OpenAsync(FolderAccess.ReadOnly);
                var sinceDate = DateTime.Now.AddDays(-sinceDays);

                var uids = await folder.SearchAsync(SearchQuery.DeliveredAfter(sinceDate));
                
                foreach (var uid in uids)
                {
                    var message = await folder.GetMessageAsync(uid);
                    
                    retEmails.Add(new EmailInfo
                    {
                        Uid = uid.ToString(),
                        Subject = message.Subject ?? ("без темы"),
                        From = message.From?.ToString() ?? ("хз от кого"),
                        Date = message.Date.DateTime
                    });
                }


                return retEmails;
            }

            finally
            {
                await imapClient.DisconnectAsync(true);
            }
        }

        //сделать чтобы снималась метка непрочитанный
        public async Task<FullMessage> GetFullMessageAsync(string uidString, string folderName)
        {
            if (!UniqueId.TryParse(uidString, out var uid))
                throw new ArgumentException("Failed to parse from string to uid");

            using var imapClient = new ImapClient();

            try
            {
                await imapClient.ConnectAsync(_config.GetSection("EmailImapHost").Value, 993, MailKit.Security.SecureSocketOptions.SslOnConnect);
                await imapClient.AuthenticateAsync(_config.GetSection("EmailUsername").Value, _config.GetSection("EmailPassword").Value);

                var folderExistBool = await _valid.folderExistsAsync(imapClient, folderName);
                if (!folderExistBool)
                    throw new ArgumentException("Folder not found");

                var folder = imapClient.GetFolder(folderName);
                await folder.OpenAsync(FolderAccess.ReadOnly);
                
                var message = await folder.GetMessageAsync(uid);//если сообщение не найдено mailkit сам кидает исключение
                
                var retMessage = new FullMessage();
                retMessage.Uid = uidString;
                retMessage.Subject = message.Subject;
                retMessage.From = message.From.ToString();
                retMessage.Date = message.Date.DateTime;
                retMessage.HtmlBody = message.HtmlBody;
                retMessage.TextBody= message.TextBody;
                retMessage.To = message.To.ToString();

                return retMessage;
            }
            finally
            {
                if(imapClient.IsConnected)
                    await imapClient.DisconnectAsync(true);
            }

        }
    
    
        public async Task<List<string>> GetFoldersAsync()
        {
            using var imapClient = new ImapClient();
            try
            {
                await imapClient.ConnectAsync(_config.GetSection("EmailImapHost").Value, 993, MailKit.Security.SecureSocketOptions.SslOnConnect);
                await imapClient.AuthenticateAsync(_config.GetSection("EmailUsername").Value, _config.GetSection("EmailPassword").Value);

                var folders = await imapClient.GetFoldersAsync(imapClient.PersonalNamespaces[0], StatusItems.Unread | StatusItems.Count);
                var ret = new List<string>();

                foreach(var folder in folders)
                {
                    if (folder.Attributes.HasFlag(FolderAttributes.NoSelect))
                        continue;
                    ret.Add($"{folder.Name}({folder.Unread})");
                    //ret.Add($"{folder.Name}({folder.Unread}) - {folder.Attributes.ToString()}"); посмотреть атрибуты
                }
                return ret;
            }
            finally
            {
                if(!imapClient.IsConnected)
                    await imapClient.DisconnectAsync(true);
            }
        }


        public async Task MakeDraftAsync(EmailDto request)
        {
            var email = new MimeMessage();

            if (!MailboxAddress.TryParse(request.To, out var toAddress))
                throw new ArgumentException("Wrong receiver email");
            email.To.Add(toAddress);

            if (!MailboxAddress.TryParse(_config.GetSection("EmailUsername").Value, out var fromAddress))
                throw new ArgumentException("Wrong sender email");
            email.From.Add(fromAddress);


            email.Subject = request.Subject;
            email.Body = new TextPart(MimeKit.Text.TextFormat.Html) { Text = request.Body };

            using var imapClient = new ImapClient();
            try
            {
                await imapClient.ConnectAsync(_config.GetSection("EmailImapHost").Value, 993, SecureSocketOptions.SslOnConnect);
                await imapClient.AuthenticateAsync(_config.GetSection("EmailUsername").Value, _config.GetSection("EmailPassword").Value);

                var folders = await imapClient.GetFoldersAsync(imapClient.PersonalNamespaces[0], items: StatusItems.None);
                var draftsFolder = folders.FirstOrDefault(folder => folder.Attributes.HasFlag(FolderAttributes.Drafts));

                await draftsFolder.OpenAsync(FolderAccess.ReadWrite);
                await draftsFolder.AppendAsync(email, MessageFlags.Draft);

            }
            finally
            {
                if (imapClient.IsConnected)
                    await imapClient.DisconnectAsync(true);
            }

        }



        public async Task MoveMessageToTrashAsync(string uidString, string folderName)
        {
            if (!UniqueId.TryParse(uidString, out var uid))
                throw new ArgumentException("Failed to parse from string to uid");

            using var imapClient = new ImapClient();
            try
            {
                await imapClient.ConnectAsync(_config.GetSection("EmailImapHost").Value, 993, SecureSocketOptions.SslOnConnect);
                await imapClient.AuthenticateAsync(_config.GetSection("EmailUsername").Value, _config.GetSection("EmailPassword").Value);

                var folderExistBool = await _valid.folderExistsAsync(imapClient, folderName);
                if (!folderExistBool)
                    throw new ArgumentException("Folder not found");

                var folder = imapClient.GetFolder(folderName);
                await folder.OpenAsync(FolderAccess.ReadWrite);

                await folder.AddFlagsAsync(uid, MessageFlags.Deleted, true);


                //выбираем папку корзина
                var folders = await imapClient.GetFoldersAsync(imapClient.PersonalNamespaces[0], items: StatusItems.None);
                var trashFolder = folders.FirstOrDefault(folder => folder.Attributes.HasFlag(FolderAttributes.Trash));

                await folder.MoveToAsync(uid, trashFolder);
            }
            finally
            {
                if (imapClient.IsConnected)
                    await imapClient.DisconnectAsync(true);
            }
        }

        public async Task DeleteMessageAsync(string uidString, string folderName)
        {
            if (!UniqueId.TryParse(uidString, out var uid))
                throw new ArgumentException("Failed to parse from string to uid");

            using var imapClient = new ImapClient();
            try
            {
                await imapClient.ConnectAsync(_config.GetSection("EmailImapHost").Value, 993, SecureSocketOptions.SslOnConnect);
                await imapClient.AuthenticateAsync(_config.GetSection("EmailUsername").Value, _config.GetSection("EmailPassword").Value);

                var folderExistBool = await _valid.folderExistsAsync(imapClient, folderName);
                if (!folderExistBool)
                    throw new ArgumentException("Folder not found");

                var folder = imapClient.GetFolder(folderName);
                await folder.OpenAsync(FolderAccess.ReadWrite);

                await folder.AddFlagsAsync(uid, MessageFlags.Deleted, true);

                await folder.ExpungeAsync(new List<UniqueId> { uid });
            }
            finally
            {
                if (imapClient.IsConnected)
                    await imapClient.DisconnectAsync(true);
            }
        }

        public async Task CleanTrashAsync()
        {
            using var imapClient = new ImapClient();
            try
            {
                await imapClient.ConnectAsync(_config.GetSection("EmailImapHost").Value, 993, SecureSocketOptions.SslOnConnect);
                await imapClient.AuthenticateAsync(_config.GetSection("EmailUsername").Value, _config.GetSection("EmailPassword").Value);

                var folders = await imapClient.GetFoldersAsync(imapClient.PersonalNamespaces[0], items: StatusItems.None);
                var trashFolder = folders.FirstOrDefault(folder => folder.Attributes.HasFlag(FolderAttributes.Trash));


                await trashFolder.OpenAsync(FolderAccess.ReadWrite);
                await trashFolder.ExpungeAsync();
            }
            finally
            {
                if (imapClient.IsConnected)
                    await imapClient.DisconnectAsync(true);
            }
        }

        private async Task addToSentFolderAsync(MimeMessage message, ImapClient imapClient)
        {
            var folders = await imapClient.GetFoldersAsync(imapClient.PersonalNamespaces[0], items: StatusItems.None);
            var sentFolder = folders.FirstOrDefault(folder => folder.Attributes.HasFlag(FolderAttributes.Sent));

            await sentFolder.OpenAsync(FolderAccess.ReadWrite);
            await sentFolder.AppendAsync(message, MessageFlags.Seen);

        }
            
    
    }
}
