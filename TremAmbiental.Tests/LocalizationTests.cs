using System.Collections;
using System.Globalization;
using System.Resources;
using API.TrenAmbiental.DTO;
using API.TrenAmbiental.DTO.DomainObjects;
using API.TrenAmbiental.DTO.Entidade.Catalogo;
using API.TrenAmbiental.DTO.Entidade.Venda;
using API.TrenAmbiental.DTO.ViewModel.Catalogo;
using Microsoft.Extensions.DependencyInjection;

namespace TremAmbiental.Tests;

public class LocalizationTests
{
    [Theory]
    [InlineData("en-US", "Success", "Insulated bottle updated.")]
    [InlineData("pt-BR", "Sucesso", "Garrafa térmica atualizado.")]
    public void NotificationHasStableCodeAndLocalizedArguments(string locale, string title, string body)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
            using var services = new ServiceCollection().AddLogging().AddLocalization()
                .AddTransient<Notificador>().BuildServiceProvider();
            var notifications = services.GetRequiredService<Notificador>();
            var name = Messages.Display("Garrafa térmica", "Insulated bottle");
            notifications.Handle(new Notificacao("Sucesso", "{0} atualizado.", "success", name));
            var message = Assert.Single(notifications.ObterNotificacoes());
            Assert.Equal("TA012", message.Code);
            Assert.Equal(title, message.Titulo);
            Assert.Equal(body, message.Mensagem);
            Assert.Equal("Original", Messages.Display("Original", "  "));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void AllResourceKeysHaveAnEnglishValueAndDistinctCode()
    {
        var manager = new ResourceManager(typeof(Messages));
        var original = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
        var english = manager.GetResourceSet(CultureInfo.GetCultureInfo("en"), true, false)!;
        var codes = new HashSet<string>();
        foreach (DictionaryEntry entry in original)
        {
            var key = (string)entry.Key;
            Assert.False(string.IsNullOrWhiteSpace(english.GetString(key)), key);
            Assert.NotEqual("TA000", Messages.Code(key));
            Assert.True(codes.Add(Messages.Code(key)), key);
        }
        Assert.Equal(codes.Count, english.Cast<DictionaryEntry>().Count());
    }

    [Fact]
    public void ChangingTheProductDoesNotChangeOrderItemNames()
    {
        var product = new Produto("Garrafa", "Inox", true, 150, DateTime.Today, 10, 2, 15)
        {
            NomeEn = "Bottle", DescricaoEn = "Steel"
        };
        ProdutoViewModel catalog = product;
        PedidoItem item = catalog;
        product.NomeEn = "New bottle";
        Assert.Equal("Garrafa", item.ProdutoNome);
        Assert.Equal("Bottle", item.ProdutoNomeEn);
        Assert.Equal(150, item.ValorUnitario);
    }
}
