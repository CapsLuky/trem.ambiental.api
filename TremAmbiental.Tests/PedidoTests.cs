using API.TrenAmbiental.DTO.Entidade.Venda;
using API.TrenAmbiental.DTO.Enum.Venda;

namespace TremAmbiental.Tests;

public class PedidoTests
{
    private static PedidoItem Item(int product, int quantity, int days) =>
        new(1, 0, product, "Produto", quantity, 150, new DateTime(2030, 1, days));

    [Fact]
    public void CartMergesProductsAndUsesEarliestExpiry()
    {
        var order = Pedido.PedidoFactory.NovoPedidoRascunho(3);
        order.AdicionarItem(Item(1, 1, 10));
        order.AdicionarItem(Item(1, 2, 10));
        order.AdicionarItem(Item(2, 1, 5));
        order.CalcularValidadePedido();
        Assert.Equal(2, order.PedidoItems.Count);
        Assert.Equal(600, order.ValorTotal);
        Assert.Equal(new DateTime(2030, 1, 5), order.Validade);
        order.RemoverItem(Item(2, 1, 5));
        Assert.Equal(450, order.ValorTotal);
    }

    [Theory]
    [InlineData(EPedidoStatus.Entregue)]
    [InlineData(EPedidoStatus.Expirado)]
    [InlineData(EPedidoStatus.Cancelado)]
    public void ClosingPreservesCost(EPedidoStatus status)
    {
        var order = Pedido.PedidoFactory.NovoPedidoRascunho(3);
        order.AdicionarItem(Item(1, 1, 10));
        order.IniciarPedido();
        order.MudarStatusDoPedido(status);
        Assert.Equal(status, order.PedidoStatus);
        Assert.NotNull(order.DataFechamento);
        Assert.Equal(150, order.ValorTotal);
    }

    [Fact]
    public void RejectsOverflow() =>
        Assert.Throws<OverflowException>(() => Item(1, int.MaxValue, 1).CalcularValor());
}
