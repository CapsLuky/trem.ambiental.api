using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using API.TrenAmbiental.Domain.Services.Interfaces;
using Microsoft.Extensions.Configuration;

namespace API.TrenAmbiental.Domain.Services;

public sealed class EmailService(IConfiguration config) : IEmailService
{
    public void EnviarEmail(string emailPara, string assunto, string corpoDoEmail, string complemento)
    {
        using var message = new MailMessage(config["Smtp:From"] ?? "trem@example.test",
            emailPara, assunto, corpoDoEmail + complemento);
        using var smtp = new SmtpClient();
        if (config["Demo:Enabled"] == "true" || string.IsNullOrEmpty(config["Smtp:Host"]))
        {
            var directory = Path.GetFullPath(config["Demo:Mailbox"] ?? "mail");
            Directory.CreateDirectory(directory);
            smtp.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            smtp.PickupDirectoryLocation = directory;
        }
        else
        {
            smtp.Host = config["Smtp:Host"];
            smtp.Port = int.Parse(config["Smtp:Port"] ?? "587");
            smtp.EnableSsl = true;
            smtp.Credentials = new NetworkCredential(config["Smtp:User"], config["Smtp:Password"]);
        }
        smtp.Send(message);
    }
}
