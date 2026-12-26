using System;
using System.IO;
using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace API.TrenAmbiental.WebApi;

internal static class Demo
{
    internal static void Initialize(IConfiguration config)
    {
        if (config["Demo:Enabled"] != "true") return;
        using var connection = new MySqlConnection(config.GetConnectionString("BaseTremAmbiental"));
        connection.Open();
        foreach (var name in new[] { "admin", "operador", "consumidor", "parceiro", "bruno" })
        {
            var email = name + "@example.test";
            var password = config["Demo:" + name] ?? throw new InvalidOperationException("Missing demo password");
            if (password.Length < 8) throw new InvalidOperationException("Use 8+ characters per demo password");
            connection.Execute("UPDATE Usuario SET Senha=@hash WHERE Email=@email AND Senha IS NULL",
                new { email, hash = BCrypt.Net.BCrypt.HashPassword(password, 12) });
        }
        var photos = config["AppSettings:CaminhoFotos"];
        Directory.CreateDirectory(photos);
        foreach (var file in Directory.EnumerateFiles("demo/photos", "*.jpg"))
        {
            var target = Path.Combine(photos, Path.GetFileName(file));
            if (!File.Exists(target)) File.Copy(file, target);
        }
    }
}
