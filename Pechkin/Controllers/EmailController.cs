using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MimeKit;
using Org.BouncyCastle.Asn1.Ocsp;


namespace Pechkin.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmailController : ControllerBase
    {
        private readonly IEmailService _emailService;
        public EmailController(IEmailService emailService)
        {
            _emailService = emailService;
        }


        /// <summary>
        /// Отправляет письмо
        /// </summary>
        [HttpPost("send")]
        public async Task<IActionResult> SendEmailAsync(EmailDto request)
        {
            try
            {
                await _emailService.SendEmailAsync(request);
                return Ok();
            }
            catch (AuthenticationException)
            {
                return StatusCode(401, "Authentification error, check IMAP login details");
            }
            catch (ServiceNotConnectedException)
            {
                return StatusCode(503, "Не удалось подключиться к почтовому серверу.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// Создает черновик
        /// </summary>
        [HttpPost("Draft")]
        public async Task<IActionResult> MakeDraft(EmailDto request)
        {
            try
            {
                await _emailService.MakeDraftAsync(request);
                return Ok();
            }
            catch (AuthenticationException)
            {
                return StatusCode(401, "Authentification error, check IMAP login details");
            }
            catch (ServiceNotConnectedException)
            {
                return StatusCode(503, "Не удалось подключиться к почтовому серверу.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }


        /// <summary>
        /// Получает список писем из указанной папки.
        /// </summary>
        /// <param name="folderName">Имя папки: "INBOX", "Sent Mail", "Drafts", "Trash", "Junk"</param>
        [HttpGet("list")]
        public async Task<IActionResult> GetEmailsListAsync(string folderName = "INBOX", int sinceDays = 7)
        {
            if (sinceDays <= 0)
                return BadRequest("Enter positive number of days");
            try
            {
                var emails = await _emailService.GetEmailsListAsync(folderName, sinceDays);
                return Ok(emails);
            }
            catch (AuthenticationException)
            {
                return StatusCode(401, "Authentification error, check IMAP login details");
            }
            catch (ServiceNotConnectedException)
            {
                return StatusCode(503, "Не удалось подключиться к почтовому серверу.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }


        /// <summary>
        /// Получает пиьсмо по id
        /// </summary>
        /// <param name="folderName">Имя папки: "INBOX", "Sent Mail", "Drafts", "Trash", "Junk"</param>
        [HttpGet("message")]
        public async Task<IActionResult> GetMessageAsync(string Uid, string folderName="INBOX")
        {
            try
            {
                var message = await _emailService.GetFullMessageAsync(Uid, folderName);
                return Ok(message);
            }
            catch (AuthenticationException)
            {
                return StatusCode(401, "Authentification error, check IMAP login details");
            }
            catch (ServiceNotConnectedException)
            {
                return StatusCode(503, "Не удалось подключиться к почтовому серверу.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
            
        }


        /// <summary>
        /// Получает список папок
        /// </summary>
        [HttpGet("folders")]
        public async Task<IActionResult> GetFoldersAsync()
        {
            try
            {
                var folders = await _emailService.GetFoldersAsync();
                return Ok(folders);
            }
            catch (AuthenticationException)
            {
                return StatusCode(401, "Authentification error, check IMAP login details");
            }
            catch (ServiceNotConnectedException)
            {
                return StatusCode(503, "Не удалось подключиться к почтовому серверу.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }


        

        /// <summary>
        /// Перемещает письмо в корзину
        /// </summary>
        /// <param name="folderName">Имя папки: "INBOX", "Sent Mail", "Drafts", "Trash", "Junk"</param>
        [HttpDelete("remove")]
        public async Task<IActionResult> RemoveMessage(string uid, string folderName= "INBOX")
        {
            try
            {
                await _emailService.MoveMessageToTrashAsync(uid, folderName);
                return Ok();
            }
            catch (AuthenticationException)
            {
                return StatusCode(401, "Authentification error, check IMAP login details");
            }
            catch (ServiceNotConnectedException)
            {
                return StatusCode(503, "Не удалось подключиться к почтовому серверу.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }


        /// <summary>
        /// Безвозвратно удаляет письмо
        /// </summary>
        /// <param name="folderName">Имя папки: "INBOX", "Sent Mail", "Drafts", "Trash", "Junk"</param>
        [HttpDelete("delete")]
        public async Task<IActionResult> DeleteMessage(string uid, string folderName = "INBOX")
        {
            try
            {
                await _emailService.DeleteMessageAsync(uid, folderName);
                return Ok();
            }
            catch (AuthenticationException)
            {
                return StatusCode(401, "Authentification error, check IMAP login details");
            }
            catch (ServiceNotConnectedException)
            {
                return StatusCode(503, "Не удалось подключиться к почтовому серверу.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// Чистит корзину
        /// </summary>
        [HttpDelete("clean")]
        public async Task<IActionResult> CleanTrash()
        {
            try
            {
                await _emailService.CleanTrashAsync();
                return Ok();
            }
            catch (AuthenticationException)
            {
                return StatusCode(401, "Authentification error, check IMAP login details");
            }
            catch (ServiceNotConnectedException)
            {
                return StatusCode(503, "Не удалось подключиться к почтовому серверу.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
    }
}
